using System;
using UnityEngine;

namespace YeepsMenu
{
    internal static class OVR
    {
        static Type _input;
        static bool _looked;

        static Type Input
        {
            get
            {
                if (!_looked) { _input = Refl.Find("GlobalNamespace.OVRInput"); _looked = true; }
                return _input;
            }
        }

        public static bool Get(string button)
        {
            var t = Input;
            if (t == null) return false;
            try
            {
                var bt = Refl.Find("GlobalNamespace.OVRInput.Button");
                if (bt == null) return false;
                var m = t.GetMethod("Get", new[] { bt });
                if (m == null) return false;
                return m.Invoke(null, new object[] { Enum.Parse(bt, button, true) }) is bool b && b;
            }
            catch { return false; }
        }

        public static bool GetDown(string button)
        {
            var t = Input;
            if (t == null) return false;
            try
            {
                var bt = Refl.Find("GlobalNamespace.OVRInput.Button");
                if (bt == null) return false;
                var m = t.GetMethod("GetDown", new[] { bt });
                if (m == null) return false;
                return m.Invoke(null, new object[] { Enum.Parse(bt, button, true) }) is bool b && b;
            }
            catch { return false; }
        }

        public static Vector2 Stick(string axis)
        {
            var t = Input;
            if (t == null) return Vector2.zero;
            try
            {
                var at = Refl.Find("GlobalNamespace.OVRInput.Axis2D");
                if (at == null) return Vector2.zero;
                var m = t.GetMethod("Get", new[] { at });
                if (m == null) return Vector2.zero;
                return m.Invoke(null, new object[] { Enum.Parse(at, axis, true) }) is Vector2 v ? v : Vector2.zero;
            }
            catch { return Vector2.zero; }
        }
    }
}
