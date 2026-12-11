using System;
using HarmonyLib;
using RebirthClient.Common.Input.Actions;
using RebirthClient.Menu.Bindings;
using UnityEngine.InputSystem;
using InputManager = RebirthClient.Common.Input.InputManager;

namespace STRemapEnableMod;

/// <summary>Loads, saves and deletes custom control schemes.</summary>
[HarmonyPatch]
internal static class SchemePatches
{
    static BindingsPage _lastPage;

    // ---- Load: every PlayerActions (players and menu) gets the saved schemes ----

    // PlayerActions' constructor calls PopulateActions: inject before the game reads the maps.
    [HarmonyPatch(typeof(PlayerActions), "PopulateActions")]
    [HarmonyPrefix]
    static void PopulateActionsPrefix(PlayerActions __instance, InputActionAsset asset)
    {
        try
        {
            SchemeStore.InitBuiltin(asset);
            SchemeStore.InjectInto(asset);
            SchemeStore.Track(__instance);
        }
        catch (Exception e) { Plugin.L.LogError(e); }
    }

    // Fallback in case PopulateActions is inlined.
    [HarmonyPatch(typeof(InputManager), nameof(InputManager.CreatePlayerActions))]
    [HarmonyPostfix]
    static void CreatePlayerActionsPostfix(PlayerActions __result)
    {
        try
        {
            SchemeStore.InitBuiltin(__result.Asset);
            SchemeStore.InjectInto(__result.Asset);
            SchemeStore.Track(__result);
        }
        catch (Exception e) { Plugin.L.LogError(e); }
    }

    // ---- Save: after every change in the bindings menu and when leaving it ----

    static void SaveFromPage(BindingsPage page)
    {
        try
        {
            _lastPage = page;
            var asset = page.SelectedActionMap?.asset;
            if (asset == null || !SchemeStore.SaveFrom(asset)) return;
            // Bring new schemes to every player's actions and refresh their lists.
            foreach (var a in SchemeStore.LiveActions())
            {
                if (a.Asset.Pointer != asset.Pointer) SchemeStore.InjectInto(a.Asset);
                if (a.CurrentDevice != null) a.SetDevice(a.CurrentDevice);
            }
        }
        catch (Exception e) { Plugin.L.LogError(e); }
    }

    [HarmonyPatch(typeof(BindingsPage), "OnBindingOperationFinished")]
    [HarmonyPostfix]
    static void AfterRebind(BindingsPage __instance) => SaveFromPage(__instance);

    [HarmonyPatch(typeof(BindingsPage), nameof(BindingsPage.Refresh))]
    [HarmonyPostfix]
    static void AfterRefresh(BindingsPage __instance) => SaveFromPage(__instance);

    [HarmonyPatch(typeof(BindingsPage), "OnDisable")]
    [HarmonyPrefix]
    static void BeforeDisable(BindingsPage __instance) => SaveFromPage(__instance);

    // ---- Create / rename / delete, as called by the bindings menu ----

    [HarmonyPatch(typeof(PlayerActions), nameof(PlayerActions.AddControlScheme))]
    [HarmonyPrefix]
    static void AddPrefix(string schemeName) => SchemeStore.MarkCreated(schemeName);

    [HarmonyPatch(typeof(PlayerActions), nameof(PlayerActions.CopyControlScheme))]
    [HarmonyPrefix]
    static void CopyPrefix(string schemeName) => SchemeStore.MarkCreated(schemeName);

    [HarmonyPatch(typeof(PlayerActions), nameof(PlayerActions.RenameControlScheme))]
    [HarmonyPrefix]
    static void RenamePrefix(InputControlScheme targetScheme, string newName, out string __state)
    {
        __state = null;
        try { __state = targetScheme.name; SchemeStore.MarkCreated(newName); }
        catch (Exception e) { Plugin.L.LogError(e); }
    }

    [HarmonyPatch(typeof(PlayerActions), nameof(PlayerActions.RenameControlScheme))]
    [HarmonyPostfix]
    static void RenamePostfix(PlayerActions __instance, string newName, string __state)
    {
        try
        {
            if (__state == null || __state == newName) return;
            SchemeStore.Delete(__state, null);
            SchemeStore.SaveFrom(__instance.Asset);
        }
        catch (Exception e) { Plugin.L.LogError(e); }
    }

    [HarmonyPatch(typeof(PlayerActions), nameof(PlayerActions.DeleteControlScheme))]
    [HarmonyPrefix]
    static void DeletePrefix(InputControlScheme targetScheme, out (string name, string group) __state)
    {
        __state = (null, null);
        try { __state = (targetScheme.name, targetScheme.bindingGroup); }
        catch (Exception e) { Plugin.L.LogError(e); }
    }

    [HarmonyPatch(typeof(PlayerActions), nameof(PlayerActions.DeleteControlScheme))]
    [HarmonyPostfix]
    static void DeletePostfix((string name, string group) __state)
    {
        try
        {
            if (__state.name == null) return;
            SchemeStore.Delete(__state.name, __state.group);
            // The game leaves the scheme in lists already built: remove it from every asset.
            foreach (var a in SchemeStore.LiveActions())
            {
                try
                {
                    if (a.Asset.FindControlScheme(__state.name).HasValue)
                        a.Asset.RemoveControlScheme(__state.name);
                    if (a.CurrentDevice != null) a.SetDevice(a.CurrentDevice);
                }
                catch (Exception e) { Plugin.L.LogWarning($"Could not remove scheme from an asset: {e.Message}"); }
            }
            // Rebuild the bindings page's scheme list.
            var page = _lastPage;
            if (page != null && !page.WasCollected && page.SelectedDevice != null)
                page.SetInputDevice(page.SelectedDevice);
        }
        catch (Exception e) { Plugin.L.LogError(e); }
    }
}
