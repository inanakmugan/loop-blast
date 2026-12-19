using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LoopBlast.EditorTools.Audio
{
    /// <summary>
    /// A 16-bit PCM WAV file as its chunks (Module 50 device fixes): the format, the samples and every other chunk in its
    /// order, so writing it back changes only the samples and the fade mark. Pure: bytes in, bytes out.
    /// </summary>
    public sealed class WavPcm16
    {
        /// <summary>The chunk id of the fade mark this tool writes (an unknown chunk, which RIFF readers skip).</summary>
        public const string FadeMarkId = "LBfd";

        private const string RiffId = "RIFF";
        private const string WaveId = "WAVE";
        private const string FormatId = "fmt ";
        private const string DataId = "data";
        private const int PcmFormat = 1;
        private const int BitsPerSample = 16;
        private const int BytesPerSample = 2;
        private const int IdBytes = 4;
        private const int ChunkHeaderBytes = 8;
        private const int RiffHeaderBytes = 12;
        private const int FormatChannelsOffset = 2;
        private const int FormatSampleRateOffset = 4;
        private const int FormatBitsOffset = 14;
        private const int MinFormatBytes = 16;

        private readonly List<KeyValuePair<string, byte[]>> chunks;

        private WavPcm16(List<KeyValuePair<string, byte[]>> chunks, int channels, int sampleRate, short[] samples)
        {
            this.chunks = chunks;
            Channels = channels;
            SampleRate = sampleRate;
            Samples = samples;
        }

        /// <summary>Channel count.</summary>
        public int Channels { get; }

        /// <summary>Samples per second.</summary>
        public int SampleRate { get; }

        /// <summary>The samples, interleaved; changed in place by <see cref="WavEdgeFade.Apply"/>.</summary>
        public short[] Samples { get; }

        /// <summary>The fade mark's text, or null when the file has none.</summary>
        public string FadeMark
        {
            get
            {
                foreach (var chunk in chunks)
                {
                    if (chunk.Key == FadeMarkId)
                    {
                        return Encoding.ASCII.GetString(chunk.Value).TrimEnd('\0');
                    }
                }

                return null;
            }
        }

        /// <summary>Reads <paramref name="bytes"/>; throws with the reason when it is not a mono or stereo 16-bit PCM WAV.</summary>
        public static WavPcm16 Read(byte[] bytes)
        {
            if (bytes == null || bytes.Length < RiffHeaderBytes || Id(bytes, 0) != RiffId || Id(bytes, ChunkHeaderBytes) != WaveId)
            {
                throw new FormatException("Not a RIFF WAVE file.");
            }

            var chunks = new List<KeyValuePair<string, byte[]>>();
            var position = RiffHeaderBytes;
            while (position + ChunkHeaderBytes <= bytes.Length)
            {
                var id = Id(bytes, position);
                var size = BitConverter.ToInt32(bytes, position + IdBytes);
                if (size < 0 || position + ChunkHeaderBytes + size > bytes.Length)
                {
                    throw new FormatException($"Chunk {id} runs past the end of the file.");
                }

                var body = new byte[size];
                Array.Copy(bytes, position + ChunkHeaderBytes, body, 0, size);
                chunks.Add(new KeyValuePair<string, byte[]>(id, body));
                position += ChunkHeaderBytes + size + (size & 1);
            }

            var format = Find(chunks, FormatId) ?? throw new FormatException("No fmt chunk.");
            var data = Find(chunks, DataId) ?? throw new FormatException("No data chunk.");
            if (format.Length < MinFormatBytes || BitConverter.ToInt16(format, 0) != PcmFormat || BitConverter.ToInt16(format, FormatBitsOffset) != BitsPerSample)
            {
                throw new FormatException("Only 16-bit PCM WAV files are supported.");
            }

            var samples = new short[data.Length / BytesPerSample];
            Buffer.BlockCopy(data, 0, samples, 0, samples.Length * BytesPerSample);
            return new WavPcm16(chunks, BitConverter.ToInt16(format, FormatChannelsOffset), BitConverter.ToInt32(format, FormatSampleRateOffset), samples);
        }

        /// <summary>The file's bytes: every chunk in its order, the samples as they are now, and the fade mark set to <paramref name="fadeMark"/>.</summary>
        public byte[] Write(string fadeMark)
        {
            var data = new byte[Samples.Length * BytesPerSample];
            Buffer.BlockCopy(Samples, 0, data, 0, data.Length);
            var written = new List<KeyValuePair<string, byte[]>>();
            foreach (var chunk in chunks)
            {
                if (chunk.Key == FadeMarkId)
                {
                    continue;
                }

                written.Add(chunk.Key == DataId ? new KeyValuePair<string, byte[]>(DataId, data) : chunk);
            }

            if (fadeMark != null)
            {
                written.Add(new KeyValuePair<string, byte[]>(FadeMarkId, Encoding.ASCII.GetBytes(fadeMark)));
            }

            var length = RiffHeaderBytes;
            foreach (var chunk in written)
            {
                length += ChunkHeaderBytes + chunk.Value.Length + (chunk.Value.Length & 1);
            }

            var bytes = new byte[length];
            Encoding.ASCII.GetBytes(RiffId, 0, IdBytes, bytes, 0);
            BitConverter.GetBytes(length - ChunkHeaderBytes).CopyTo(bytes, IdBytes);
            Encoding.ASCII.GetBytes(WaveId, 0, IdBytes, bytes, ChunkHeaderBytes);
            var position = RiffHeaderBytes;
            foreach (var chunk in written)
            {
                Encoding.ASCII.GetBytes(chunk.Key, 0, IdBytes, bytes, position);
                BitConverter.GetBytes(chunk.Value.Length).CopyTo(bytes, position + IdBytes);
                chunk.Value.CopyTo(bytes, position + ChunkHeaderBytes);
                position += ChunkHeaderBytes + chunk.Value.Length + (chunk.Value.Length & 1);
            }

            return bytes;
        }

        private static string Id(byte[] bytes, int offset) => Encoding.ASCII.GetString(bytes, offset, IdBytes);

        private static byte[] Find(List<KeyValuePair<string, byte[]>> chunks, string id)
        {
            foreach (var chunk in chunks)
            {
                if (chunk.Key == id)
                {
                    return chunk.Value;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// The edge fades of a generated sound (Module 50 device fixes): a raised-cosine fade-in from the sound's onset (the
    /// first non-zero sample, after any lead silence) and a fade-out over its last samples before the trailing silence, so
    /// the first and last sounding samples are 0 and nothing clicks. Each fade is at most half the sounding part. Pure.
    /// </summary>
    public static class WavEdgeFade
    {
        /// <summary>The fade mark for fades of <paramref name="fadeInSamples"/> and <paramref name="fadeOutSamples"/> samples.</summary>
        public static string Mark(int fadeInSamples, int fadeOutSamples) =>
            string.Format(CultureInfo.InvariantCulture, "fadeIn={0};fadeOut={1}", fadeInSamples, fadeOutSamples);

        /// <summary>Samples in <paramref name="seconds"/> at <paramref name="sampleRate"/>, at least 1.</summary>
        public static int SampleCount(float seconds, int sampleRate) => Math.Max(1, (int)Math.Round(seconds * sampleRate));

        /// <summary>The first frame with a non-zero sample in any channel, or -1 for silence.</summary>
        public static int Onset(short[] samples, int channels)
        {
            for (var i = 0; i < samples.Length; i++)
            {
                if (samples[i] != 0)
                {
                    return i / channels;
                }
            }

            return -1;
        }

        /// <summary>One past the last frame with a non-zero sample, or 0 for silence.</summary>
        public static int End(short[] samples, int channels)
        {
            for (var i = samples.Length - 1; i >= 0; i--)
            {
                if (samples[i] != 0)
                {
                    return i / channels + 1;
                }
            }

            return 0;
        }

        /// <summary>The raised-cosine gain <paramref name="index"/> frames into a fade of <paramref name="length"/>: 0 at 0, rising to 1.</summary>
        public static double Gain(int index, int length) => length <= 0 ? 1.0 : 0.5 - 0.5 * Math.Cos(Math.PI * Math.Min(index, length) / length);

        /// <summary>Fades <paramref name="samples"/> in place; nothing for a silent clip.</summary>
        public static void Apply(short[] samples, int channels, int fadeInFrames, int fadeOutFrames)
        {
            var onset = Onset(samples, channels);
            if (onset < 0)
            {
                return;
            }

            var end = End(samples, channels);
            var half = (end - onset) / 2;
            var fadeIn = Math.Min(fadeInFrames, half);
            var fadeOut = Math.Min(fadeOutFrames, half);
            for (var frame = 0; frame < fadeIn; frame++)
            {
                Scale(samples, channels, onset + frame, Gain(frame, fadeIn));
            }

            for (var frame = 0; frame < fadeOut; frame++)
            {
                Scale(samples, channels, end - 1 - frame, Gain(frame, fadeOut));
            }
        }

        private static void Scale(short[] samples, int channels, int frame, double gain)
        {
            for (var channel = 0; channel < channels; channel++)
            {
                var index = frame * channels + channel;
                samples[index] = (short)Math.Round(samples[index] * gain);
            }
        }
    }
}
