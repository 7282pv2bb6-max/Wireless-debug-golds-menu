using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace YeepsMenu
{
    internal static class Menu
    {
        const float Width = 420f;

        class Entry { public string Name; public Func<bool> Get; public Action<bool> Set; public Text Label; }

        static GameObject _root;
        static Canvas _canvas;
        static RectTransform _panel;
        static Image _cursor;
        static float _y;
        static bool _built, _down;
        static GameObject _hover;
        static readonly List<Entry> _rows = new List<Entry>();

        public static bool IsOpen => _root != null && _root.activeSelf;

        public static void Toggle()
        {
            if (!_built) Build();
            _root.SetActive(!_root.activeSelf);
        }

        static void Build()
        {
            _built = true;

            _root = new GameObject("YeepsMenuUI");
            UnityEngine.Object.DontDestroyOnLoad(_root);

            _canvas = _root.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.WorldSpace;
            _canvas.sortingOrder = 100;

            var scaler = _root.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 3f;
            _root.AddComponent<GraphicRaycaster>();
            _root.transform.localScale = Vector3.one * 0.001f;

            var panelGo = new GameObject("panel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(_root.transform, false);
            _panel = panelGo.GetComponent<RectTransform>();
            _panel.anchorMin = new Vector2(0.5f, 0.5f);
            _panel.anchorMax = new Vector2(0.5f, 0.5f);
            _panel.pivot = new Vector2(0.5f, 1f);
            _panel.sizeDelta = new Vector2(Width, 100f);
            _panel.anchoredPosition = Vector2.zero;
            panelGo.GetComponent<Image>().color = new Color(0.05f, 0.06f, 0.09f, 0.96f);

            var curGo = new GameObject("cursor", typeof(RectTransform), typeof(Image));
            curGo.transform.SetParent(_root.transform, false);
            _cursor = curGo.GetComponent<Image>();
            _cursor.color = Color.white;
            _cursor.raycastTarget = false;
            _cursor.rectTransform.sizeDelta = new Vector2(14f, 14f);

            _y = -14f;
            Caption(_panel, "YEEPS MENU", new Vector2(0f, _y), new Vector2(Width, 30f), 22);
            _y -= 40f;

            ToggleRow("Fly", () => Features.Fly, Features.SetFly);
            ToggleRow("Noclip", () => Features.Noclip, Features.SetNoclip);
            ToggleRow("ESP", () => Features.Esp, v => Features.Esp = v);
            ToggleRow("Invisible", () => Features.Invisible, Features.SetInvisible);
            ToggleRow("Long arms", () => Features.LongArms, _ => Features.ToggleLongArms());

            Row("Fly speed: " + Features.FlySpeed.ToString("0"), () =>
                Features.FlySpeed = Features.FlySpeed >= 30f ? 5f : Features.FlySpeed + 5f);
            Row("Speed mult: " + Features.SpeedMult.ToString("0"), () =>
                Features.SpeedMult = Features.SpeedMult >= 3f ? 1f : Features.SpeedMult + 1f);
            Row("Jump mult: " + Features.JumpMult.ToString("0.0"), () =>
                Features.JumpMult = Features.JumpMult >= 4f ? 1f : Features.JumpMult + 1f);

            Row("Save position", Features.SavePos);
            Row("Load position", Features.LoadPos);

            Row("Coins +500", () => Features.GiveCoins(500));
            Row("Coins +5000", () => Features.GiveCoins(5000));
            Row("Coins reset", Features.ResetCoins);

            Row("Force auth", Features.ForceAuth);
            Row("Bypass anti-cheat", Features.BypassAntiCheat);
            Row("Unlock all", Features.UnlockAll);
            Row("Dump types", Dump.Run);

            _panel.sizeDelta = new Vector2(Width, -_y + 16f);
        }

        static Text Caption(RectTransform parent, string text, Vector2 pos, Vector2 size, int fontSize)
        {
            var go = new GameObject("txt", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, size.y);
            rt.anchoredPosition = pos;

            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        static Button Row(string text, Action onClick)
        {
            var go = new GameObject("row", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(_panel, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(-16f, 44f);
            rt.anchoredPosition = new Vector2(0f, _y);
            _y -= 50f;

            var img = go.GetComponent<Image>();
            img.color = new Color(0.09f, 0.11f, 0.15f, 0.95f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            if (onClick != null) btn.onClick.AddListener(() => onClick());

            Caption(rt, text, Vector2.zero, new Vector2(Width, 44f), 19);
            return btn;
        }

        static void ToggleRow(string label, Func<bool> get, Action<bool> set)
        {
            var e = new Entry { Name = label, Get = get, Set = set };
            var btn = Row(label, () => set(!get()));
            e.Label = btn.GetComponentInChildren<Text>();
            _rows.Add(e);
        }

        public static void Tick()
        {
            if (!IsOpen) return;

            var cam = Camera.main;
            if (cam == null) return;

            var pos = cam.transform.position + cam.transform.forward * 0.65f - cam.transform.up * 0.04f;
            _root.transform.position = pos;
            _root.transform.rotation = cam.transform.rotation;
            _canvas.worldCamera = cam;

            foreach (var e in _rows)
            {
                if (e.Label == null) continue;
                bool on = e.Get();
                e.Label.text = e.Name + ": " + (on ? "ON" : "OFF");
                e.Label.color = on ? new Color(0.5f, 0.9f, 0.53f) : Color.white;
            }

            var ray = new Ray(cam.transform.position, cam.transform.forward);
            bool hitSomething = Physics.Raycast(ray, out var hit, 5f, ~0, QueryTriggerInteraction.Collide);

            _cursor.enabled = hitSomething;
            if (!hitSomething) { _hover = null; _down = false; return; }

            _cursor.rectTransform.position = hit.point + hit.normal * 0.002f;

            var sp = cam.WorldToScreenPoint(hit.point);
            var ped = new PointerEventData(EventSystem.current) { position = new Vector2(sp.x, sp.y) };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(ped, results);

            GameObject target = null;
            if (results.Count > 0)
                target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(results[0].gameObject);

            if (target != _hover)
            {
                if (_hover != null) ExecuteEvents.Execute(_hover, ped, ExecuteEvents.pointerExitHandler);
                if (target != null) ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerEnterHandler);
                _hover = target;
            }

            bool pressed = OVR.Get("PrimaryIndexTrigger");
            if (pressed && !_down && target != null)
            {
                ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerClickHandler);
                _down = true;
            }
            else if (!pressed) _down = false;
        }
    }
}
