using System;
using MelonLoader;
using UnityEngine;

namespace YeepsMenu
{
    internal static class Features
    {
        public static bool Fly, Noclip, Esp, Invisible, LongArms;
        public static float FlySpeed = 12f, SpeedMult = 1f, JumpMult = 1f;

        static object _mp;
        static float _mpTtl, _invNext;
        static float _armLen = -1f, _unstick = -1f;
        static Vector3? _saved;

        public static object GetMaster()
        {
            if (_mp != null && Time.time < _mpTtl) return _mp;
            var t = Refl.Find("GlobalNamespace.PlayerManager");
            var pm = t == null ? null : UnityEngine.Object.FindObjectOfType(t);
            _mp = pm == null ? null : Refl.Get(pm, "masterPlayer");
            _mpTtl = Time.time + 1f;
            return _mp;
        }

        public static void Update()
        {
            if (Invisible && Time.time > _invNext)
            {
                _invNext = Time.time + 0.25f;
                ApplyInvisible(true);
            }
        }

        public static void FixedTick()
        {
            var mp = GetMaster();
            if (mp == null) return;

            if (JumpMult != 1f) Refl.Set(mp, "jumpMultiplier", JumpMult);

            if (!Fly) return;

            var head = Head(mp);
            if (head == null) return;

            var s = OVR.Stick("PrimaryThumbstick");
            var dir = head.forward * s.y + head.right * s.x;
            if (OVR.Get("One")) dir += Vector3.up;
            if (OVR.Get("Three")) dir -= Vector3.up;

            dir = Vector3.ClampMagnitude(dir, 1f) * FlySpeed * SpeedMult;

            if (Refl.Get(mp, "rb") is Rigidbody rb)
            {
                rb.useGravity = false;
                rb.velocity = Vector3.Lerp(rb.velocity, dir, 0.25f);
            }
            else if (mp is Component c)
            {
                c.transform.position += dir * Time.fixedDeltaTime;
            }
        }

        static Transform Head(object mp)
        {
            if (Refl.Get(mp, "head") is Transform t) return t;
            var cam = Camera.main;
            return cam == null ? null : cam.transform;
        }

        public static void SetFly(bool on)
        {
            Fly = on;
            if (on) return;
            var mp = GetMaster();
            if (mp != null && Refl.Get(mp, "rb") is Rigidbody rb) rb.useGravity = true;
        }

        public static void SetNoclip(bool on)
        {
            Noclip = on;
            var mp = GetMaster();
            if (mp == null) return;
            if (Refl.Get(mp, "rb") is Rigidbody rb) rb.detectCollisions = !on;
        }

        public static void DrawEsp()
        {
            if (!Esp) return;
            var cam = Camera.main;
            if (cam == null) return;
            var pt = Refl.Find("GlobalNamespace.Player");
            if (pt == null) return;

            foreach (var o in UnityEngine.Object.FindObjectsOfType(pt))
            {
                if (!(o is Component c)) continue;
                var sp = cam.WorldToScreenPoint(c.transform.position + Vector3.up * 1.6f);
                if (sp.z <= 0f) continue;
                var nm = Convert.ToString(Refl.Get(o, "playerName")) ?? "player";
                var d = Vector3.Distance(cam.transform.position, c.transform.position);
                GUI.Label(new Rect(sp.x - 70f, Screen.height - sp.y - 14f, 150f, 20f), nm + " " + d.ToString("0") + "m");
            }
        }

        public static void SavePos()
        {
            var mp = GetMaster();
            if (mp is Component c) _saved = c.transform.position;
        }

        public static void LoadPos()
        {
            if (_saved == null) return;
            var mp = GetMaster();
            if (mp is Component c) c.transform.position = _saved.Value;
        }

        public static void SetInvisible(bool on)
        {
            Invisible = on;
            _invNext = 0f;
            ApplyInvisible(on);
        }

        static void ApplyInvisible(bool on)
        {
            var mp = GetMaster();
            if (mp == null) return;

            Refl.Call(mp, "SetIsHidden", on);

            var ac = Refl.Get(mp, "avatarController");
            var avatar = ac == null ? null : Refl.Get(ac, "avatar");
            if (avatar == null) return;

            if (Refl.Get(avatar, "mainRenderer") is Renderer main) main.enabled = !on;
            if (Refl.Get(avatar, "handRenderers") is System.Array hands) foreach (var h in hands) if (h is Renderer r) r.enabled = !on;
            if (Refl.Get(avatar, "eyeRenderers") is System.Array eyes) foreach (var e in eyes) if (e is Renderer r) r.enabled = !on;
            if (Refl.Get(avatar, "cosmeticsDisplay") is Component cd) cd.gameObject.SetActive(!on);
        }

        static object AccountData() => Refl.GetStatic("GlobalNamespace.AccountManager", "accountData");

        public static void GiveCoins(int n)
        {
            var d = AccountData();
            if (d == null) return;
            Refl.Call(d, "AddCurrencyLocally", n);
            Refl.Call(d, "FocusCurrency");
        }

        public static void ResetCoins()
        {
            var d = AccountData();
            if (d != null) Refl.Call(d, "SetCurrencyLocally", 0);
        }

        public static int CoinBalance()
        {
            var d = AccountData();
            return d != null && Refl.Get(d, "currency") is int c ? c : -1;
        }

