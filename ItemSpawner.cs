using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace YeepsMenu
{
    internal static class ItemSpawner
    {
        const int PageSize = 8;

        static readonly List<string> All = new List<string>();
        static readonly List<string> Keys = new List<string>();
        static float _next;
        static string _search = "";
        static int _cat;

        public static int Page;
        public static int PageCount => Mathf.Max(1, (Keys.Count + PageSize - 1) / PageSize);

        public static string KeyAt(int slot)
        {
            int i = Page * PageSize + slot;
            return i >= 0 && i < Keys.Count ? Keys[i] : null;
        }

        static readonly string[] Pinned =
        {
            "buttcoin", "silverBean", "giftBox", "coal",
            "worldTokenPickup", "decoration_present_stash"
        };

        static int Score(string k)
        {
            if (string.IsNullOrEmpty(k)) return 99;
            int p = Array.IndexOf(Pinned, k);
            if (p >= 0) return p;

            var s = k.ToLowerInvariant();
            if (s.Contains("coin")) return 10;
            if (s.Contains("currency")) return 11;
            if (s.Contains("present") || s.Contains("gift")) return 12;
            if (s.Contains("token")) return 13;
            return 20;
        }

        static bool InCategory(string k, int cat)
        {
            if (cat == 0) return true;
            var s = k.ToLowerInvariant();
            switch (cat)
            {
                case 1: return s.Contains("coin") || s.Contains("bean") || s.Contains("token") || s.Contains("gift");
                case 2: return s.Contains("bomb") || s.Contains("grenade") || s.Contains("missile") || s.Contains("bazooka");
                case 3: return s.Contains("grapple") || s.Contains("wing") || s.Contains("jetpack") || s.Contains("teleport") || s.Contains("cape");
                case 4: return s.StartsWith("pet_") || s.Contains("plush");
                case 5: return s.Contains("techweb") || s.Contains("stuffing") || s.Contains("atm") || s.Contains("stash");
            }
            return true;
        }

        static void Rebuild()
        {
            Keys.Clear();
            foreach (var k in All)
            {
                if (!InCategory(k, _cat)) continue;
                if (_search.Length > 0 && k.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                Keys.Add(k);
            }

            Keys.Sort((a, b) =>
            {
                int c = Score(a).CompareTo(Score(b));
                return c != 0 ? c : string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
            });

            Page = 0;
        }

        public static void SetSearch(string s)
        {
            _search = s ?? "";
            Rebuild();
        }

        public static void SetCategory(int c)
        {
            _cat = c;
            Rebuild();
        }

        public static void Refresh()
        {
            if (Time.time < _next) return;
            _next = Time.time + 1f;

            var t = Refl.Find("GlobalNamespace.ItemManager");
            var im = t == null ? null : UnityEngine.Object.FindObjectOfType(t);
            if (im == null) return;
            if (!(Refl.Get(im, "itemDatas") is Array datas)) return;

            All.Clear();
            foreach (var d in datas)
            {
                var k = Convert.ToString(Refl.Get(d, "key"));
                if (!string.IsNullOrEmpty(k)) All.Add(k);
            }

            var dict = Refl.GetStatic("GlobalNamespace.ItemManager", "itemDatasDictionary") as System.Collections.IDictionary;
            if (dict != null)
                foreach (var k in dict.Keys)
                {
                    var s = Convert.ToString(k);
                    if (!string.IsNullOrEmpty(s) && !All.Contains(s)) All.Add(s);
                }

            Rebuild();
            MelonLogger.Msg("[items] " + All.Count + " keys");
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
            if (string.IsNullOrEmpty(key)) return;

            var mp = Features.GetMaster();
            if (mp == null) { MelonLogger.Warning("[spawn] no master player"); return; }

            var pim = Refl.Get(mp, "masterPlayerItemManager") ?? Refl.Get(mp, "playerItemManager");
            if (pim == null) { MelonLogger.Warning("[spawn] no item manager"); return; }

            object data = null;
            var dict = Refl.GetStatic("GlobalNamespace.ItemManager", "itemDatasDictionary") as System.Collections.IDictionary;
            if (dict != null && dict.Contains(key)) data = dict[key];

            if (data != null)
                foreach (var m in new[] { "CreateItem", "SpawnItem", "RequestSpawnItem", "TrySpawnItem", "Spawn" })
                    if (Refl.TryCall(pim, m, data)) { MelonLogger.Msg("[spawn] " + m + " " + key); return; }

            foreach (var m in new[] { "CreateItem", "SpawnItem", "RequestSpawnItem", "TrySpawnItem", "Spawn" })
                if (Refl.TryCall(pim, m, key)) { MelonLogger.Msg("[spawn] " + m + " " + key); return; }

            MelonLogger.Warning("[spawn] no spawn method for " + key);
        }
    }
}
