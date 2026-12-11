using System.IO;
using System.Runtime.InteropServices;
using MelonLoader;
using MelonLoader.Utils;

namespace PVZFusionModMenu;

public class Plugin : MelonMod
{
	public override void OnInitializeMelon()
	{
		string text = Path.Combine(MelonEnvironment.UserLibsDirectory, "cimgui.dll");
		if (File.Exists(text))
		{
			System.Runtime.InteropServices.NativeLibrary.Load(text);
		}
		ModState.LoadConfig();
		GameCheats.InitEnums();
		GameCheats.ApplyHarmonyPatches(((MelonBase)this).HarmonyInstance);
		D3D11ImGuiOverlay.Install();
		((MelonBase)this).LoggerInstance.Msg("PVZ Fusion Ultimate Mod Menu initialized! Press INSERT or F1 to toggle.");
	}

	public override void OnUpdate()
	{
		GameCheats.OnUnityUpdate();
	}

	/// <summary>
	/// CRASH FIX: the sprite cache stores raw ID3D11 native texture pointers taken from
	/// Unity sprites, and the overlay keeps a ShaderResourceView per pointer. Both become
	/// dangling as soon as the engine tears down the previous scene's assets (i.e. when you
	/// enter a level or the Parallel Universe board). Drawing with a freed texture is a
	/// use-after-free on the GPU and takes the whole process down.
	/// Drop both caches on every scene transition so nothing is ever drawn from freed memory.
	/// </summary>
	public override void OnSceneWasLoaded(int buildIndex, string sceneName)
	{
		D3D11ImGuiOverlay.RequestClearTextureCache();
		SpriteCache.ForceRefresh();
	}

	public override void OnDeinitializeMelon()
	{
		D3D11ImGuiOverlay.Uninstall();
	}
}
