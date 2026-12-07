using System.Runtime.InteropServices;
using MelonLoader;

[assembly: MelonInfo(typeof(PVZFusionModMenu.Plugin), "PVZ Fusion Ultimate Mod Menu", "2.0.0", "deepseek")]
[assembly: MelonGame("LanPiaoPiao", "PlantsVsZombiesRH")]

namespace PVZFusionModMenu;

public class Plugin : MelonMod
{
    public override void OnInitializeMelon()
    {
        // Ensure cimgui.dll is loaded from UserLibs before ImGui.NET invokes it
        var cimguiPath = Path.Combine(MelonLoader.Utils.MelonEnvironment.UserLibsDirectory, "cimgui.dll");
        if (File.Exists(cimguiPath))
        {
            System.Runtime.InteropServices.NativeLibrary.Load(cimguiPath);
        }

        ModState.LoadConfig();
        GameCheats.InitEnums();
        GameCheats.ApplyHarmonyPatches(HarmonyInstance);
        D3D11ImGuiOverlay.Install();

        LoggerInstance.Msg("PVZ Fusion Ultimate Mod Menu initialized! Press INSERT or F1 to toggle.");
    }

    public override void OnUpdate()
    {
        GameCheats.OnUnityUpdate();
    }

    public override void OnDeinitializeMelon()
    {
        D3D11ImGuiOverlay.Uninstall();
    }
}
