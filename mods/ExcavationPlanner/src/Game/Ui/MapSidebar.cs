using System;

using UnityEngine;
using UnityEngine.UI;

namespace ExcavationPlanner.Game.Ui;

/// <summary>
/// A panel next to the map, at the same place and with the same width as the waypoint list and the train info of the
/// game. Closes with the icon in its header bar, or with Escape before the map does.
/// </summary>
internal sealed class MapSidebar : MonoBehaviour, IEscapeCloseable
{
    private const float Width = 450f;
    private const float Spacing = 5f;

    private UIHeaderBar _header;
    private Action _onClose;
    private Action _onUpdate;

    public string Title
    {
        set => _header.setText(value);
    }

    public bool IsOpen => gameObject.activeSelf;

    /// <summary>Creates a closed panel.</summary>
    /// <param name="onClose">Runs when the player closes the panel, and has to call <see cref="Close"/>.</param>
    /// <param name="onUpdate">Runs in every frame while the panel is open.</param>
    public static MapSidebar Create(string name, MapFrame map, string title, Action onClose, Action onUpdate)
    {
        Transform mapView = map.mapScrollManager.transform;
        RectTransform root = UiBuilder.CreateRect(name, mapView.parent);
        try
        {
            // Unity would call OnEnable before the panel is complete.
            root.gameObject.SetActive(false);
            root.SetSiblingIndex(mapView.GetSiblingIndex());
            var element = root.gameObject.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = Width;
            element.flexibleHeight = 1f;
            UiBuilder.AddVerticalLayout(root, Spacing);

            var sidebar = root.gameObject.AddComponent<MapSidebar>();
            sidebar._onClose = onClose;
            sidebar._onUpdate = onUpdate;
            sidebar._header = UiBuilder.CreateHeaderBar(root, sidebar.CloseByPlayer);
            sidebar.Title = title;
            return sidebar;
        }
        catch
        {
            Destroy(root.gameObject);
            throw;
        }
    }

    public void Open()
    {
        if (!IsOpen)
        {
            gameObject.SetActive(true);
            AudioManager.playUISoundEffect(ResourceDB.resourceLinker.audioClip_UIOpen);
        }
    }

    /// <summary>Without a sound, because this also runs while the map opens.</summary>
    public void Close() => gameObject.SetActive(false);

    public void CloseByPlayer() => Safely.Run("Closing a panel", () =>
    {
        _onClose();
        AudioManager.playUISoundEffect(ResourceDB.resourceLinker.audioClip_UIClose);
    });

    public void iec_registerFrameOpening() => GlobalStateManager.registerEscapeCloseable(this);

    public void iec_registerFrameClosing() => GlobalStateManager.deRegisterEscapeCloseable(this);

    public void iec_triggerFrameClose() => CloseByPlayer();

    private void Update()
    {
        if (_onUpdate != null && !Safely.Run("Updating a panel", _onUpdate))
        {
            _onUpdate = null; // It would fail and log again in every frame.
        }
    }

    private void OnEnable() => Safely.Run("Registering a panel", iec_registerFrameOpening);

    private void OnDisable() => Safely.Run("Unregistering a panel", iec_registerFrameClosing);
}
