using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace YeepsMenu
{
    internal static class ItemSpawner
    {
        const int PageSize = 8;

        static readonly List<string> Keys = new List<string>();
        static float _next;

        public static int Page;
        public static int PageCount => Mathf.Max(1, (Keys.Count + PageSize - 1) / PageSize);

        public static string KeyAt(int slot)
        {
            int i = Page * PageSize + slot;
            return i >= 0 && i < Keys.Count ? Keys[i] : null;
        }

        static int Score(string k)
        {
            if (string.IsNullOrEmpty(k)) return 9;
            var s = k.ToLowerInvariant();
            if (s.Contains("coin")) return 0;
            if (s.Contains("currency")) return 1;
            if (s.Contains("atm") || s.Contains("stash")) return 2;
            if (s.Contains("present") || s.Contains("gift")) return 3;
            return 4;
        }

        public static void Refresh()
        {
            if (Time.time < _next) return;
            _next = Time.time + 1f;
            Keys.Clear();

            var t = Refl.Find("GlobalNamespace.ItemManager");
            var im = t == null ? null : UnityEngine.Object.FindObjectOfType(t);
            if (im == null) return;
            if (!(Refl.Get(im, "itemDatas") is Array datas)) return;

            foreach (var d in datas)
            {
                var k = Convert.ToString(Refl.Get(d, "key"));
                if (!string.IsNullOrEmpty(k)) Keys.Add(k);
            }

            Keys.Sort((a, b) =>
            {
                int c = Score(a).CompareTo(Score(b));
                return c != 0 ? c : string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });

            Page = 0;
            MelonLogger.Msg("[items] " + Keys.Count + " keys");
        }

        public static void Prev() => Page = Mathf.Max(0, Page - 1);
        public static void Next() => Page = Mathf.Min(PageCount - 1, Page + 1);

        public static void SpawnAt(int slot)
        {
            var k = KeyAt(slot);
            if (k != null) Spawn(k);
        }

        public static void Spawn(string key)
        {
            var mp = Features.GetMaster();
            if (mp == null) { MelonLogger.Warning("[spawn] no master player"); return; }

            var pim = Refl.Get(mp, "masterPlayerItemManager") ?? Refl.Get(mp, "playerItemManager");
            if (pim == null) { MelonLogger.Warning("[spawn] no item manager"); return; }

            foreach (var m in new[] { "CreateItem", "SpawnItem", "RequestSpawnItem", "TrySpawnItem", "Spawn" })
                if (Refl.TryCall(pim, m, key)) { MelonLogger.Msg("[spawn] " + m + " " + key); return; }

            MelonLogger.Warning("[spawn] no spawn method matched");
        }
    }
}
