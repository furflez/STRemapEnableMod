using System;
using HarmonyLib;
using RebirthClient.Common.Menu.Pages;

namespace STRemapEnableMod;

/// <summary>
/// The game ships a complete "Control Configuration" page, but the title screen
/// button that opens it is disabled in the scene. Turn it back on whenever the
/// title screen (SplashScreen page) is shown.
/// </summary>
[HarmonyPatch]
internal static class MenuButtonPatches
{
    const string SplashPage = "SplashScreen";
    const string ControlsButton = "Controls Button";

    [HarmonyPatch(typeof(Page), "OnEnable")]
    [HarmonyPostfix]
    static void PageOnEnable(Page __instance)
    {
        try
        {
            if (__instance.gameObject.name != SplashPage) return;
            var button = __instance.transform.Find(ControlsButton);
            if (button == null)
            {
                Plugin.L.LogWarning($"'{ControlsButton}' not found under {SplashPage}.");
                return;
            }
            if (!button.gameObject.activeSelf)
            {
                button.gameObject.SetActive(true);
                Plugin.L.LogInfo("Control Configuration button enabled on the title screen.");
            }
        }
        catch (Exception e) { Plugin.L.LogError(e); }
    }
}
