using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using UnityEditor.Compilation;
using UnityEngine;
using Assembly = System.Reflection.Assembly;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>An engine class that the game's code makes at runtime.</summary>
    public readonly struct CodeMadeClass
    {
        /// <summary>Creates an entry.</summary>
        public CodeMadeClass(string className, string module, string madeBy)
        {
            ClassName = className;
            Module = module;
            MadeBy = madeBy;
        }

        /// <summary>The engine class ("SpriteRenderer").</summary>
        public string ClassName { get; }

        /// <summary>Its engine module ("Core").</summary>
        public string Module { get; }

        /// <summary>The first method found making it ("SpriteLibrary.MakeSprite").</summary>
        public string MadeBy { get; }
    }

    /// <summary>
    /// The engine classes the game makes in code (Module 54). Nearly everything on screen is made that way, so no scene or
    /// prefab names it, and Strip Engine Code could leave such a class out; the game would then fail only in the player.
    /// The list is read from the compiled code (new, AddComponent, the static Create methods, and what a component
    /// requires), and the build report compares it with the classes the build registered.
    /// </summary>
    public static class CodeMadeClasses
    {
        /// <summary>The build's own list of engine classes, written by the Web build, relative to the project root.</summary>
        public const string RegistrationPath = "Library/Bee/artifacts/WebGL/il2cppOutput/UnityClassRegistration.cpp";

        private const string GameAssemblyPrefix = "LoopBlast.";
        private const string TweenModulesAssembly = "DOTween.Modules";
        private const string AddComponentMethod = "AddComponent";
        private const string CreateMethodPrefix = "Create";

        // Two-byte opcodes start with this byte.
        private const byte TwoByteMarker = 0xFE;
        private const int ByteBits = 8;

        private const BindingFlags AllDeclared =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

        // "RegisterUnityClass<UI::RectTransform>("Core");": the name after the last "::".
        private static readonly Regex Registered = new Regex(@"RegisterUnityClass<(?:\w+::)*(\w+)>");

        /// <summary>The loaded assemblies of the player that hold the game's own code and DOTween's modules.</summary>
        public static IReadOnlyList<Assembly> RuntimeAssemblies()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var assembly in CompilationPipeline.GetAssemblies(AssembliesType.PlayerWithoutTestAssemblies))
            {
                if (assembly.name.StartsWith(GameAssemblyPrefix, StringComparison.Ordinal) || assembly.name == TweenModulesAssembly)
                {
                    names.Add(assembly.name);
                }
            }

            var loaded = new List<Assembly>();
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (names.Contains(assembly.GetName().Name))
                {
                    loaded.Add(assembly);
                }
            }

            return loaded;
        }

        /// <summary>Every engine class the methods of <paramref name="assemblies"/> make, sorted by name.</summary>
        public static IReadOnlyList<CodeMadeClass> Find(IEnumerable<Assembly> assemblies)
        {
            var opCodes = OpCodesByValue();
            var found = new SortedDictionary<string, CodeMadeClass>(StringComparer.Ordinal);
            foreach (var assembly in assemblies)
            {
                foreach (var type in assembly.GetTypes())
                {
                    foreach (var method in type.GetMethods(AllDeclared))
                    {
                        Read(method, opCodes, found);
                    }

                    foreach (var constructor in type.GetConstructors(AllDeclared))
                    {
                        Read(constructor, opCodes, found);
                    }
                }
            }

            return new List<CodeMadeClass>(found.Values);
        }

        /// <summary>The engine classes named in the build's registration file's <paramref name="text"/>.</summary>
        public static ISet<string> ParseRegistered(string text)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (Match match in Registered.Matches(text ?? throw new ArgumentNullException(nameof(text))))
            {
                names.Add(match.Groups[1].Value);
            }

            return names;
        }

        /// <summary>The entries of <paramref name="made"/> that <paramref name="registered"/> does not hold.</summary>
        public static IReadOnlyList<CodeMadeClass> Missing(IEnumerable<CodeMadeClass> made, ISet<string> registered)
        {
            var missing = new List<CodeMadeClass>();
            foreach (var entry in made)
            {
                if (!registered.Contains(entry.ClassName))
                {
                    missing.Add(entry);
                }
            }

            return missing;
        }

        /// <summary>
        /// The classes the game makes that the last Web build left out, or null when the build wrote no list (so the report
        /// says "not checked" instead of "fine").
        /// </summary>
        public static IReadOnlyList<CodeMadeClass> MissingFromBuild()
        {
            var path = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, RegistrationPath);
            if (!File.Exists(path))
            {
                return null;
            }

            var registered = ParseRegistered(File.ReadAllText(path));
            return registered.Count == 0 ? null : Missing(Find(RuntimeAssemblies()), registered);
        }

        // Walks one method's instructions and notes what each call or new makes.
        private static void Read(MethodBase method, IReadOnlyDictionary<int, OpCode> opCodes, IDictionary<string, CodeMadeClass> found)
        {
            var code = method.GetMethodBody()?.GetILAsByteArray();
            if (code == null)
            {
                return;
            }

            var position = 0;
            while (position < code.Length)
            {
                int value = code[position++];
                if (value == TwoByteMarker)
                {
                    value = (value << ByteBits) | code[position++];
                }

                var opCode = opCodes[value];
                if (opCode.OperandType == OperandType.InlineMethod && Resolve(method, BitConverter.ToInt32(code, position)) is { } called)
                {
                    var madeBy = $"{method.DeclaringType?.Name}.{method.Name}";
                    if (opCode == OpCodes.Newobj)
                    {
                        Add(called.DeclaringType, madeBy, found);
                    }
                    else if (called.Name == AddComponentMethod && called.IsGenericMethod)
                    {
                        Add(called.GetGenericArguments()[0], madeBy, found);
                    }
                    else if (called.IsStatic && called.Name.StartsWith(CreateMethodPrefix, StringComparison.Ordinal)
                             && called is MethodInfo create && create.ReturnType == create.DeclaringType)
                    {
                        Add(create.ReturnType, madeBy, found);
                    }
                }

                position += OperandSize(opCode.OperandType, code, position);
            }
        }

        // An engine class counts itself; a script counts what it and its bases require (TextMeshPro needs a MeshRenderer).
        private static void Add(Type type, string madeBy, IDictionary<string, CodeMadeClass> found)
        {
            if (type == null || type.IsGenericParameter || !typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                return;
            }

            var module = EngineModules.ModuleOf(type.Assembly.GetName());
            if (module != null)
            {
                if (found.ContainsKey(type.Name))
                {
                    return;
                }

                found.Add(type.Name, new CodeMadeClass(type.Name, module, madeBy));
            }

            foreach (RequireComponent required in type.GetCustomAttributes(typeof(RequireComponent), true))
            {
                Add(required.m_Type0, madeBy, found);
                Add(required.m_Type1, madeBy, found);
                Add(required.m_Type2, madeBy, found);
            }
        }

        private static MethodBase Resolve(MethodBase method, int token)
        {
            var typeArguments = method.DeclaringType != null && method.DeclaringType.IsGenericType ? method.DeclaringType.GetGenericArguments() : null;
            var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;
            return method.Module.ResolveMethod(token, typeArguments, methodArguments);
        }

        private static IReadOnlyDictionary<int, OpCode> OpCodesByValue()
        {
            var opCodes = new Dictionary<int, OpCode>();
            foreach (var field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.GetValue(null) is OpCode opCode)
                {
                    opCodes[(ushort)opCode.Value] = opCode;
                }
            }

            return opCodes;
        }

        // The operand's bytes after the opcode (ECMA-335, III.1.9).
        private static int OperandSize(OperandType operand, byte[] code, int position)
        {
            switch (operand)
            {
                case OperandType.InlineNone:
                    return 0;
                case OperandType.ShortInlineBrTarget:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineVar:
                    return sizeof(byte);
                case OperandType.InlineVar:
                    return sizeof(short);
                case OperandType.InlineI8:
                case OperandType.InlineR:
                    return sizeof(long);
                case OperandType.InlineSwitch:
                    return sizeof(int) * (1 + BitConverter.ToInt32(code, position));
                default:
                    return sizeof(int);
            }
        }
    }
}
