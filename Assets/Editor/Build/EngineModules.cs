using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.EditorTools.Release
{
    /// <summary>One engine module as the Web player's own list describes it.</summary>
    public readonly struct EngineModule
    {
        /// <summary>Creates a module entry.</summary>
        public EngineModule(string name, IReadOnlyList<string> dependencies, bool isPackage)
        {
            Name = name;
            Dependencies = dependencies;
            IsPackage = isPackage;
        }

        /// <summary>The module's name ("Audio").</summary>
        public string Name { get; }

        /// <summary>The modules it cannot run without.</summary>
        public IReadOnlyList<string> Dependencies { get; }

        /// <summary>Whether a built-in package (com.unity.modules.audio) turns it on and off.</summary>
        public bool IsPackage { get; }
    }

    /// <summary>
    /// Which engine modules the game needs and whether the project still has them (Module 54): a module taken out of the
    /// package list while code needs it would only show in a build, so a test asks here first.
    /// </summary>
    public static class EngineModules
    {
        /// <summary>The packages Unity resolved, modules that other packages pull in included.</summary>
        public const string LockPath = "Packages/packages-lock.json";

        /// <summary>The start of every built-in module package's name.</summary>
        public const string PackagePrefix = "com.unity.modules.";

        private const string ModuleListFile = "modules.asset";
        private const string AssemblyPrefix = "UnityEngine.";
        private const string AssemblySuffix = "Module";

        // The list is Unity's YAML: "- name: Audio", "dependencies:" with "- Core" lines, "controlledByBuiltinPackage: 1".
        private static readonly Regex ModuleName = new Regex(@"^\s*- name: (\w+)\s*$");
        private static readonly Regex Dependency = new Regex(@"^\s*- (\w+)\s*$");
        private static readonly Regex PackageFlag = new Regex(@"^\s*controlledByBuiltinPackage: (\d)\s*$");
        private static readonly Regex ResolvedPackage = new Regex("^ {4}\"" + Regex.Escape(PackagePrefix) + "(\\w+)\": \\{", RegexOptions.Multiline);

        /// <summary>The module list of the installed Web Build Support, or null when that support is not installed.</summary>
        public static string ReadModuleList()
        {
            var engine = BuildPipeline.GetPlaybackEngineDirectory(BuildTarget.WebGL, BuildOptions.None);
            var path = string.IsNullOrEmpty(engine) ? null : Path.Combine(engine, ModuleListFile);
            return path != null && File.Exists(path) ? File.ReadAllText(path) : null;
        }

        /// <summary>The text of <see cref="LockPath"/>.</summary>
        public static string ReadLock() => File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, LockPath));

        /// <summary>The modules in a module list's <paramref name="text"/>.</summary>
        public static IReadOnlyList<EngineModule> ParseModules(string text)
        {
            var modules = new List<EngineModule>();
            string name = null;
            var dependencies = new List<string>();
            foreach (var line in (text ?? throw new ArgumentNullException(nameof(text))).Split('\n'))
            {
                var named = ModuleName.Match(line);
                if (named.Success)
                {
                    name = named.Groups[1].Value;
                    dependencies = new List<string>();
                    continue;
                }

                var dependency = Dependency.Match(line);
                if (dependency.Success)
                {
                    dependencies.Add(dependency.Groups[1].Value);
                    continue;
                }

                // The flag is a module's last line.
                var flag = PackageFlag.Match(line);
                if (flag.Success && name != null)
                {
                    modules.Add(new EngineModule(name, dependencies, flag.Groups[1].Value != "0"));
                    name = null;
                }
            }

            return modules;
        }

        /// <summary>The built-in modules a lock file's <paramref name="text"/> resolves, by the last part of the package name ("audio").</summary>
        public static ISet<string> ParseResolved(string text)
        {
            var resolved = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match match in ResolvedPackage.Matches(text ?? throw new ArgumentNullException(nameof(text))))
            {
                resolved.Add(match.Groups[1].Value);
            }

            return resolved;
        }

        /// <summary>The module an engine assembly belongs to ("UnityEngine.AudioModule" gives "Audio"), or null for any other assembly.</summary>
        public static string ModuleOf(AssemblyName assembly)
        {
            var name = assembly.Name;
            return name.Length > AssemblyPrefix.Length + AssemblySuffix.Length && name.StartsWith(AssemblyPrefix, StringComparison.Ordinal)
                   && name.EndsWith(AssemblySuffix, StringComparison.Ordinal)
                ? name.Substring(AssemblyPrefix.Length, name.Length - AssemblyPrefix.Length - AssemblySuffix.Length)
                : null;
        }

        /// <summary>
        /// One line per module that <paramref name="needed"/>, or anything it depends on, needs and
        /// <paramref name="resolved"/> lacks: the package to add and why. Empty when nothing is missing.
        /// </summary>
        public static IReadOnlyList<string> Missing(IReadOnlyList<EngineModule> modules, ISet<string> resolved, IEnumerable<string> needed)
        {
            var byName = new Dictionary<string, EngineModule>(StringComparer.Ordinal);
            foreach (var module in modules)
            {
                byName[module.Name] = module;
            }

            var lines = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var open = new Queue<(string Name, string Reason)>();
            foreach (var name in needed)
            {
                open.Enqueue((name, "the code uses it"));
            }

            while (open.Count > 0)
            {
                var (name, reason) = open.Dequeue();
                if (!seen.Add(name))
                {
                    continue;
                }

                if (!byName.TryGetValue(name, out var module))
                {
                    lines.Add($"{name}: not a module of the Web player ({reason})");
                    continue;
                }

                if (module.IsPackage && !resolved.Contains(name))
                {
                    lines.Add($"{PackagePrefix}{name.ToLowerInvariant()}: {reason}");
                }

                foreach (var dependency in module.Dependencies)
                {
                    open.Enqueue((dependency, $"{name} depends on it"));
                }
            }

            return lines;
        }
    }
}
