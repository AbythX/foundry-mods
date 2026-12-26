using System.Collections.Generic;

using HarmonyLib;

using UnityEngine;

namespace TrackBorer.Game.World;

/// <summary>
/// Combines the icons of the engine and the drill ship into one for the Track Borer, when the game starts. So the mod contains
/// no pictures of the game.
/// </summary>
internal static class BorerIcon
{
    /// <summary>Stored nowhere, only used to find the icon.</summary>
    public const string Identifier = "abythx_track_borer";

    public const string EngineIcon = "train_engine_01";
    public const string DrillIcon = "drill_ship";

    internal const string IconsField = "dict_icons";

    /// <summary>All positions below belong to icons of this size.</summary>
    private const int Size = 512;

    // The drill in the icon of the drill ship is an ellipse.
    private const float DrillX = 333, DrillY = 308, DrillRadiusA = 185, DrillRadiusB = 150, DrillAngle = 62 * Mathf.Deg2Rad;

    // Where it gets to, at the front of the engine.
    private const float TargetX = 355, TargetY = 335, TargetScale = 0.84f;

    /// <summary>Runs after the game has loaded its icons, and before the templates look for theirs.</summary>
    public static void Register()
    {
        var icons = (Dictionary<int, Dictionary<ulong, Sprite>>)AccessTools.Field(typeof(ResourceDB), IconsField).GetValue(null);
        int folder = GlobalStateManager.getUIPreset().iconPresetFolder;
        Sprite engine = ResourceDB.getIcon(EngineIcon);
        Sprite icon = engine;
        if (!GlobalStateManager.isDedicatedServer) // It has no graphics.
        {
            Safely.Run("Drawing the icon", () => icon = Combine(engine, ResourceDB.getIcon(DrillIcon)));
        }

        icons[folder][GameRoot.generateStringHash64(Identifier + "_" + folder)] = icon;
    }

    private static Sprite Combine(Sprite engineIcon, Sprite drillIcon)
    {
        Color32[] pixels = Read(engineIcon.texture);
        Color32[] drill = Read(drillIcon.texture);
        for (int row = 0; row < Size; row++)
        {
            for (int x = 0; x < Size; x++)
            {
                int index = (row * Size) + x;
                int y = Size - 1 - row; // Textures start at the bottom.
                Color32 color = PaintOrange(pixels[index]);
                int drillX = (int)(((x - TargetX) / TargetScale) + DrillX);
                int drillY = (int)(((y - TargetY) / TargetScale) + DrillY);
                if (drillX is >= 0 and < Size && drillY is >= 0 and < Size)
                {
                    Color32 metal = drill[((Size - 1 - drillY) * Size) + drillX];
                    color = Color32.Lerp(color, metal, GetDrillOpacity(metal, drillX - DrillX, drillY - DrillY));
                }

                pixels[index] = color;
            }
        }

        var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: true) { name = Identifier };
        texture.SetPixels32(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        return Sprite.Create(texture, new Rect(0, 0, Size, Size), engineIcon.pivot / engineIcon.rect.size, engineIcon.pixelsPerUnit);
    }

    /// <summary>Swaps red and blue where the paint is. The background is blue too, but much less.</summary>
    private static Color32 PaintOrange(Color32 color) =>
        Color32.Lerp(color, new Color32(color.b, color.g, color.r, color.a), (color.b - color.r - 45) / 40f);

    /// <summary>The drill is grey, and everything behind it is blue.</summary>
    private static float GetDrillOpacity(Color32 color, float x, float y)
    {
        float a = ((x * Mathf.Cos(DrillAngle)) + (y * Mathf.Sin(DrillAngle))) / DrillRadiusA;
        float b = ((y * Mathf.Cos(DrillAngle)) - (x * Mathf.Sin(DrillAngle))) / DrillRadiusB;
        return Mathf.Clamp01((30 - (color.b - color.r)) / 8f) * Mathf.Clamp01((1 - (a * a) - (b * b)) * 12);
    }

    /// <summary>The game keeps its icons only on the graphics card, so they have to be drawn once to read them.</summary>
    private static Color32[] Read(Texture texture)
    {
        RenderTexture target = RenderTexture.GetTemporary(Size, Size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previous = RenderTexture.active;
        var copy = new Texture2D(Size, Size, TextureFormat.RGBA32, mipChain: false);
        try
        {
            Graphics.Blit(texture, target);
            RenderTexture.active = target;
            copy.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            return copy.GetPixels32();
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(copy);
        }
    }
}
