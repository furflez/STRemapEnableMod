using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace STRemapEnableMod;

[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "stremapenablemod";
    public const string Name = "ST Remap Enable Mod";
    public const string Version = "1.0.0";

    internal static ManualLogSource L;

    public override void Load()
    {
        L = Log;
        var harmony = new Harmony(Guid);
        harmony.PatchAll(typeof(MenuButtonPatches));
        harmony.PatchAll(typeof(SchemePatches));
        harmony.PatchAll(typeof(SchemeNamePatches));
        L.LogInfo($"{Name} {Version} loaded.");
    }
}