        public static void GiveBeans(int n)
        {
            var d = AccountData();
            if (d == null) return;
            foreach (var f in new[] { "beans", "silverBeans", "currencySilverBean", "silverBeanCurrency" })
                if (Refl.Get(d, f) is int b) { Refl.Set(d, f, b + n); MelonLogger.Msg("[beans] " + f + " -> " + (b + n)); return; }
            MelonLogger.Warning("[beans] no int field found");
        }

        public static void SpawnCoin() => ItemSpawner.Spawn("buttcoin");
        public static void SpawnGift() => ItemSpawner.Spawn("giftBox");

        static object Try(object o, params string[] names)
        {
            foreach (var n in names)
            {
                var v = Refl.Get(o, n);
                if (v != null) { MelonLogger.Msg("[probe] " + n + " -> " + v); return v; }
            }
            return null;
        }

        static bool TrySet(object o, object val, params string[] names)
        {
            foreach (var n in names)
                if (Refl.Set(o, n, val)) { MelonLogger.Msg("[probe] set " + n); return true; }
            return false;
        }

        public static void ForceAuth()
        {
            var am = Refl.GetStatic("GlobalNamespace.AccountManager", "Instance");
            var data = AccountData();
            MelonLogger.Msg("[auth] manager=" + (am != null) + " data=" + (data != null));

            if (data != null)
            {
                TrySet(data, false, "isBanned", "banned", "isSuspended", "suspended");
                TrySet(data, "", "banReason");
                TrySet(data, true, "isModerator", "moderator", "isAdmin", "isVerified", "isLoggedIn", "loggedIn");
            }

            if (am != null)
                foreach (var n in new[] { "RefreshAccount", "RefreshAccountData", "FetchAccount", "ForceRefresh", "Refresh", "Reauth" })
                    Refl.Call(am, n);
        }

        public static void BypassAntiCheat()
        {
            var names = new[]
            {
                "GlobalNamespace.AntiCheat", "GlobalNamespace.AntiCheatManager",
                "GlobalNamespace.CheatDetector", "GlobalNamespace.SanityChecker",
                "GlobalNamespace.PlayerValidator", "GlobalNamespace.MovementValidator"
            };

            int hits = 0;
            foreach (var n in names)
            {
                var t = Refl.Find(n);
                if (t == null) continue;

                var target = Refl.GetStatic(n, "Instance") ?? UnityEngine.Object.FindObjectOfType(t);
                if (target == null) { MelonLogger.Msg("[ac] " + n + " no instance"); continue; }

                if (TrySet(target, false, "enabled", "isEnabled", "active", "running")) hits++;
                foreach (var m in new[] { "Disable", "Stop", "Shutdown" }) Refl.Call(target, m);
            }
            MelonLogger.Msg("[ac] neutralised " + hits);
        }

        public static void ToggleLongArms()
        {
            var mp = GetMaster();
            if (mp == null) return;

            LongArms = !LongArms;

            if (LongArms)
            {
                _armLen = Refl.Get(mp, "maxArmLength") is float f ? f : -1f;
                _unstick = Refl.Get(mp, "unStickDistance") is float u ? u : -1f;
                Refl.Set(mp, "maxArmLength", 12f);
                Refl.Set(mp, "unStickDistance", 14f);
            }
            else
            {
                if (_armLen > 0f) Refl.Set(mp, "maxArmLength", _armLen);
                if (_unstick > 0f) Refl.Set(mp, "unStickDistance", _unstick);
            }
        }

        public static void UnlockAll()
        {
            var data = AccountData();
            if (data != null)
            {
                TrySet(data, true, "isModerator", "moderator", "isAdmin");
                TrySet(data, int.MaxValue, "level", "xp");
            }

            var imType = Refl.Find("GlobalNamespace.ItemManager");
            var im = imType == null ? null : UnityEngine.Object.FindObjectOfType(imType);
            if (im != null && Refl.Get(im, "itemDatas") is Array datas)
            {
                int n = 0;
                for (int i = 0; i < datas.Length; i++)
                {
                    var d = datas.GetValue(i);
                    bool hit = false;
                    foreach (var f in new[] { "unlocked", "owned", "isUnlocked", "purchased", "isOwned" })
                        if (Refl.Set(d, f, true)) { hit = true; break; }
                    if (!hit)
                        foreach (var f in new[] { "cost", "price" })
                            if (Refl.Set(d, f, 0)) { hit = true; break; }
                    if (hit) { datas.SetValue(d, i); n++; }
                }
                MelonLogger.Msg("[unlock] item entries " + n);
            }

            var cmType = Refl.Find("GlobalNamespace.CosmeticsManager") ?? Refl.Find("GlobalNamespace.CosmeticManager");
            var cm = cmType == null ? null : UnityEngine.Object.FindObjectOfType(cmType);
            if (cm != null)
            {
                var all = Try(cm, "allCosmetics", "cosmeticDatas", "cosmetics");
                var owned = data == null ? null : Try(data, "ownedCosmetics", "unlockedCosmetics", "ownedItems");
                MelonLogger.Msg("[unlock] registry=" + (all is Array) + " owned=" + (owned is Array));
            }
        }

        public static void SetName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();

            var data = AccountData();
            if (data != null) TrySet(data, name, "username", "userName", "displayName", "playerName", "name");

            var mp = GetMaster();
            if (mp != null) TrySet(mp, name, "playerName", "displayName", "username");

            var am = Refl.GetStatic("GlobalNamespace.AccountManager", "Instance");
            if (am != null) Refl.Call(am, "SetUsername", name);
        }
    }
}
