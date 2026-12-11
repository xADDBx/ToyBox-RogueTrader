using System.Reflection;

namespace ToyBox.Infrastructure.Utilities;

public static class ToyBoxReflectionHelper {
    public static readonly HashSet<Type> PrimitiveTypes = [
        typeof(DBNull), typeof(bool), typeof(char),
        typeof(sbyte), typeof(byte),
        typeof(short), typeof(ushort),
        typeof(int), typeof(uint),
        typeof(long), typeof(ulong),
        typeof(float), typeof(double),
        typeof(decimal), typeof(string),
        typeof(IntPtr), typeof(UIntPtr)
        ];
    public static bool IsNullableT(Type typeToCheck, out Type? underlying) {
        var maybeUnderlying = Nullable.GetUnderlyingType(typeToCheck);
        if (maybeUnderlying == null && typeToCheck.IsGenericType && typeToCheck.GetGenericTypeDefinition() == typeof(Nullable<>)) {
            // Field type is generic type definition Nullable<T>
            // I don't know if this will work; I won't catch since if it fails it should fail loudly
            maybeUnderlying = typeToCheck.GetGenericArguments()[0];
        }
        underlying = maybeUnderlying;
        return underlying != null;
    }
    private static readonly Dictionary<Type, string> m_ResolvedNamesCache = [];
    public static string GetNameWithGenericsResolved(Type type) {
        if (!m_ResolvedNamesCache.TryGetValue(type, out var name)) {
            if (type.IsGenericType) {
                var baseName = type.Name;
                var backtick = baseName.IndexOf('`');
                if (backtick > 0) {
                    baseName = baseName.Substring(0, backtick);
                }
                var args = type.GetGenericArguments().Select(GetNameWithGenericsResolved);

                name = $"{baseName}<{string.Join(", ", args)}>";
            } else if (type.IsArray) {
                name = $"{GetNameWithGenericsResolved(type.GetElementType())}[]";
            } else {
                name = type.Name;
            }
            m_ResolvedNamesCache[type] = name;
        }
        return name;
    }
    private static readonly Dictionary<(Type, bool), FieldInfo[]> m_FieldsIncludingBaseCache = [];
    private static readonly Dictionary<(Type, bool), PropertyInfo[]> m_PropertiesIncludingBaseCache = [];
    public static FieldInfo[] GetFieldsIncludingBase(Type type, bool includeStatic) {
        if (!m_FieldsIncludingBaseCache.TryGetValue((type, includeStatic), out var fields)) {
            var flags = GetHierarchyFlags(includeStatic);
            List<FieldInfo> result = [];
            for (var t = type; t != null && t != typeof(object); t = t.BaseType) {
                result.AddRange(t.GetFields(flags));
            }
            fields = [.. result];
            m_FieldsIncludingBaseCache[(type, includeStatic)] = fields;
        }
        return fields;
    }
    public static PropertyInfo[] GetPropertiesIncludingBase(Type type, bool includeStatic) {
        if (!m_PropertiesIncludingBaseCache.TryGetValue((type, includeStatic), out var props)) {
            var flags = GetHierarchyFlags(includeStatic);
            HashSet<MethodInfo> seen = [];
            List<PropertyInfo> result = [];
            for (var t = type; t != null && t != typeof(object); t = t.BaseType) {
                foreach (var prop in t.GetProperties(flags)) {
                    var getter = prop.GetMethod;
                    if (getter == null || getter.GetParameters().Length > 0 || !seen.Add(getter.GetBaseDefinition())) {
                        continue;
                    }
                    result.Add(prop);
                }
            }
            props = [.. result];
            m_PropertiesIncludingBaseCache[(type, includeStatic)] = props;
        }
        return props;
    }
    private static BindingFlags GetHierarchyFlags(bool includeStatic) {
        var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        if (includeStatic) {
            flags |= BindingFlags.Static;
        }
        return flags;
    }
}
