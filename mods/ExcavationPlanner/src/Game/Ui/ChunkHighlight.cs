using System;
using System.Collections.Generic;

using ExcavationPlanner.Core.Terrain;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game.Ui;

/// <summary>
/// Draws the selected chunks on the map. One local unit is one chunk, and the origin is chunk 0, 0, so that
/// moving and zooming the map only changes the transform.
/// </summary>
internal sealed class ChunkHighlight : MaskableGraphic
{
    /// <summary>Leaves a gap, so that single chunks stay visible.</summary>
    private const float Inset = 0.04f;

    /// <summary>Unity hides graphics whose rectangle is outside of the map, so it covers everything.</summary>
    private const float Size = 200000f;

    private static readonly Color32 SelectedColor = new Color32(255, 190, 60, 110);
    private static readonly Color32 AddColor = new Color32(120, 220, 140, 110);
    private static readonly Color32 RemoveColor = new Color32(255, 110, 95, 130);

    private IReadOnlyList<ChunkPos> _selected = Array.Empty<ChunkPos>();
    private (ChunkPos From, ChunkPos To, bool IsRemoving)? _drag;
    private MapFrame _map;
    private MapTile _tile;

    public static ChunkHighlight Create(MapFrame map)
    {
        // Next to the map tiles, so that markers stay on top.
        RectTransform rect = UiBuilder.CreateRect("ExcavationPlannerSelection", map.container_map_backgroundLayer_transform);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(Size, Size);
        rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        var highlight = rect.gameObject.AddComponent<ChunkHighlight>();
        highlight.raycastTarget = false;
        highlight._map = map;
        return highlight;
    }

    /// <summary>The list must not change afterwards.</summary>
    public void SetSelected(IReadOnlyList<ChunkPos> chunks)
    {
        // Drawing thousands of chunks again is slow, and most clicks do not change the selection.
        if (!ReferenceEquals(_selected, chunks))
        {
            _selected = chunks;
            SetVerticesDirty();
        }
    }

    /// <summary>The rectangle that is being dragged, or null.</summary>
    public void SetDrag((ChunkPos From, ChunkPos To, bool IsRemoving)? rectangle)
    {
        // The mouse moves many times within the same chunk.
        if (!Equals(_drag, rectangle))
        {
            _drag = rectangle;
            SetVerticesDirty();
        }
    }

    /// <summary>Follows the map. Call it after the map has moved.</summary>
    public void UpdatePosition()
    {
        // The map replaces its tiles when its size changes.
        if (_tile == null)
        {
            _tile = _map.container_mapTiles.GetComponentInChildren<MapTile>();
        }

        if (_tile == null || _tile.pendingChunkX == int.MaxValue)
        {
            return;
        }

        Rect area = _tile.rectTransform.rect;
        Transform parent = rectTransform.parent;
        Vector3 min = parent.InverseTransformPoint(_tile.rectTransform.TransformPoint(area.min));
        Vector3 max = parent.InverseTransformPoint(_tile.rectTransform.TransformPoint(area.max));
        float chunkSize = (max.x - min.x) / _tile.chunksPerTile;
        var scale = new Vector3(chunkSize, chunkSize, 1f);
        var position = new Vector3(
            min.x - (_tile.pendingChunkX * chunkSize), min.y - (_tile.pendingChunkZ * chunkSize), 0f);

        // Runs every frame, but the map rarely moves.
        if (rectTransform.localScale != scale || rectTransform.localPosition != position)
        {
            rectTransform.localScale = scale;
            rectTransform.localPosition = position;
        }
    }

    public bool TryGetChunk(Vector2 screenPosition, out ChunkPos chunk)
    {
        UpdatePosition();
        Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        bool isFound = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, screenPosition, camera, out Vector2 local);
        chunk = new ChunkPos(Mathf.FloorToInt(local.x), Mathf.FloorToInt(local.y));
        return isFound;
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        foreach (ChunkPos chunk in _selected)
        {
            AddRectangle(mesh, chunk, chunk, SelectedColor);
        }

        if (_drag is (ChunkPos from, ChunkPos to, bool isRemoving))
        {
            AddRectangle(mesh, from, to, isRemoving ? RemoveColor : AddColor);
        }
    }

    private static void AddRectangle(VertexHelper mesh, ChunkPos from, ChunkPos to, Color32 color)
    {
        float minX = Mathf.Min(from.X, to.X) + Inset, maxX = Mathf.Max(from.X, to.X) + 1 - Inset;
        float minY = Mathf.Min(from.Z, to.Z) + Inset, maxY = Mathf.Max(from.Z, to.Z) + 1 - Inset;
        int first = mesh.currentVertCount;
        mesh.AddVert(new Vector3(minX, minY), color, Vector2.zero);
        mesh.AddVert(new Vector3(minX, maxY), color, Vector2.zero);
        mesh.AddVert(new Vector3(maxX, maxY), color, Vector2.zero);
        mesh.AddVert(new Vector3(maxX, minY), color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
