using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace LegacyLab.API.Loader;

/// <summary>
/// LegacyLab's YAML serializer, used for plugin configs and <c>permissions.yml</c>. It behaves the same on every
/// game version (YamlDotNet does not work on 5.1.1) and can be used by plugins for their own files.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Public properties with a public getter and setter, and public non-readonly fields, are mapped in declaration
/// order, named in snake_case (<c>MaxPlayers</c> → <c>max_players</c>). Reading also accepts the PascalCase name.</item>
/// <item><see cref="DescriptionAttribute"/> is written as a <c>#</c> comment above the value.</item>
/// <item>Members marked with an attribute named <c>YamlIgnore</c> are skipped; an attribute named <c>YamlMember</c>
/// with an <c>Alias</c> renames the key (YamlDotNet's attributes keep working).</item>
/// <item>Supported values: strings (multi-line strings are written as <c>|</c> blocks), numbers (invariant culture),
/// booleans, enums (by name), <see cref="Nullable{T}"/>, <see cref="DateTime"/>, <see cref="TimeSpan"/>,
/// <see cref="Guid"/>, arrays, lists, sets, dictionaries, nested classes and structs (e.g. <c>Vector3</c>).</item>
/// <item>Missing keys keep the values assigned by the constructor; unknown keys are ignored. Values that cannot be
/// converted keep their defaults and are reported as warnings.</item>
/// </list>
/// </remarks>
public static class Yaml
{
    private const int MaxDepth = 64;

    private static readonly Dictionary<Type, Member[]> MemberCache = new();

    /// <summary>
    /// Serializes an object (or dictionary) to a YAML document.
    /// </summary>
    /// <param name="value">The object to serialize.</param>
    /// <returns>The YAML text.</returns>
    public static string Serialize(object value)
    {
        if (value == null)
            throw new ArgumentNullException(nameof(value));

        if (ToNode(value, 0) is not YamlMap root)
            throw new ArgumentException("Only objects and dictionaries can be serialized as a YAML document.", nameof(value));

        return YamlSyntax.Write(root);
    }

    /// <summary>
    /// Deserializes a YAML document into a new <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target type.</typeparam>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="warnings">Receives messages about values that could not be converted, if not <see langword="null"/>.</param>
    /// <returns>The deserialized object.</returns>
    /// <exception cref="FormatException">The YAML text is invalid.</exception>
    public static T Deserialize<T>(string yaml, ICollection<string> warnings = null) => (T)Deserialize(yaml, typeof(T), warnings);

    /// <summary>
    /// Deserializes a YAML document into a new instance of <paramref name="type"/>.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="type">The target type.</param>
    /// <param name="warnings">Receives messages about values that could not be converted, if not <see langword="null"/>.</param>
    /// <returns>The deserialized object.</returns>
    /// <exception cref="FormatException">The YAML text is invalid.</exception>
    public static object Deserialize(string yaml, Type type, ICollection<string> warnings = null)
    {
        if (type == null)
            throw new ArgumentNullException(nameof(type));

        return FromNode(YamlSyntax.Parse(yaml), type, null, string.Empty, warnings ?? new List<string>(), 0);
    }

    /// <summary>
    /// Applies the values of a YAML document to an existing object; members missing from the document are kept.
    /// </summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="target">The object to update (a class instance).</param>
    /// <param name="warnings">Receives messages about values that could not be converted, if not <see langword="null"/>.</param>
    /// <exception cref="FormatException">The YAML text is invalid.</exception>
    public static void Populate(string yaml, object target, ICollection<string> warnings = null)
    {
        if (target == null)
            throw new ArgumentNullException(nameof(target));

        if (target.GetType().IsValueType)
            throw new ArgumentException("Structs cannot be populated in place; use Deserialize instead.", nameof(target));

        FromNode(YamlSyntax.Parse(yaml), target.GetType(), target, string.Empty, warnings ?? new List<string>(), 0);
    }

    /// <summary>
    /// Converts a member name to the snake_case key used in files (the same convention as YamlDotNet's
    /// <c>UnderscoredNamingConvention</c>).
    /// </summary>
    /// <param name="name">The member name.</param>
    /// <returns>The key.</returns>
    public static string ToSnakeCase(string name)
    {
        if (string.IsNullOrEmpty(name))
            return name;

        StringBuilder builder = new(name.Length + 4);
        builder.Append(char.ToLowerInvariant(name[0]));
        for (int i = 1; i < name.Length; i++)
        {
            char c = name[i];
            if (char.IsUpper(c))
                builder.Append('_').Append(char.ToLowerInvariant(c));
            else
                builder.Append(c);
        }

        return builder.ToString();
    }

