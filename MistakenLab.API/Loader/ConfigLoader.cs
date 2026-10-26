using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text;

using MistakenLab.API.Features;
using MistakenLab.API.Loader.Plugin;

using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace MistakenLab.API.Loader;

public static class ConfigLoader
{
    private static readonly ISerializer Serializer = new SerializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .Build();

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public static void LoadConfig<TConfig>(Plugin<TConfig> plugin) where TConfig : class, new()
    {
        FileInfo globalConfig = new(Path.Combine(PathManager.GlobalConfigs.FullName, plugin.ConfigName));

        FileInfo target = globalConfig;

        try
        {
            if (!target.Exists)
            {
                plugin.Config = new TConfig();
                Save(plugin.Config, target.FullName);
                ConsoleLogger.Info($"[Config] Generated default config for '{plugin.Name}' at {target.FullName}");
                return;
            }

            string content = File.ReadAllText(target.FullName);

            TConfig deserialized;

            try
            {
                deserialized = Deserializer.Deserialize<TConfig>(content);
            }
            catch (TypeInitializationException)
            {
                deserialized = SimpleDeserialize<TConfig>(content);
            }

            plugin.Config = deserialized ?? new TConfig();

            Save(plugin.Config, target.FullName);

            ConsoleLogger.Info($"[Config] Loaded config for '{plugin.Name}'");
        }
        catch (Exception e)
        {
            plugin.Config = new TConfig();
            ConsoleLogger.Error($"[Config] Failed to load config for '{plugin.Name}', using defaults: {e}");
        }
    }

