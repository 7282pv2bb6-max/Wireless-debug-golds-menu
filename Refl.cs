using System;
using System.Collections.Generic;
using System.Reflection;

namespace YeepsMenu
{
    internal static class Refl
    {
        const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                               | BindingFlags.Static | BindingFlags.IgnoreCase;

        static readonly Dictionary<string, Type> Cache = new Dictionary<string, Type>();

        public static Type Find(string fullName)
        {
            if (fullName == null) return null;
            if (Cache.TryGetValue(fullName, out var c)) return c;

            Type t = null;
            var asms = new[] { "Assembly-CSharp", "Assembly-CSharp-firstpass" };

            foreach (var a in asms)
            {
                t = Type.GetType(fullName + ", " + a);
                if (t != null) break;
            }

            if (t == null)
            {
                var parts = fullName.Split('.');
                for (int i = parts.Length - 1; i > 0 && t == null; i--)
                {
                    var nested = string.Join(".", parts, 0, i) + "+" +
                                 string.Join("+", parts, i, parts.Length - i);
                    foreach (var a in asms)
                    {
                        t = Type.GetType(nested + ", " + a);
                        if (t != null) break;
                    }
                }
            }

            Cache[fullName] = t;
            return t;
        }

        static MemberInfo Member(Type t, string name)
        {
            for (var cur = t; cur != null; cur = cur.BaseType)
            {
                foreach (var f in cur.GetFields(Any))
                    if (f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return f;
                foreach (var p in cur.GetProperties(Any))
                    if (p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return p;
            }
            return null;
        }

        public static object Get(object o, string name)
        {
            if (o == null) return null;
            try
            {
                var m = Member(o.GetType(), name);
                if (m is FieldInfo f) return f.GetValue(o);
                if (m is PropertyInfo p) return p.GetValue(o, null);
            }
            catch { }
            return null;
        }

        public static bool Set(object o, string name, object value)
        {
            if (o == null) return false;
            try
            {
                var m = Member(o.GetType(), name);
                if (m is FieldInfo f) { f.SetValue(o, value); return true; }
                if (m is PropertyInfo p && p.CanWrite) { p.SetValue(o, value); return true; }
            }
            catch { }
            return false;
        }

        public static object Call(object o, string name, params object[] args)
        {
            if (o == null) return null;
            try
            {
                for (var cur = o.GetType(); cur != null; cur = cur.BaseType)
                    foreach (var m in cur.GetMethods(Any))
                    {
                        if (!m.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                        if (m.GetParameters().Length != args.Length) continue;
                        try { return m.Invoke(o, args); } catch { }
                    }
            }
            catch { }
            return null;
        }

        public static bool TryCall(object o, string name, params object[] args)
        {
            if (o == null) return false;
            try
            {
                for (var cur = o.GetType(); cur != null; cur = cur.BaseType)
                    foreach (var m in cur.GetMethods(Any))
                    {
                        if (!m.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                        if (m.GetParameters().Length != args.Length) continue;
                        try { m.Invoke(o, args); return true; } catch { }
                    }
            }
            catch { }
            return false;
        }

        static MemberInfo StaticMember(Type t, string name)
        {
            for (var cur = t; cur != null; cur = cur.BaseType)
            {
                foreach (var f in cur.GetFields(Any))
                    if (f.IsStatic && f.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return f;
                foreach (var p in cur.GetProperties(Any))
                    if ((p.GetMethod ?? p.SetMethod) is MethodInfo mi && mi.IsStatic &&
                        p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) return p;
            }
            return null;
        }

        public static object GetStatic(string type, string name)
        {
            var t = Find(type);
            if (t == null) return null;
            try
            {
                var m = StaticMember(t, name);
                if (m is PropertyInfo p) return p.GetValue(null, null);
                if (m is FieldInfo f) return f.GetValue(null);
            }
            catch { }
            return null;
        }
    }
}