    #region Writing

    private static object ToNode(object value, int depth)
    {
        if (depth > MaxDepth)
            throw new InvalidOperationException("The object graph is too deep (or contains a cycle).");

        if (value == null)
            return null;

        Type type = value.GetType();

        if (value is string text)
            return text;

        if (value is char || value is Guid || value is TimeSpan)
            return value.ToString();

        if (value is DateTime date)
            return date.ToString("o", CultureInfo.InvariantCulture);

        if (value is bool flag)
            return new YamlPlain(flag ? "true" : "false");

        if (type.IsEnum)
            return new YamlPlain(value.ToString());

        if (value is float single)
            return new YamlPlain(single.ToString("R", CultureInfo.InvariantCulture));

        if (value is double number)
            return new YamlPlain(number.ToString("R", CultureInfo.InvariantCulture));

        if (type.IsPrimitive || value is decimal)
            return new YamlPlain(Convert.ToString(value, CultureInfo.InvariantCulture));

        if (value is IDictionary dictionary)
        {
            YamlMap map = new();
            foreach (DictionaryEntry entry in dictionary)
                map.Set(Convert.ToString(entry.Key, CultureInfo.InvariantCulture), ToNode(entry.Value, depth + 1));

            return map;
        }

        if (value is IEnumerable enumerable)
        {
            List<object> list = new();
            foreach (object item in enumerable)
                list.Add(ToNode(item, depth + 1));

            return list;
        }

        YamlMap members = new();
        foreach (Member member in GetMembers(type))
            members.Set(member.Key, ToNode(member.Get(value), depth + 1), member.Description);

        return members;
    }

    #endregion

    #region Reading

    private static object FromNode(object node, Type type, object existing, string path, ICollection<string> warnings, int depth)
    {
        if (depth > MaxDepth)
            throw new FormatException("The document is too deeply nested.");

        Type underlying = Nullable.GetUnderlyingType(type);
        if (underlying != null)
        {
            if (node == null)
                return null;

            type = underlying;
        }

        if (node == null)
            return type.IsValueType ? existing ?? Activator.CreateInstance(type) : null;

        if (type == typeof(object))
            return ToPlain(node);

        try
        {
            if (IsScalar(type))
            {
                if (node is string text)
                    return ConvertScalar(text, type);

                warnings.Add($"{DisplayPath(path)}: expected a single value for {type.Name}, found a {(node is YamlMap ? "mapping" : "list")}.");
                return existing ?? (type.IsValueType ? Activator.CreateInstance(type) : null);
            }

            if (TryGetDictionaryTypes(type, out Type keyType, out Type valueType))
                return ReadDictionary(node, type, keyType, valueType, existing, path, warnings, depth);

            if (TryGetElementType(type, out Type elementType))
                return ReadCollection(node, type, elementType, existing, path, warnings, depth);

            return ReadObject(node, type, existing, path, warnings, depth);
        }
        catch (Exception e) when (e is FormatException || e is InvalidCastException || e is OverflowException || e is ArgumentException)
        {
            warnings.Add($"{DisplayPath(path)}: cannot convert '{Describe(node)}' to {type.Name} ({e.Message}); keeping the default.");
            return existing ?? (type.IsValueType ? Activator.CreateInstance(type) : null);
        }
    }

    private static object ReadObject(object node, Type type, object existing, string path, ICollection<string> warnings, int depth)
    {
        if (node is not YamlMap map)
        {
            warnings.Add($"{DisplayPath(path)}: expected a mapping for {type.Name}, found '{Describe(node)}'.");
            return existing;
        }

        object instance = existing;
        if (instance == null)
        {
            if (!type.IsValueType && type.GetConstructor(Type.EmptyTypes) == null)
            {
                warnings.Add($"{DisplayPath(path)}: {type.Name} has no parameterless constructor.");
                return null;
            }

            instance = Activator.CreateInstance(type);
        }

        Member[] members = GetMembers(type);
        foreach (KeyValuePair<string, object> entry in map)
        {
            Member member = FindMember(members, entry.Key);
            if (member == null)
                continue;

            string memberPath = path.Length == 0 ? entry.Key : path + "." + entry.Key;
            object current = member.Get(instance);
            object value = FromNode(entry.Value, member.Type, current, memberPath, warnings, depth + 1);

            try
            {
                member.Set(instance, value);
            }
            catch (Exception e)
            {
                warnings.Add($"{memberPath}: could not be set ({(e is TargetInvocationException tie ? tie.InnerException?.Message : e.Message)}).");
            }
        }

        return instance;
    }

