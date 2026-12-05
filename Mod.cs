using MelonLoader;

[assembly: MelonInfo(typeof(YeepsMenu.Mod), "YeepsMenu", "1.0.0", "venice")]
[assembly: MelonGame("Trass Games", "Yeeps")]

namespace YeepsMenu
{
    public class Mod : MelonMod
    {
        public override void OnInitializeMelon()
        {
            RemoteServer.Start();
            MelonLogger.Msg("YeepsMenu loaded");
        }

        public override void OnUpdate()
        {
            RemoteServer.Drain();
            if (OVR.GetDown("PrimaryThumbstick")) Menu.Toggle();
            Features.Update();
            Menu.Tick();
        }

        public override void OnFixedUpdate() => Features.FixedTick();

        public override void OnGUI()
        {
            Features.DrawEsp();
            Menu.Draw();
        }

        public override void OnApplicationQuit() => RemoteServer.Stop();
    }
}
