using System;
using HarmonyLib;
using RebirthClient.Common.Input;
using RebirthClient.Common.Localization;
using UnityEngine.InputSystem;

namespace STRemapEnableMod;

/// <summary>
/// Scheme names are shown through the localization key "Input.ControlScheme.&lt;name&gt;".
/// Custom schemes have no translation, so show the name the player typed instead
/// of the raw key.
/// </summary>
[HarmonyPatch]
internal static class SchemeNamePatches
{
    const string KeyPrefix = "Input.ControlScheme.";

    static bool CustomNameFromKey(string key, out string name)
    {
        name = null;
        if (key == null || !key.StartsWith(KeyPrefix, StringComparison.Ordinal)) return false;
        name = key.Substring(KeyPrefix.Length);
        return SchemeStore.IsCustom(name);
    }

    [HarmonyPatch(typeof(Localize), nameof(Localize.Key), new[] { typeof(string) })]
    [HarmonyPostfix]
    static void LocalizeKey(string key, ref string __result)
    {
        if (__result == key && CustomNameFromKey(key, out var name)) __result = name;
    }

    [HarmonyPatch(typeof(LocalizationManager), "TryGetLocalizedKey")]
    [HarmonyPostfix]
    static void TryGetLocalizedKey(string key, ref string value, ref bool __result)
    {
        if (__result || !CustomNameFromKey(key, out var name)) return;
        value = name;
        __result = true;
    }

    [HarmonyPatch(typeof(LocalizationMap), nameof(LocalizationMap.TryGetLocalizedValue))]
    [HarmonyPostfix]
    static void TryGetLocalizedValue(string key, ref string value, ref bool __result)
    {
        if (__result || !CustomNameFromKey(key, out var name)) return;
        value = name;
        __result = true;
    }

    [HarmonyPatch(typeof(InputActionExtensions), nameof(InputActionExtensions.GetLocalizedName),
        new[] { typeof(InputControlScheme) })]
    [HarmonyPostfix]
    static void GetLocalizedName(InputControlScheme scheme, ref string __result)
    {
        try { if (SchemeStore.IsCustom(scheme.name)) __result = scheme.name; }
        catch (Exception e) { Plugin.L.LogError(e); }
    }
}
