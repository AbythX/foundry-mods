using ExcavationPlanner.Core.Deposits;

using UnityEngine;

namespace ExcavationPlanner.Game.Ui;

/// <summary>
/// Everything the mod shows on the map. The panels do not know each other, this class connects them and the patches.
/// </summary>
internal sealed class MapUi
{
    private static MapUi s_current;

    private readonly MapFrame _map;

    /// <summary>Marks of another world may not exist in this one.</summary>
    private readonly MarkMemory _memory = new MarkMemory();

    /// <summary>Both are null until they are needed, or if they could not be created.</summary>
    private DepositPopup _popup;
    private AreaPanel _area;

    private MapUi(MapFrame map)
    {
        _map = map;
    }

    public static bool IsSelectingArea => s_current != null && s_current._area != null && s_current._area.IsOpen;

    /// <summary>Avoids showing outdated panels.</summary>
    public static void OnMapOpening()
    {
        MapUi ui = GetCurrent();
        ui._popup?.Hide();
        ui._area ??= new AreaPanel(ui._map, onOpening: () => ui._popup?.Hide());
        ui._area.Close();
    }

    public static void ShowDeposit(Deposit deposit)
    {
        MapUi ui = GetCurrent();
        ui._popup ??= new DepositPopup(ui._map, ui._memory);
        ui._popup.Show(deposit);
    }

    /// <summary>True if a click at the cursor belongs to a panel or other UI, not to the map below it.</summary>
    public static bool IsBlockingPointer()
    {
        MapUi ui = GetCurrent();
        return (ui._popup != null && ui._popup.IsBlockingPointer())
            || (ui._area != null && ui._area.IsBlockingClicks)
            || UiBuilder.IsOverMapBlocker(Input.mousePosition);
    }

    /// <summary>The game creates a new map for every loaded world, and destroys the old one with all panels.</summary>
    private static MapUi GetCurrent()
    {
        MapFrame map = MapFrame.getInstance();
        if (s_current == null || s_current._map == null || s_current._map != map)
        {
            s_current = new MapUi(map);
        }

        return s_current;
    }
}
