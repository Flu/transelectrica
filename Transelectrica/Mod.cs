using Brutal.ImGuiApi;
using HarmonyLib;
using StarMap.API;

namespace Transelectrica;

[StarMapMod]
public class Transelectrica
{
	private static readonly String _harmonyId = "orangeflu.transelectrica";
	private readonly Harmony _harmony = new(_harmonyId);

	[StarMapBeforeMain]
    public void BeforeMain()
    {
        try { Hooks.Apply(_harmony); }
        catch (Exception ex)
        {
            Console.WriteLine($"[Transelectrica] patching failed: {ex}");
            _harmony.UnpatchAll(_harmonyId);
        }
    }

	[StarMapUnload]
    public void Unload() => _harmony.UnpatchAll(_harmonyId);
}
