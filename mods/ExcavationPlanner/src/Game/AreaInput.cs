using ExcavationPlanner.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ExcavationPlanner.Game
{
    /// <summary>
    /// Mouse input on the map while an area is selected. Sits on the same object as the game's own drag handler, which
    /// is turned off during that time.
    /// </summary>
    internal sealed class AreaInput : MonoBehaviour,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        private MapScrollManager scrolling;
        private ChunkHighlight highlight;
        private ChunkPos? dragStart;
        private bool isRemoving;

        public static AreaInput Create(MapScrollManager scrolling, ChunkHighlight highlight)
        {
            var input = scrolling.gameObject.AddComponent<AreaInput>();
            input.scrolling = scrolling;
            input.highlight = highlight;
            input.enabled = false;
            return input;
        }

        public void SetActive(bool isActive)
        {
            enabled = isActive;
            scrolling.enabled = !isActive;
            dragStart = null;
            highlight.SetDrag(null);
            highlight.gameObject.SetActive(isActive);
        }

        public void OnBeginDrag(PointerEventData eventData) => Safely.Run("Selecting", () =>
        {
            if (eventData.button == PointerEventData.InputButton.Left
                && !UiBuilder.IsOverMapBlocker(eventData.pressPosition)
                && highlight.TryGetChunk(eventData.pressPosition, out ChunkPos chunk))
            {
                dragStart = chunk;
                isRemoving = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            }
        });

        public void OnDrag(PointerEventData eventData) => Safely.Run("Selecting", () =>
        {
            if (eventData.button != PointerEventData.InputButton.Left)
            {
                scrolling.mapFrame.dragFocusSetDelta(eventData.delta);
            }
            else if (dragStart is ChunkPos start && highlight.TryGetChunk(eventData.position, out ChunkPos chunk))
            {
                highlight.SetDrag((start, chunk, isRemoving));
            }
        });

        public void OnEndDrag(PointerEventData eventData) => Safely.Run("Selecting", () =>
        {
            if (eventData.button != PointerEventData.InputButton.Left || !(dragStart is ChunkPos start))
            {
                return;
            }
            dragStart = null;
            highlight.SetDrag(null);
            if (highlight.TryGetChunk(eventData.position, out ChunkPos chunk))
            {
                AreaPanel.OnDragged(start, chunk, isRemoving);
            }
        });

        public void OnPointerClick(PointerEventData eventData) => Safely.Run("Selecting", () =>
        {
            // Unity also reports a click at the end of a drag.
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging
                && !UiBuilder.IsOverMapBlocker(eventData.position)
                && highlight.TryGetChunk(eventData.position, out ChunkPos chunk))
            {
                AreaPanel.OnClicked(chunk);
            }
        });

        /// <summary>The map moves in Update.</summary>
        private void LateUpdate()
        {
            if (!Safely.Run("Showing the selection", highlight.UpdatePosition))
            {
                AreaPanel.Close();
            }
        }
    }
}
