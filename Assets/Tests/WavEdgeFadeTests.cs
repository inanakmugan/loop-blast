using System;
using System.IO;
using System.Text;
using LoopBlast.EditorTools.Audio;
using NUnit.Framework;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 device fixes: the generated sounds get a raised-cosine fade-in from their onset (after the lead silence)
    /// and a fade-out over their end, so neither edge clicks; the WAV keeps its other chunks, and a file already faded with
    /// the same lengths is left alone, so the menu command can be run any number of times.
    /// </summary>
    public sealed class WavEdgeFadeTests
    {
        private const string FolderPrefix = "TempWavFade";
        private const int SampleRate = 44100;
        private const int Lead = 1024;
        private const int Sounding = 4000;
        private const short Loud = 10000;
        private const int FadeIn = 220;
        private const int FadeOut = 880;

        private string folder;

        [SetUp]
        public void SetUp()
        {
            TempAssetFolder.DeleteLeftovers(FolderPrefix);
            folder = TempAssetFolder.NewPath(FolderPrefix);
            AssetDatabase.CreateFolder(TempAssetFolder.Parent, Path.GetFileName(folder));
        }

        [TearDown]
        public void TearDown() => TempAssetFolder.Delete(folder);

        // Lead silence, then a square wave at full level from its very first sample (the click), then silence.
        private static short[] Clicky()
        {
            var samples = new short[Lead + Sounding + Lead];
            for (var i = 0; i < Sounding; i++)
            {
                samples[Lead + i] = (short)(i % 2 == 0 ? Loud : -Loud);
            }

            return samples;
        }

        [Test]
        public void Apply_EdgesFadedFromTheOnsetMiddleUntouched()
        {
            var samples = Clicky();

            WavEdgeFade.Apply(samples, 1, FadeIn, FadeOut);

            Assert.AreEqual(0, samples[Lead], "the first sounding sample is 0");
            Assert.AreEqual(0, samples[Lead + Sounding - 1], "the last sounding sample is 0");
            Assert.Less(Math.Abs((int)samples[Lead + FadeIn / 4]), Loud / 2, "a quarter into the fade-in is still quiet");
            Assert.AreEqual(Loud, Math.Abs((int)samples[Lead + Sounding / 2]), "the middle keeps its level");
            Assert.AreEqual(0, samples[0], "the lead silence stays silent");
        }

        [Test]
        public void Apply_GainRisesSmoothlyOverTheFade()
        {
            var previous = -1.0;
            for (var i = 0; i <= FadeIn; i++)
            {
                var gain = WavEdgeFade.Gain(i, FadeIn);
                Assert.GreaterOrEqual(gain, previous);
                previous = gain;
            }

            Assert.AreEqual(0.0, WavEdgeFade.Gain(0, FadeIn), 1e-9);
            Assert.AreEqual(1.0, WavEdgeFade.Gain(FadeIn, FadeIn), 1e-9);
        }

        [Test]
        public void Apply_ShortSound_FadesClampedToHalfEach()
        {
            var samples = new short[] { 0, 0, Loud, Loud, Loud, Loud, 0 };

            WavEdgeFade.Apply(samples, 1, FadeIn, FadeOut);

            Assert.AreEqual(0, samples[2]);
            Assert.AreEqual(0, samples[5]);
        }

        [Test]
        public void Apply_Silence_Unchanged()
        {
            var samples = new short[16];

            WavEdgeFade.Apply(samples, 1, FadeIn, FadeOut);

            CollectionAssert.AreEqual(new short[16], samples);
        }

        [Test]
        public void ReadWrite_KeepsOtherChunksAndAddsTheMark()
        {
            var bytes = Wav(Clicky(), true);
            var wav = WavPcm16.Read(bytes);
            Assert.IsNull(wav.FadeMark);

            var written = WavPcm16.Read(wav.Write(WavEdgeFade.Mark(FadeIn, FadeOut)));

            Assert.AreEqual(SampleRate, written.SampleRate);
            Assert.AreEqual(1, written.Channels);
            CollectionAssert.AreEqual(wav.Samples, written.Samples);
            Assert.AreEqual("fadeIn=220;fadeOut=880", written.FadeMark);
            StringAssert.Contains("LIST", Encoding.ASCII.GetString(wav.Write(null)), "the other chunk is kept");
        }

        [Test]
        public void Read_NotPcm16_Throws()
        {
            Assert.Throws<FormatException>(() => WavPcm16.Read(new byte[] { 1, 2, 3 }));
        }

        [Test]
        public void FadeFile_SecondRun_ChangesNothing()
        {
            var path = folder + "/sound.wav";
            File.WriteAllBytes(path, Wav(Clicky(), false));
            AssetDatabase.ImportAsset(path);
            const float fadeInSeconds = (float)FadeIn / SampleRate;
            const float fadeOutSeconds = (float)FadeOut / SampleRate;

            Assert.AreEqual(FadeOutcome.Faded, FadeGeneratedSounds.FadeFile(path, fadeInSeconds, fadeOutSeconds));
            var once = File.ReadAllBytes(path);
            Assert.AreEqual(FadeOutcome.AlreadyFaded, FadeGeneratedSounds.FadeFile(path, fadeInSeconds, fadeOutSeconds));
            Assert.AreEqual(FadeOutcome.OtherFades, FadeGeneratedSounds.FadeFile(path, fadeInSeconds * 2f, fadeOutSeconds));

            CollectionAssert.AreEqual(once, File.ReadAllBytes(path));
            var faded = WavPcm16.Read(once);
            Assert.AreEqual(0, faded.Samples[Lead]);
            Assert.AreEqual(0, faded.Samples[Lead + Sounding - 1]);
        }

        [Test]
        public void GeneratedCues_LaunchVanishRefill()
        {
            CollectionAssert.AreEqual(
                new[] { LoopBlast.Runtime.SoundCue.Launch, LoopBlast.Runtime.SoundCue.Vanish, LoopBlast.Runtime.SoundCue.Refill },
                FadeGeneratedSounds.GeneratedCues);
        }

        // A 16-bit mono PCM WAV of samples, with a LIST chunk before the data when asked (as editors write them).
        private static byte[] Wav(short[] samples, bool withList)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                var list = Encoding.ASCII.GetBytes("INFOtest");
                var dataBytes = samples.Length * 2;
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(4 + 8 + 16 + 8 + dataBytes + (withList ? 8 + list.Length : 0));
                writer.Write(Encoding.ASCII.GetBytes("WAVE"));
                writer.Write(Encoding.ASCII.GetBytes("fmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(SampleRate);
                writer.Write(SampleRate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                if (withList)
                {
                    writer.Write(Encoding.ASCII.GetBytes("LIST"));
                    writer.Write(list.Length);
                    writer.Write(list);
                }

                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(dataBytes);
                foreach (var sample in samples)
                {
                    writer.Write(sample);
                }

                writer.Flush();
                return stream.ToArray();
            }
        }
    }
}
