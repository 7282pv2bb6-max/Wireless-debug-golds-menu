using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace YeepsMenu
{
    internal static class Dump
    {
        public static string Text = "";

        static readonly string[] Keywords =
        {
            "AccountData", "AccountManager", "Player", "Avatar", "ItemManager",
            "ItemData", "Cosmetic", "AntiCheat", "Cheat", "Sanit", "Validat",
            "Platform", "Moderat", "Ban", "Currency"
        };

        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic |
                                 BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== YEEPS DUMP " + DateTime.Now.ToString("u") + " ===");
            sb.AppendLine("scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

            var types = new List<Type>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] ts;
                try { ts = asm.GetTypes(); } catch { continue; }
                foreach (var t in ts)
                {
                    if (t == null || t.IsGenericTypeDefinition) continue;
                    if (t.Name.Contains("<")) continue;
                    if (Keywords.Any(k => t.Name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                        types.Add(t);
                }
            }

            sb.AppendLine("types matched: " + types.Count);

            foreach (var t in types.OrderBy(x => x.FullName).Take(60))
            {
                sb.AppendLine();
                sb.AppendLine("### " + t.FullName + (t.IsValueType ? " (struct)" : "") + (t.IsEnum ? " (enum)" : ""));

                foreach (var f in t.GetFields(All).OrderBy(x => x.Name).Take(200))
                    sb.AppendLine("  F " + (f.IsStatic ? "static " : "") + f.FieldType.Name + " " + f.Name);

                foreach (var p in t.GetProperties(All).OrderBy(x => x.Name).Take(200))
                    sb.AppendLine("  P " + p.PropertyType.Name + " " + p.Name);

                foreach (var m in t.GetMethods(All).Where(x => !x.IsSpecialName).OrderBy(x => x.Name).Take(120))
                    sb.AppendLine("  M " + m.ReturnType.Name + " " + m.Name + "(" +
                        string.Join(", ", m.GetParameters().Select(x => x.ParameterType.Name)) + ")");
            }

            Values(sb);
            Text = sb.ToString();

            var path = Path.Combine(Application.persistentDataPath, "dump.txt");
            try { File.WriteAllText(path, Text); } catch (Exception e) { MelonLoader.MelonLogger.Error("[dump] write " + e.Message); }
            MelonLoader.MelonLogger.Msg("[dump] " + types.Count + " types, " + Text.Length + " chars");
        }

        static void Values(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("=== LIVE VALUES ===");

            var data = Refl.GetStatic("GlobalNamespace.AccountManager", "accountData");
            if (data != null)
            {
                sb.AppendLine("-- AccountData --");
                foreach (var p in data.GetType().GetProperties(All))
                {
                    if (p.GetIndexParameters().Length > 0) continue;
                    string v;
                    try { v = Convert.ToString(p.GetValue(data)); } catch { continue; }
                    sb.AppendLine("  " + p.Name + " = " + v);
                }
            }
            else sb.AppendLine("accountData: null");

            var pmType = Refl.Find("GlobalNamespace.PlayerManager");
            var pm = pmType == null ? null : UnityEngine.Object.FindObjectOfType(pmType);
            var mp = pm == null ? null : Refl.Get(pm, "masterPlayer");
            sb.AppendLine("masterPlayer: " + (mp == null ? "null" : "ok"));

            if (mp != null)
                foreach (var n in new[] { "maxArmLength", "unStickDistance", "playerLayer", "playerName" })
                    sb.AppendLine("  " + n + " = " + Convert.ToString(Refl.Get(mp, n)));

            var imType = Refl.Find("GlobalNamespace.ItemManager");
            var im = imType == null ? null : UnityEngine.Object.FindObjectOfType(imType);
            var datas = im == null ? null : Refl.Get(im, "itemDatas") as Array;
            sb.AppendLine("itemDatas: " + (datas == null ? "null" : datas.Length + " entries"));

            if (datas != null)
            {
                sb.AppendLine("first keys: " + string.Join(", ",
                    datas.Cast<object>().Take(40).Select(x => Convert.ToString(Refl.Get(x, "key")))));
                sb.AppendLine("coinish: " + string.Join(", ",
                    datas.Cast<object>().Select(x => Convert.ToString(Refl.Get(x, "key")))
                         .Where(k => k != null && (k.Contains("coin") || k.Contains("platform") || k.Contains("present")))
                         .Take(40)));
            }
        }
    }
}
