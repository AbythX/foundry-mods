using ExcavationPlanner.Core.Terrain;

using UnityEngine;
using UnityEngine.EventSystems;

namespace ExcavationPlanner.Game.Ui;

/// <summary>
/// Mouse input on the map while an area is selected. Sits on the same object as the game's own drag handler, which
/// is turned off during that time.
/// </summary>
internal sealed class AreaInput : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    private MapScrollManager _scrolling;
    private ChunkHighlight _highlight;
    private AreaPanel _panel;
    private ChunkPos? _dragStart;
    private bool _isRemoving;

    public static AreaInput Create(MapScrollManager scrolling, ChunkHighlight highlight, AreaPanel panel)
    {
        var input = scrolling.gameObject.AddComponent<AreaInput>();
        input._scrolling = scrolling;
        input._highlight = highlight;
        input._panel = panel;
        input.enabled = false;
        return input;
    }

    public void SetActive(bool isActive)
    {
        enabled = isActive;
        _scrolling.enabled = !isActive;
        _dragStart = null;
        _highlight.SetDrag(null);
        _highlight.gameObject.SetActive(isActive);
    }

    public void OnBeginDrag(PointerEventData eventData) => Safely.Run("Selecting", () =>
    {
        if (eventData.button == PointerEventData.InputButton.Left
            && !UiBuilder.IsOverMapBlocker(eventData.pressPosition)
            && _highlight.TryGetChunk(eventData.pressPosition, out ChunkPos chunk))
        {
            _dragStart = chunk;
            _isRemoving = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        }
    });

    public void OnDrag(PointerEventData eventData) => Safely.Run("Selecting", () =>
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            _scrolling.mapFrame.dragFocusSetDelta(eventData.delta);
        }
        else if (_dragStart is ChunkPos start && _highlight.TryGetChunk(eventData.position, out ChunkPos chunk))
        {
            _highlight.SetDrag((start, chunk, _isRemoving));
        }
    });

    public void OnEndDrag(PointerEventData eventData) => Safely.Run("Selecting", () =>
    {
        if (eventData.button != PointerEventData.InputButton.Left || !(_dragStart is ChunkPos start))
        {
            return;
        }

        _dragStart = null;
        _highlight.SetDrag(null);
        if (_highlight.TryGetChunk(eventData.position, out ChunkPos chunk))
        {
            _panel.OnDragged(start, chunk, _isRemoving);
        }
    });

    public void OnPointerClick(PointerEventData eventData) => Safely.Run("Selecting", () =>
    {
        // Unity also reports a click at the end of a drag.
        if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging
            && !UiBuilder.IsOverMapBlocker(eventData.position)
            && _highlight.TryGetChunk(eventData.position, out ChunkPos chunk))
        {
            _panel.OnClicked(chunk);
        }
    });

    /// <summary>The map moves in Update.</summary>
    private void LateUpdate()
    {
        if (!Safely.Run("Showing the selection", _highlight.UpdatePosition))
        {
            _panel.Close();
        }
    }
}