    private static void Save<TConfig>(TConfig config, string path) where TConfig : class
    {
        try
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string yaml;

            try
            {
                yaml = Serializer.Serialize(config);
            }
            catch (TypeInitializationException)
            {
                yaml = SimpleSerialize(config);
            }

            File.WriteAllText(path, yaml);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Config] Failed to save config to '{path}': {e}");
        }
    }

    private static TConfig SimpleDeserialize<TConfig>(string yaml) where TConfig : class, new()
    {
        TConfig config = new TConfig();
        PropertyInfo[] properties = typeof(TConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        using (StringReader reader = new(yaml))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();

                if (line.Length == 0 || line[0] == '#')
                    continue;

                int colonIndex = line.IndexOf(':');
                if (colonIndex < 0)
                    continue;

                string key = line.Substring(0, colonIndex).Trim();
                string rawValue = colonIndex + 1 < line.Length
                    ? line.Substring(colonIndex + 1).Trim()
                    : string.Empty;

                string pascalKey = ToPascalCase(key);

                PropertyInfo prop = null;
                foreach (PropertyInfo p in properties)
                {
                    if (string.Equals(p.Name, pascalKey, StringComparison.OrdinalIgnoreCase) && p.CanWrite)
                    {
                        prop = p;
                        break;
                    }
                }

                if (prop == null)
                    continue;

                object converted = ConvertValue(rawValue, prop.PropertyType);
                if (converted != null)
                    prop.SetValue(config, converted, null);
            }
        }

        return config;
    }

    private static string ToPascalCase(string underscoredName)
    {
        StringBuilder sb = new();
        bool capitalizeNext = true;

        for (int i = 0; i < underscoredName.Length; i++)
        {
            char c = underscoredName[i];

            if (c == '_')
            {
                capitalizeNext = true;
                continue;
            }

            sb.Append(capitalizeNext ? char.ToUpperInvariant(c) : c);
            capitalizeNext = false;
        }

        return sb.ToString();
    }

    private static object ConvertValue(string raw, Type targetType)
    {
        int commentIndex = raw.IndexOf(" #");
        if (commentIndex >= 0)
            raw = raw.Substring(0, commentIndex).TrimEnd();

        // Handle quoted strings.
        if (raw.Length >= 2)
        {
            if ((raw[0] == '\'' && raw[raw.Length - 1] == '\'') ||
                (raw[0] == '"' && raw[raw.Length - 1] == '"'))
            {
                raw = raw.Substring(1, raw.Length - 2);

                if (targetType == typeof(string))
                    return raw;
            }
        }

        if (raw.Length == 0 || raw == "~" || string.Equals(raw, "null", StringComparison.OrdinalIgnoreCase))
            return targetType == typeof(string) ? null : null;

        if (targetType == typeof(string))
            return raw;

        if (targetType == typeof(bool))
        {
            string lower = raw.ToLowerInvariant();
            if (lower == "true" || lower == "yes")
                return true;
            if (lower == "false" || lower == "no")
                return false;

            return null;
        }

        if (targetType == typeof(int))
            return int.TryParse(raw, out int i) ? (object)i : null;
        if (targetType == typeof(long))
            return long.TryParse(raw, out long l) ? (object)l : null;
        if (targetType == typeof(float))
            return float.TryParse(raw, out float f) ? (object)f : null;
        if (targetType == typeof(double))
            return double.TryParse(raw, out double d) ? (object)d : null;
        if (targetType == typeof(decimal))
            return decimal.TryParse(raw, out decimal m) ? (object)m : null;
        if (targetType == typeof(byte))
            return byte.TryParse(raw, out byte b) ? (object)b : null;
        if (targetType == typeof(short))
            return short.TryParse(raw, out short s) ? (object)s : null;

        if (targetType.IsEnum)
        {
            try
            {
                return Enum.Parse(targetType, raw, true);
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    private static string SimpleSerialize(object config, int indent = 0)
    {
        StringBuilder sb = new();
        string prefix = new string(' ', indent * 2);

        foreach (PropertyInfo prop in config.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (!prop.CanRead || !prop.CanWrite)
                continue;

            string name = ToUnderscored(prop.Name);
            object value = prop.GetValue(config, null);

            if (value == null)
            {
                sb.AppendLine($"{prefix}{name}: ~");
            }
            else if (value is string s)
            {
                sb.AppendLine($"{prefix}{name}: {QuoteIfNeeded(s)}");
            }
            else if (value is bool b)
            {
                sb.AppendLine(b ? $"{prefix}{name}: true" : $"{prefix}{name}: false");
            }
            else if (value is IList list)
            {
                sb.AppendLine($"{prefix}{name}:");
                foreach (object item in list)
                    sb.AppendLine($"{prefix}- {FormatScalar(item)}");
            }
            else if (IsScalar(value))
            {
                sb.AppendLine($"{prefix}{name}: {value}");
            }
            else
            {
                sb.AppendLine($"{prefix}{name}:");
                sb.Append(SimpleSerialize(value, indent + 1));
            }
        }

        return sb.ToString();
    }

    private static string ToUnderscored(string name)
    {
        StringBuilder sb = new();

        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];

            if (char.IsUpper(c) && i > 0)
                sb.Append('_');

            sb.Append(char.ToLowerInvariant(c));
        }

        return sb.ToString();
    }

    private static bool IsScalar(object value)
    {
        Type type = value.GetType();
        return type.IsPrimitive || type.IsEnum || value is decimal;
    }

    private static string FormatScalar(object value)
    {
        if (value == null)
            return "~";
        if (value is string s)
            return QuoteIfNeeded(s);
        if (value is bool b)
            return b ? "true" : "false";

        return value.ToString();
    }

    private static string QuoteIfNeeded(string value)
    {
        if (value.Length == 0)
            return "''";

        // Special strings.
        foreach (char c in value)
        {
            if (c == ':' || c == '#' || c == '\'' || c == '"' ||
                c == '{' || c == '}' || c == '[' || c == ']' ||
                c == ',' || c == '&' || c == '*' || c == '!' ||
                c == '|' || c == '>' || c == '%' || c == '@' ||
                c == '`' || c == '\n' || c == '\r')
            {
                return $"'{value.Replace("'", "''")}'";
            }
        }

        // True or false?
        string lower = value.ToLowerInvariant();
        if (lower == "true" || lower == "false" ||
            lower == "yes" || lower == "no" ||
            lower == "null" || lower == "~")
        {
            return $"'{value}'";
        }

        return value;
    }
}
