using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using LoopBlast.Serialization;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 54 (D93): Assets/link.xml, the list of what managed stripping must keep. A wrong name in it is ignored by the
    /// build without a word, so every entry must exist and say why it is there, and the records JsonUtility fills are kept.
    /// </summary>
    public sealed class LinkXmlTests
    {
        private const string FileName = "link.xml";
        private const string KeepAll = "all";

        private static XElement Root() =>
            XDocument.Load(Path.Combine(Application.dataPath, FileName)).Root ?? throw new InvalidDataException(FileName + " has no root");

        private static string NameOf(XElement entry) => (string)entry.Attribute("fullname");

        private static Assembly Loaded(string name) => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(assembly => assembly.GetName().Name == name);

        // The linker writes a nested type with "/", reflection with "+".
        [Test]
        public void Entries_AllExist()
        {
            var assemblies = Root().Elements("assembly").ToList();
            CollectionAssert.IsNotEmpty(assemblies);
            foreach (var entry in assemblies)
            {
                var assembly = Loaded(NameOf(entry));
                Assert.IsNotNull(assembly, NameOf(entry));
                foreach (var type in entry.Elements("type"))
                {
                    Assert.IsNotNull(assembly.GetType(NameOf(type).Replace('/', '+')), NameOf(type));
                }
            }
        }

        [Test]
        public void Entries_AllHaveReason()
        {
            foreach (var entry in Root().Elements("assembly"))
            {
                Assert.IsInstanceOf<XComment>(entry.PreviousNode, $"{NameOf(entry)}: a comment before it says why it is kept");
            }
        }

        // Every record in the serialization assembly: private nested types and those only an array field names, included.
        [Test]
        public void JsonUtilityTypes_AllKept()
        {
            var serialization = typeof(LevelJson).Assembly;
            var records = serialization.GetTypes().Where(type => type.IsSerializable && type.IsClass && !type.IsAbstract
                                                                 && !typeof(Delegate).IsAssignableFrom(type)
                                                                 && type.Name.IndexOf('<') < 0).ToList();
            CollectionAssert.IsNotEmpty(records);

            var kept = Root().Elements("assembly").Where(entry => (string)entry.Attribute("preserve") == KeepAll).Select(NameOf).ToList();
            CollectionAssert.Contains(kept, serialization.GetName().Name);

            // A field of another assembly's type would need an entry of its own.
            foreach (var record in records)
            {
                foreach (var field in record.GetFields(BindingFlags.Public | BindingFlags.Instance))
                {
                    var type = ElementOf(field.FieldType);
                    Assert.IsTrue(type.IsPrimitive || type == typeof(string) || kept.Contains(type.Assembly.GetName().Name),
                        $"{record.Name}.{field.Name} is a {type.FullName}, which link.xml does not keep");
                }
            }
        }

        private static Type ElementOf(Type type) =>
            type.IsArray ? type.GetElementType()
            : type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? type.GetGenericArguments()[0]
            : type;
    }
}