    private static object ReadCollection(object node, Type type, Type elementType, object existing, string path, ICollection<string> warnings, int depth)
    {
        IList items;
        if (node is List<object> list)
        {
            items = list;
        }
        else if (node is string && IsScalar(elementType))
        {
            // A single value where a list is expected is read as a one-element list.
            items = new List<object> { node };
        }
        else
        {
            warnings.Add($"{DisplayPath(path)}: expected a list, found '{Describe(node)}'.");
            return existing;
        }

        IList result = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(elementType));
        for (int i = 0; i < items.Count; i++)
            result.Add(FromNode(items[i], elementType, null, $"{path}[{i}]", warnings, depth + 1));

        if (type.IsArray)
        {
            Array array = Array.CreateInstance(elementType, result.Count);
            result.CopyTo(array, 0);
            return array;
        }

        if (type.IsAssignableFrom(result.GetType()))
            return result;

        // Other collection types (HashSet<T>, ...): create and fill through Add.
        object collection = Activator.CreateInstance(type);
        MethodInfo add = type.GetMethod("Add", new[] { elementType });
        if (add == null)
            throw new ArgumentException($"{type.Name} has no Add({elementType.Name}) method.");

        foreach (object item in result)
            add.Invoke(collection, new[] { item });

        return collection;
    }

    private static object ReadDictionary(object node, Type type, Type keyType, Type valueType, object existing, string path, ICollection<string> warnings, int depth)
    {
        if (node is not YamlMap map)
        {
            warnings.Add($"{DisplayPath(path)}: expected a mapping, found '{Describe(node)}'.");
            return existing;
        }

        Type concrete = type.IsInterface ? typeof(Dictionary<,>).MakeGenericType(keyType, valueType) : type;
        IDictionary dictionary = (IDictionary)Activator.CreateInstance(concrete);

        foreach (KeyValuePair<string, object> entry in map)
        {
            object key = ConvertScalar(entry.Key, keyType);
            dictionary[key] = FromNode(entry.Value, valueType, null, path.Length == 0 ? entry.Key : path + "." + entry.Key, warnings, depth + 1);
        }

        return dictionary;
    }

    private static object ToPlain(object node)
    {
        switch (node)
        {
            case YamlMap map:
                Dictionary<string, object> dictionary = new(StringComparer.OrdinalIgnoreCase);
                foreach (KeyValuePair<string, object> entry in map)
                    dictionary[entry.Key] = ToPlain(entry.Value);

                return dictionary;

            case List<object> list:
                List<object> items = new(list.Count);
                foreach (object item in list)
                    items.Add(ToPlain(item));

                return items;

            default:
                return node;
        }
    }

    private static bool IsScalar(Type type) =>
        type.IsPrimitive || type.IsEnum || type == typeof(string) || type == typeof(decimal) ||
        type == typeof(DateTime) || type == typeof(TimeSpan) || type == typeof(Guid);

    private static object ConvertScalar(string text, Type type)
    {
        if (type == typeof(string))
            return text;

        if (text == null)
            throw new FormatException("the value is empty");

        if (type == typeof(bool))
        {
            switch (text.ToLowerInvariant())
            {
                case "true":
                case "yes":
                case "on":
                case "1":
                    return true;
                case "false":
                case "no":
                case "off":
                case "0":
                    return false;
                default:
                    throw new FormatException("expected true or false");
            }
        }

        if (type == typeof(char))
        {
            if (text.Length != 1)
                throw new FormatException("expected a single character");

            return text[0];
        }

        if (type.IsEnum)
            return Enum.Parse(type, text.Replace('|', ','), true);

        if (type == typeof(float) || type == typeof(double))
        {
            double special = text.ToLowerInvariant() switch
            {
                ".nan" => double.NaN,
                ".inf" or "+.inf" => double.PositiveInfinity,
                "-.inf" => double.NegativeInfinity,
                _ => 0,
            };

            if (special != 0 || double.IsNaN(special))
                return type == typeof(float) ? (object)(float)special : special;
        }

        if (type == typeof(DateTime))
            return DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

        if (type == typeof(TimeSpan))
            return TimeSpan.Parse(text);

        if (type == typeof(Guid))
            return new Guid(text);

        return Convert.ChangeType(text, type, CultureInfo.InvariantCulture);
    }

    #endregion

    #region Type inspection

    private static bool TryGetDictionaryTypes(Type type, out Type keyType, out Type valueType)
    {
        foreach (Type candidate in SelfAndInterfaces(type))
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IDictionary<,>))
            {
                Type[] arguments = candidate.GetGenericArguments();
                keyType = arguments[0];
                valueType = arguments[1];
                return typeof(IDictionary).IsAssignableFrom(type.IsInterface ? typeof(Dictionary<,>).MakeGenericType(arguments) : type);
            }
        }

        keyType = valueType = null;
        return false;
    }

    private static bool TryGetElementType(Type type, out Type elementType)
    {
        if (type.IsArray)
        {
            elementType = type.GetElementType();
            return true;
        }

        foreach (Type candidate in SelfAndInterfaces(type))
        {
            if (candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                elementType = candidate.GetGenericArguments()[0];
                return true;
            }
        }

        elementType = null;
        return false;
    }

    private static IEnumerable<Type> SelfAndInterfaces(Type type)
    {
        yield return type;
        foreach (Type candidate in type.GetInterfaces())
            yield return candidate;
    }

    private static Member FindMember(Member[] members, string key)
    {
        foreach (Member member in members)
        {
            if (string.Equals(member.Key, key, StringComparison.OrdinalIgnoreCase))
                return member;
        }

        string normalized = Normalize(key);
        foreach (Member member in members)
        {
            if (Normalize(member.Name) == normalized)
                return member;
        }

        return null;
    }

    private static string Normalize(string name) => name.Replace("_", string.Empty).Replace("-", string.Empty).ToLowerInvariant();

    private static Member[] GetMembers(Type type)
    {
        lock (MemberCache)
        {
            if (MemberCache.TryGetValue(type, out Member[] cached))
                return cached;

            List<KeyValuePair<int, Member>> found = new();

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetIndexParameters().Length > 0 || property.GetGetMethod() == null || property.GetSetMethod() == null || IsIgnored(property))
                    continue;

                found.Add(new KeyValuePair<int, Member>(property.MetadataToken, new Member(
                    property.Name,
                    GetKey(property),
                    property.PropertyType,
                    GetDescription(property),
                    instance => property.GetValue(instance, null),
                    (instance, value) => property.SetValue(instance, value, null))));
            }

            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                if (field.IsInitOnly || field.IsLiteral || IsIgnored(field))
                    continue;

                found.Add(new KeyValuePair<int, Member>(field.MetadataToken, new Member(
                    field.Name,
                    GetKey(field),
                    field.FieldType,
                    GetDescription(field),
                    field.GetValue,
                    field.SetValue)));
            }

            // Properties first, then fields, each in declaration order: metadata tokens grow in declaration order
            // within their table, and the table id (top byte) of fields (0x04) is lower than that of properties (0x17).
            found.Sort((a, b) =>
            {
                bool aIsField = (a.Key >> 24) == 0x04;
                bool bIsField = (b.Key >> 24) == 0x04;
                return aIsField != bIsField ? (aIsField ? 1 : -1) : a.Key.CompareTo(b.Key);
            });
            Member[] members = new Member[found.Count];
            for (int i = 0; i < found.Count; i++)
                members[i] = found[i].Value;

            MemberCache[type] = members;
            return members;
        }
    }

    private static bool IsIgnored(MemberInfo member)
    {
        foreach (object attribute in member.GetCustomAttributes(true))
        {
            string name = attribute.GetType().Name;
            if (name == "YamlIgnoreAttribute" || name == "NonSerializedAttribute")
                return true;
        }

        return false;
    }

    private static string GetKey(MemberInfo member)
    {
        foreach (object attribute in member.GetCustomAttributes(true))
        {
            if (attribute.GetType().Name != "YamlMemberAttribute")
                continue;

            PropertyInfo alias = attribute.GetType().GetProperty("Alias");
            if (alias?.GetValue(attribute, null) is string name && name.Length > 0)
                return name;
        }

        return ToSnakeCase(member.Name);
    }

    private static string GetDescription(MemberInfo member)
    {
        object[] attributes = member.GetCustomAttributes(typeof(DescriptionAttribute), true);
        return attributes.Length > 0 ? ((DescriptionAttribute)attributes[0]).Description : null;
    }

    private static string DisplayPath(string path) => path.Length == 0 ? "(root)" : path;

    private static string Describe(object node) => node switch
    {
        YamlMap => "a mapping",
        List<object> => "a list",
        string text => text.Length > 40 ? text.Substring(0, 40) + "..." : text,
        _ => "null",
    };

    private sealed class Member
    {
        public Member(string name, string key, Type type, string description, Func<object, object> get, Action<object, object> set)
        {
            Name = name;
            Key = key;
            Type = type;
            Description = description;
            Get = get;
            Set = set;
        }

        public string Name { get; }

        public string Key { get; }

        public Type Type { get; }

        public string Description { get; }

        public Func<object, object> Get { get; }

        public Action<object, object> Set { get; }
    }

    #endregion
}
