using UnityEngine;

namespace YeepsMenu
{
    // Uses Unity IMGUI so the mod can compile without a separate uGUI/EventSystems assembly.
    internal static class Menu
    {
        static bool _open;
        static Rect _window = new Rect(24f, 24f, 360f, 620f);
        static Vector2 _scroll;

        public static bool IsOpen => _open;

        public static void Toggle() => _open = !_open;

        public static void Tick() { }

        public static void Draw()
        {
            if (_open)
                _window = GUI.Window(8734, _window, DrawWindow, "YEEPS WIRELESS DEBUG");
        }

        static void DrawWindow(int id)
        {
            _scroll = GUILayout.BeginScrollView(_scroll);

            GUILayout.Label("MOVEMENT");
            if (GUILayout.Button("Fly: " + (Features.Fly ? "ON" : "OFF")))
                Features.SetFly(!Features.Fly);
            if (GUILayout.Button("Noclip: " + (Features.Noclip ? "ON" : "OFF")))
                Features.SetNoclip(!Features.Noclip);
            if (GUILayout.Button("Fly speed: " + Features.FlySpeed.ToString("0") + "  (+5)"))
                Features.FlySpeed = Features.FlySpeed >= 30f ? 5f : Features.FlySpeed + 5f;
            if (GUILayout.Button("Speed multiplier: " + Features.SpeedMult.ToString("0") + "  (+1)"))
                Features.SpeedMult = Features.SpeedMult >= 3f ? 1f : Features.SpeedMult + 1f;
            if (GUILayout.Button("Jump multiplier: " + Features.JumpMult.ToString("0.0") + "  (+0.5)"))
                Features.JumpMult = Features.JumpMult >= 4f ? 1f : Features.JumpMult + 0.5f;

            GUILayout.Space(8f);
            GUILayout.Label("PLAYER");
            if (GUILayout.Button("ESP: " + (Features.Esp ? "ON" : "OFF")))
                Features.Esp = !Features.Esp;
            if (GUILayout.Button("Invisible: " + (Features.Invisible ? "ON" : "OFF")))
                Features.SetInvisible(!Features.Invisible);
            if (GUILayout.Button("Long arms: " + (Features.LongArms ? "ON" : "OFF")))
                Features.ToggleLongArms();

            GUILayout.Space(8f);
            GUILayout.Label("POSITION");
            if (GUILayout.Button("Save position")) Features.SavePos();
            if (GUILayout.Button("Load position")) Features.LoadPos();

            GUILayout.Space(8f);
            GUILayout.Label("DEBUG / GAME DATA");
            if (GUILayout.Button("Collect gameplay dump")) Dump.Run();
            if (GUILayout.Button("Spawn previous page")) ItemSpawner.Prev();
            if (GUILayout.Button("Spawn next page")) ItemSpawner.Next();
            for (int i = 0; i < 8; i++)
            {
                string key = ItemSpawner.KeyAt(i);
                if (GUILayout.Button("Spawn " + (key ?? ("slot " + i))))
                    ItemSpawner.SpawnAt(i);
            }

            GUILayout.Space(8f);
            GUILayout.Label("ACCOUNT / TEST CONTROLS");
            if (GUILayout.Button("Coins +500")) Features.GiveCoins(500);
            if (GUILayout.Button("Coins +5000")) Features.GiveCoins(5000);
            if (GUILayout.Button("Reset coins")) Features.ResetCoins();
            if (GUILayout.Button("Force auth")) Features.ForceAuth();
            if (GUILayout.Button("Anti-cheat test toggle")) Features.BypassAntiCheat();
            if (GUILayout.Button("Unlock all")) Features.UnlockAll();

            GUILayout.EndScrollView();
            GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
        }
    }
}
