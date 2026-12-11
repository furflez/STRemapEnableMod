using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using RebirthClient.Common.Input.Actions;
using UnityEngine.InputSystem;

namespace STRemapEnableMod;

/// <summary>
/// Custom control schemes. The game can create and edit schemes in the bindings
/// menu, but never saves or loads them. They are stored here as fragments of the
/// Unity Input System's own asset JSON and injected back into every
/// InputActionAsset the game creates (one per player, plus the menu's own).
///
/// File: &lt;save folder&gt;/custom_control_schemes.json, next to profiles.json.
/// </summary>
internal static class SchemeStore
{
    const string FileName = "custom_control_schemes.json";

    static string _path;
    static HashSet<string> _builtin;   // schemes that ship with the game

    // Custom schemes each asset has seen. Only an asset that knew a scheme may drop
    // it from the file; an asset that never had it leaves it untouched.
    static readonly Dictionary<IntPtr, HashSet<string>> _known = new();

    // Schemes deleted or renamed this session: never brought back by another asset.
    static readonly HashSet<string> _deleted = new();

    internal static readonly List<PlayerActions> Actions = new();

    static string FilePath
    {
        get
        {
            if (_path != null) return _path;
            // Saves live in <persistentDataPath>/<environment>/save, next to profiles.json.
            var root = UnityEngine.Application.persistentDataPath;
            var profiles = Directory.Exists(root)
                ? Directory.GetFiles(root, "profiles.json", SearchOption.AllDirectories).FirstOrDefault()
                : null;
            var dir = profiles != null ? Path.GetDirectoryName(profiles) : Path.Combine(root, "release", "save");
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, FileName);
            Plugin.L.LogInfo($"Custom schemes file: {_path}");
            return _path;
        }
    }

    internal static void InitBuiltin(InputActionAsset firstAsset)
    {
        if (_builtin != null || firstAsset == null) return;
        _builtin = Names(firstAsset).ToHashSet();
        Plugin.L.LogInfo($"Built-in schemes: {string.Join(", ", _builtin)}");
    }

    internal static bool IsCustom(string schemeName) =>
        _builtin != null && schemeName != null && !_builtin.Contains(schemeName);

    internal static void Track(PlayerActions actions)
    {
        Actions.RemoveAll(a => a == null || a.WasCollected);
        if (!Actions.Any(a => a.Pointer == actions.Pointer)) Actions.Add(actions);
    }

    internal static IEnumerable<PlayerActions> LiveActions() =>
        Actions.Where(a => a != null && !a.WasCollected && a.Asset != null).ToList();

    internal static void MarkCreated(string name)
    {
        if (name != null) _deleted.Remove(name);
    }

    static List<string> Names(InputActionAsset asset)
    {
        var list = new List<string>();
        foreach (var s in asset.controlSchemes) list.Add(s.name);
        return list;
    }

    static JsonNode ReadFile()
    {
        if (!File.Exists(FilePath)) return null;
        try { return JsonNode.Parse(File.ReadAllText(FilePath)); }
        catch (Exception e) { Plugin.L.LogError($"{FilePath} is not valid JSON: {e.Message}"); return null; }
    }

    static void WriteFile(JsonObject data)
    {
        var text = data.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        var old = File.Exists(FilePath) ? File.ReadAllText(FilePath) : "";
        if (text == old) return;
        if (old.Length > 0) File.WriteAllText(FilePath + ".bak", old);
        File.WriteAllText(FilePath, text);
    }

    static string S(JsonNode n, string key) => n?[key] is JsonValue v && v.TryGetValue(out string s) ? s : null;
    static bool B(JsonNode n, string key) => n?[key] is JsonValue v && v.TryGetValue(out bool b) && b;
    static JsonArray A(JsonNode n, string key) => n?[key] as JsonArray ?? new JsonArray();
    static string[] Groups(JsonNode binding) => (S(binding, "groups") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries);

    static JsonObject Document(JsonArray schemes, JsonArray bindings) =>
        new() { ["version"] = 1, ["schemes"] = schemes, ["bindings"] = bindings };

    /// <summary>Adds the saved schemes the asset does not have yet.</summary>
    internal static void InjectInto(InputActionAsset asset)
    {
        if (asset == null || _builtin == null) return;
        var data = ReadFile();
        var existing = Names(asset).ToHashSet();
        var newGroups = new HashSet<string>();

        foreach (var s in A(data, "schemes"))
        {
            var name = S(s, "name");
            if (name == null || existing.Contains(name) || !IsCustom(name) || _deleted.Contains(name)) continue;
            var group = S(s, "bindingGroup") ?? name;
            var syntax = asset.AddControlScheme(name).WithBindingGroup(group);
            foreach (var d in A(s, "devices"))
            {
                var path = S(d, "devicePath");
                if (path == null) continue;
                syntax = B(d, "isOptional") ? syntax.WithOptionalDevice(path) : syntax.WithRequiredDevice(path);
            }
            syntax.Done();
            newGroups.Add(group);
        }

        if (newGroups.Count > 0)
        {
            int added = 0;
            foreach (var e in A(data, "bindings"))
            {
                var b = e["binding"];
                var isComposite = B(b, "isComposite");
                // Composite heads carry no group: they go along with the parts right after them.
                if (!isComposite && !Groups(b).Any(newGroups.Contains)) continue;
                var map = asset.FindActionMap(S(e, "map"));
                if (map == null) continue;
                map.AddBinding(new InputBinding(S(b, "path"), S(b, "action"), S(b, "groups") ?? "",
                    S(b, "processors"), S(b, "interactions"), S(b, "name"))
                {
                    isComposite = isComposite,
                    isPartOfComposite = B(b, "isPartOfComposite"),
                });
                added++;
            }
            Plugin.L.LogInfo($"Injected {newGroups.Count} custom scheme(s), {added} binding(s).");
        }
        _known[asset.Pointer] = Names(asset).Where(IsCustom).ToHashSet();
    }

    /// <summary>
    /// Saves the asset's custom schemes, merged with the file: schemes this asset
    /// never had are kept as they are.
    /// </summary>
    internal static bool SaveFrom(InputActionAsset asset)
    {
        if (asset == null || _builtin == null) return false;
        var json = JsonNode.Parse(asset.ToJson());
        var fileData = ReadFile();
        var known = _known.TryGetValue(asset.Pointer, out var k) ? k : new HashSet<string>();

        var assetSchemes = A(json, "controlSchemes")
            .Where(s => IsCustom(S(s, "name")) && !_deleted.Contains(S(s, "name"))).ToList();
        var assetNames = assetSchemes.Select(s => S(s, "name")).ToHashSet();

        var outSchemes = new JsonArray();
        var outBindings = new JsonArray();

        // 1) Schemes in the file that this asset does not have and never had.
        var keptGroups = new HashSet<string>();
        foreach (var s in A(fileData, "schemes"))
        {
            var name = S(s, "name");
            if (name == null || assetNames.Contains(name) || known.Contains(name) || _deleted.Contains(name)) continue;
            outSchemes.Add(s.Clone());
            keptGroups.Add(S(s, "bindingGroup") ?? name);
        }
        JsonNode pendingHead = null;
        foreach (var e in A(fileData, "bindings"))
        {
            var b = e["binding"];
            if (B(b, "isComposite")) { pendingHead = e; continue; }
            // Only the kept groups: the asset's own groups are written in step 2.
            var kept = Groups(b).Where(keptGroups.Contains).ToArray();
            if (kept.Length == 0) continue;
            if (B(b, "isPartOfComposite") && pendingHead != null) { outBindings.Add(pendingHead.Clone()); pendingHead = null; }
            var copy = e.Clone();
            copy["binding"]["groups"] = string.Join(";", kept);
            outBindings.Add(copy);
        }

        // 2) Custom schemes present in the asset (new or edited).
        var groups = new HashSet<string>();
        foreach (var s in assetSchemes)
        {
            outSchemes.Add(s.Clone());
            groups.Add(S(s, "bindingGroup") ?? S(s, "name"));
        }
        foreach (var map in A(json, "maps"))
        {
            JsonNode lastComposite = null;
            bool compositeWritten = false;
            foreach (var b in A(map, "bindings"))
            {
                if (B(b, "isComposite")) { lastComposite = b; compositeWritten = false; continue; }
                var mine = Groups(b).Where(groups.Contains).ToArray();
                if (mine.Length == 0) continue;
                if (B(b, "isPartOfComposite") && lastComposite != null && !compositeWritten)
                {
                    var head = lastComposite.Clone();
                    head["groups"] = "";
                    outBindings.Add(new JsonObject { ["map"] = S(map, "name"), ["binding"] = head });
                    compositeWritten = true;
                }
                var copy = b.Clone();
                copy["groups"] = string.Join(";", mine); // custom groups only: built-ins are never duplicated
                outBindings.Add(new JsonObject { ["map"] = S(map, "name"), ["binding"] = copy });
            }
        }
        _known[asset.Pointer] = assetNames;

        var doc = Document(outSchemes, outBindings);
        var text = doc.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        var old = File.Exists(FilePath) ? File.ReadAllText(FilePath) : "";
        if (text == old || (outSchemes.Count == 0 && old.Length == 0)) return false;
        WriteFile(doc);
        Plugin.L.LogInfo($"Saved {outSchemes.Count} custom scheme(s): " +
                         string.Join(", ", outSchemes.Select(s => S(s, "name"))));
        return true;
    }

    /// <summary>Removes a custom scheme from the file (deletion, or the old name of a rename).</summary>
    internal static void Delete(string name, string group)
    {
        if (!IsCustom(name)) return;
        _deleted.Add(name);
        foreach (var set in _known.Values) set.Remove(name);
        var data = ReadFile();
        if (data == null) return;
        group ??= A(data, "schemes").Where(s => S(s, "name") == name)
            .Select(s => S(s, "bindingGroup")).FirstOrDefault() ?? name;

        var schemes = new JsonArray();
        foreach (var s in A(data, "schemes"))
            if (S(s, "name") != name) schemes.Add(s.Clone());

        // A copied scheme shares bindings with its source ("groupA;groupB"):
        // drop only this scheme's group and keep the binding for the others.
        var bindings = new JsonArray();
        JsonNode pendingHead = null;
        foreach (var e in A(data, "bindings"))
        {
            var b = e["binding"];
            if (B(b, "isComposite")) { pendingHead = e; continue; }
            var rest = Groups(b).Where(g => g != group).ToArray();
            if (rest.Length == 0) continue;
            if (B(b, "isPartOfComposite") && pendingHead != null) { bindings.Add(pendingHead.Clone()); pendingHead = null; }
            var copy = e.Clone();
            copy["binding"]["groups"] = string.Join(";", rest);
            bindings.Add(copy);
        }
        WriteFile(Document(schemes, bindings));
        Plugin.L.LogInfo($"Deleted custom scheme: {name}");
    }
}

internal static class JsonExtensions
{
    // .NET 6 has no JsonNode.DeepClone.
    internal static JsonNode Clone(this JsonNode node) => node == null ? null : JsonNode.Parse(node.ToJsonString());
}
