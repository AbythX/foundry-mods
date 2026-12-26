using System;

using C3;

using TrackBorer.Core.Dialogs;
using TrackBorer.Game.Ui;

using UnityEngine;

using Object = UnityEngine.Object;

namespace TrackBorer.Game.World;

/// <summary>Adds the engine with the drill to the game: the vehicle, its item and its recipe. All are copies of the train engine.</summary>
internal static class BorerEngine
{
    /// <summary>Of the vehicle, item, recipe and research. Stored in savegames: never change it after the release.</summary>
    public const string Identifier = "abythx_track_borer";

    public const string OriginalVehicle = "_engine01";
    public const string OriginalItem = "_train_engine_01";
    public const string OriginalRecipe = "_base_train_engine_01";
    public const string DrillShip = "_base_drill_bot";
    public const string SteelBeams = "_base_xf_steel_beams";
    public const string Components = "_base_mic_ii";

    /// <summary>The same as the drill ship. The normal engine uses 300.</summary>
    private const string PowerInKilowatts = "2500";

    private const int SecondsToCraft = 30;

    /// <summary>The ring of the drill gets as wide as the tunnel, which is 4 m, and its center as high as that of the engine.</summary>
    private const float DrillScale = 0.75f;
    private const float DrillHeight = 2.05f;

    /// <summary>The engine looks along its negative z axis. The drill starts right in front of the cabin.</summary>
    private const float DrillFront = -6.9f;

    /// <summary>Center of the ring in the model of the drill ship.</summary>
    private const float RingHeight = 2.5f;
    private const float RingDepth = 0.47f;

    private static readonly Color Paint = new(0.95f, 0.55f, 0.12f);

    /// <summary>The top drill and the one at the bottom of the drill ship would stick out of the engine.</summary>
    private static readonly string[] UnusedDrills = ["Drill_top", "Drill_bottom"];

    public static bool IsBorer(TrainVehicleTemplate template) => template != null && template.identifier == Identifier;

    /// <summary>The item for the track that the engine drives on, or 0. Only works after the game has processed its templates.</summary>
    public static ulong FindTrackItem()
    {
        string trackSet = ItemTemplateManager.getTrainVehicleTemplate(Identifier).trackSetIdentifier;
        foreach (TrainTrackTemplate track in ItemTemplateManager.getAllTrainTrackTemplates().Values)
        {
            if (track.trackSetIdentifier == trackSet && track.parentItemTemplate != null)
            {
                return track.parentItemTemplate.id;
            }
        }

        return 0;
    }

    /// <summary>Returns false if the game has no engine to copy.</summary>
    public static bool Register()
    {
        if (!AssetManager.tryGetAsset(OriginalVehicle, out TrainVehicleTemplate originalVehicle)
            || !AssetManager.tryGetAsset(OriginalItem, out ItemTemplate originalItem)
            || !AssetManager.tryGetAsset(OriginalRecipe, out CraftingRecipe originalRecipe))
        {
            ModLog.Warning("The train engine of the game was not found, so the Track Borer was not added.");
            return false;
        }

        TrainVehicleTemplate vehicle = Object.Instantiate(originalVehicle);
        vehicle.identifier = Identifier;
        vehicle.displayName = BorerDialog.Name;
        vehicle.energyConsumptionKW_str = PowerInKilowatts;
        vehicle.defaultObjectColor = Paint;
        Safely.Run("Adding the drill", () => vehicle.prefab_topPart = CreateModel(originalVehicle.prefab_topPart));

        ItemTemplate item = Object.Instantiate(originalItem);
        item.identifier = Identifier;
        item.name = BorerDialog.Name;
        item.icon_identifier = BorerIcon.Identifier;
        item.trainVehicle_templateIdentifier = Identifier;

        CraftingRecipe recipe = Object.Instantiate(originalRecipe);
        recipe.identifier = Identifier;
        recipe.name = BorerDialog.Name;
        recipe.icon_identifier = BorerIcon.Identifier;
        recipe.relatedItemTemplateIdentifier = Identifier;
        recipe.input_data = [Amount(OriginalItem, 1), Amount(SteelBeams, 100), Amount(Components, 50)];
        recipe.output_data = [Amount(Identifier, 1)];
        recipe.timeMs = SecondsToCraft * 1000;
        recipe.sortingOrderWithinRowGroup = originalRecipe.sortingOrderWithinRowGroup + 1;
        recipe._infoBox = "";

        AssetManager.registerAsset(vehicle, enableAssetOverwriting: false);
        AssetManager.registerAsset(item, enableAssetOverwriting: false);
        AssetManager.registerAsset(recipe, enableAssetOverwriting: false);
        ModLog.Info("Registered the engine '" + Identifier + "'");
        return true;
    }

    private static CraftingRecipe.CraftingRecipeItemInput Amount(string item, int amount) =>
        new() { identifier = item, amount = amount, percentage_str = "1" };

    /// <summary>
    /// The engine of the game with the drill of its drill ship. The copy stays below an inactive object, so that nothing in it
    /// runs before the game creates an engine from it.
    /// </summary>
    private static GameObject CreateModel(GameObject engine)
    {
        if (!AssetManager.tryGetAsset(DrillShip, out ItemTemplate drillShip)
            || !drillShip.drillBot_prefab.TryGetComponent(out NativelyManagedDrillBotGO ship) || ship.animation_drilling == null)
        {
            throw new InvalidOperationException("The game has no drill ship with a drill.");
        }

        var storage = new GameObject("TrackBorerModels");
        storage.SetActive(false);
        Object.DontDestroyOnLoad(storage);
        GameObject model = Object.Instantiate(engine, storage.transform);
        model.name = "TrackBorer";

        GameObject drill = Object.Instantiate(ship.animation_drilling.gameObject, model.transform);
        drill.name = "Drill";
        drill.transform.localScale = Vector3.one * DrillScale;
        drill.transform.localRotation = Quaternion.Euler(0, 90, 0); // The drill ship looks along its x axis.
        drill.transform.localPosition =
            new Vector3(0, DrillHeight - (RingHeight * DrillScale), DrillFront + (RingDepth * DrillScale));
        foreach (string name in UnusedDrills)
        {
            Transform unused = drill.transform.Find(name);
            if (unused != null)
            {
                unused.gameObject.SetActive(false);
            }
        }

        drill.SetActive(true);
        drill.AddComponent<DrillHead>();
        return model;
    }
}
