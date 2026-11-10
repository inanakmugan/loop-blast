using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace UnityEngine
{
    /// <summary>
    /// CI-only stand-in for Unity's JsonUtility, covering what the level and
    /// save DTOs use: public fields of type int, long, float, bool, string, string[],
    /// [Serializable] classes and arrays of them. Writing reproduces Unity's output byte for
    /// byte (fields in declaration order, 4-space pretty print, null strings as
    /// "", null arrays as [], null classes as default instances);
    /// JsonUtilityShimTests proves it on every file in Assets/Resources/Levels.
    /// Reading uses System.Text.Json and, like Unity, leaves no string, array
    /// or nested class null.
    /// </summary>
    public static class JsonUtility
    {
        private const string Indent = "    ";

        private static readonly JsonSerializerOptions ReadOptions = new JsonSerializerOptions { IncludeFields = true };

        /// <summary>Compact JSON of <paramref name="obj"/>.</summary>
        public static string ToJson(object obj) => ToJson(obj, false);

        /// <summary>JSON of <paramref name="obj"/>, pretty-printed as Unity does when <paramref name="prettyPrint"/>.</summary>
        public static string ToJson(object obj, bool prettyPrint)
        {
            if (obj == null)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            WriteObject(builder, obj, obj.GetType(), prettyPrint, 0);
            return builder.ToString();
        }

        /// <summary>Parses <paramref name="json"/>; throws ArgumentException on invalid JSON, as Unity does.</summary>
        public static T FromJson<T>(string json)
        {
            T result;
            try
            {
                result = JsonSerializer.Deserialize<T>(json, ReadOptions);
            }
            catch (JsonException exception)
            {
                throw new ArgumentException("JSON parse error: " + exception.Message, exception);
            }

            if (result != null)
            {
                FillDefaults(result);
            }

            return result;
        }

        private static IEnumerable<FieldInfo> SerializedFields(Type type) =>
            type.GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(field => !field.IsDefined(typeof(NonSerializedAttribute), false))
                .OrderBy(field => field.MetadataToken);

        private static void WriteObject(StringBuilder builder, object obj, Type type, bool pretty, int depth)
        {
            var fields = SerializedFields(type).ToList();
            if (fields.Count == 0)
            {
                builder.Append("{}");
                return;
            }

            builder.Append('{');
            for (var i = 0; i < fields.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                NewLine(builder, pretty, depth + 1);
                builder.Append('"').Append(fields[i].Name).Append('"').Append(pretty ? ": " : ":");
                WriteValue(builder, fields[i].GetValue(obj), fields[i].FieldType, pretty, depth + 1);
            }

            NewLine(builder, pretty, depth);
            builder.Append('}');
        }

        private static void WriteValue(StringBuilder builder, object value, Type type, bool pretty, int depth)
        {
            if (type == typeof(int))
            {
                builder.Append(((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (type == typeof(long))
            {
                builder.Append(((long)value).ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (type == typeof(float))
            {
                // Module 32 (settings volumes): round-trip text; only reading back matters, no level file holds a float.
                builder.Append(((float)value).ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (type == typeof(bool))
            {
                builder.Append((bool)value ? "true" : "false");
            }
            else if (type == typeof(string))
            {
                WriteString(builder, (string)value ?? string.Empty);
            }
            else if (type.IsArray)
            {
                WriteArray(builder, (Array)value, type.GetElementType(), pretty, depth);
            }
            else if (type.IsClass && type.IsDefined(typeof(SerializableAttribute), false))
            {
                WriteObject(builder, value ?? Activator.CreateInstance(type, true), type, pretty, depth);
            }
            else
            {
                throw new NotSupportedException("The JsonUtility CI stand-in does not support field type " + type + ".");
            }
        }

        private static void WriteArray(StringBuilder builder, Array array, Type elementType, bool pretty, int depth)
        {
            if (array == null || array.Length == 0)
            {
                builder.Append("[]");
                return;
            }

            builder.Append('[');
            for (var i = 0; i < array.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }

                NewLine(builder, pretty, depth + 1);
                WriteValue(builder, array.GetValue(i), elementType, pretty, depth + 1);
            }

            NewLine(builder, pretty, depth);
            builder.Append(']');
        }

        private static void NewLine(StringBuilder builder, bool pretty, int depth)
        {
            if (!pretty)
            {
                return;
            }

            builder.Append('\n');
            for (var i = 0; i < depth; i++)
            {
                builder.Append(Indent);
            }
        }

        private static void WriteString(StringBuilder builder, string value)
        {
            builder.Append('"');
            foreach (var c in value)
            {
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    case '\b': builder.Append("\\b"); break;
                    case '\f': builder.Append("\\f"); break;
                    default:
                        if (c < 0x20)
                        {
                            builder.Append("\\u").Append(((int)c).ToString("X4"));
                        }
                        else
                        {
                            builder.Append(c);
                        }

                        break;
                }
            }

            builder.Append('"');
        }

        private static void FillDefaults(object obj)
        {
            foreach (var field in SerializedFields(obj.GetType()))
            {
                var type = field.FieldType;
                var value = field.GetValue(obj);
                if (type == typeof(string))
                {
                    if (value == null)
                    {
                        field.SetValue(obj, string.Empty);
                    }
                }
                else if (type.IsArray)
                {
                    if (value == null)
                    {
                        field.SetValue(obj, Array.CreateInstance(type.GetElementType(), 0));
                    }
                    else
                    {
                        foreach (var item in (Array)value)
                        {
                            if (item != null && !item.GetType().IsPrimitive && !(item is string))
                            {
                                FillDefaults(item);
                            }
                        }
                    }
                }
                else if (type.IsClass && type.IsDefined(typeof(SerializableAttribute), false))
                {
                    if (value == null)
                    {
                        value = Activator.CreateInstance(type, true);
                        field.SetValue(obj, value);
                    }

                    FillDefaults(value);
                }
            }
        }
    }
}
