using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

using ModularBuildingBlueprints.Core.Blueprints;
using ModularBuildingBlueprints.Core.Modules;

using UnityEngine;

namespace ModularBuildingBlueprints.Game.World;

/// <summary>Stores module layouts in blueprints, and applies them when the base was built.</summary>
internal static class BlueprintLayouts
{
    /// <summary>Part of the blueprints of the players: never change it.</summary>
    public const string Label = "modularbuildingblueprints.layout";

    private static readonly BlueprintEditor Editor = new(new GameCompression());
    private static readonly ModuleCatalog Catalog = new();

    /// <summary>Bases that were built in the current tick.</summary>
    private static readonly List<(ulong EntityId, ModuleLayout Layout)> Built = new();

    /// <summary>Bases whose start event was sent, but not processed yet.</summary>
    private static readonly HashSet<ulong> Starting = new();

    private static Dictionary<ulong, byte[]> s_copied = new();

    /// <summary>Remembers the layouts until the game has created the blueprint.</summary>
    public static void Collect(IEnumerable<ulong> selectedEntities)
    {
        s_copied = selectedEntities.Where(ModularBases.IsCopyable)
            .Select(entityId => (EntityId: entityId, Layout: ModularBases.ReadLayout(entityId)))
            .Where(copied => copied.Layout.HasModules)
            .ToDictionary(copied => copied.EntityId, copied => copied.Layout.ToBytes());
    }

    public static void Forget() => s_copied.Clear();

    /// <summary>Adds the remembered layouts to the new blueprint. If this fails, the blueprint only has the bases.</summary>
    public static unsafe void AddToCurrentBlueprint(ulong characterHash)
    {
        if (s_copied.Count == 0 || characterHash != GameRoot.getClientUsernameHash())
        {
            return;
        }

        Dictionary<ulong, byte[]> layouts = s_copied;
        s_copied = new();
        byte* serialized = BlueprintSystem.blueprintSystem_serializeCurrentBlueprint(characterHash, out uint size);
        if (serialized == null)
        {
            return;
        }

        byte[] blueprint = new byte[size];
        Marshal.Copy((System.IntPtr)serialized, blueprint, 0, blueprint.Length);
        byte[] edited = Editor.AddData(blueprint, BlueprintSystem.LabelId(Label).value, Label, layouts);
        if (BlueprintSystem.blueprintSystem_loadBlueprintFromBytes(characterHash, edited, (uint)edited.Length) == IOBool.iofalse)
        {
            Debug.LogWarning("[ModularBuildingBlueprints] The game did not accept the modules. Only the bases are copied.");
            return;
        }

        Debug.Log("[ModularBuildingBlueprints] Added the modules of " + layouts.Count + " buildings to the blueprint.");
    }

    /// <summary>Returns null if there is nothing to construct after the ghost is built.</summary>
    public static ModuleLayout Of(GhostBuildingInstanceBuildableEntity ghost)
    {
        BlueprintLabelId label = BlueprintSystem.LabelId(Label);
        ModuleLayout layout = ghost.customData.dataEntries?.Where(entry => entry.labelId == label)
            .Select(entry => ModuleLayout.FromBytes(entry.dataBuffer)).FirstOrDefault();

        // The game also reports success if the building was already there. Never change the modules of such a building.
        bool alreadyExists = layout != null && ModularBases.FindAt(ghost.position, ghost.buildableObjectTemplate.id) != 0;
        if (ghost.buildableObjectTemplate.isModularBuilding)
        {
            Debug.Log("[ModularBuildingBlueprints] Drone builds a base at " + ghost.position + ", modules: "
                + (layout == null ? "none stored" : layout.Modules.Count.ToString()) + (alreadyExists ? ", already exists" : ""));
        }

        return alreadyExists ? null : layout;
    }

    /// <summary>
    /// Only remembers the base. Drones build during a tick, and at the end of it the game clears all events that were
    /// added in the meantime. So <see cref="SendStarts"/> has to send the event after the tick.
    /// </summary>
    public static void ConstructAt(Vector3Int position, ulong baseType, ModuleLayout layout)
    {
        ulong entityId = ModularBases.FindAt(position, baseType);
        LayoutCheck check = layout.CheckFor(baseType, Catalog);
        if (entityId != 0 && check == LayoutCheck.Ok)
        {
            Built.Add((entityId, layout));
            return;
        }

        InfoMessageSystem.addSingleTextInfoMessage(check == LayoutCheck.NotUnlocked
            ? "Modules not started: some of them are not researched yet. Configure the building by hand."
            : "Modules not started: the copied configuration does not fit. Configure the building by hand.");
        Debug.LogWarning("[ModularBuildingBlueprints] Modules not started at " + position + ": " + check + ", entity " + entityId);
    }

    /// <summary>Call this after every tick.</summary>
    public static void SendStarts()
    {
        if (Built.Count == 0)
        {
            return;
        }

        (ulong EntityId, ModuleLayout Layout)[] bases = Built.ToArray();
        Built.Clear();
        foreach ((ulong entityId, ModuleLayout layout) in bases)
        {
            Starting.Add(entityId);
            ModularBases.Construct(entityId, layout);
            Debug.Log("[ModularBuildingBlueprints] Sent the start of the construction, entity " + entityId);
        }
    }

    /// <summary>Tells the player if the game refused to start the construction.</summary>
    public static void ReportStart(ulong entityId)
    {
        if (!Starting.Remove(entityId))
        {
            return;
        }

        string problem = ModularBases.WhyNotStarted(entityId);
        if (problem == null)
        {
            Debug.Log("[ModularBuildingBlueprints] Construction of the modules started, entity " + entityId);
            return;
        }

        InfoMessageSystem.addSingleTextInfoMessage("Modules not started: " + problem + ".");
        Debug.LogWarning("[ModularBuildingBlueprints] Modules not started, entity " + entityId + ": " + problem);
    }
}
