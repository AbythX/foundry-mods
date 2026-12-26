using System.Collections.Generic;

using ExcavationPlanner.Core.Shared;

using UnityEngine;

namespace ExcavationPlanner.Game.World;

/// <summary>
/// Harvests trees and rocks a few at a time, with the same event as harvesting by hand, so it is synced by the game and
/// gives the items to the player. Lives as long as the loaded world.
/// </summary>
internal sealed class HarvestQueue : MonoBehaviour
{
    private const float SecondsBetweenSteps = 0.1f;
    private const int EntitiesPerStep = 5;

    /// <summary>In multiplayer, it takes a moment until an event has happened.</summary>
    private const float SecondsToCheck = 1f;
    private const int MaxAttempts = 5;

    // Results of the game's function. Everything else means that it did not work.
    private const uint Harvested = 0;
    private const uint HarvestedWithSpecialDrop = 1;
    private const uint InventoryFull = 3;

    private readonly Queue<Entry> _entries = new Queue<Entry>();
    private float _nextTime;

    public bool IsHarvesting => _entries.Count > 0;

    public static HarvestQueue Get()
    {
        GameObject owner = GameRoot.getSingleton().gameObject;
        return owner.TryGetComponent(out HarvestQueue queue) ? queue : owner.AddComponent<HarvestQueue>();
    }

    public WorkProgress Add(IReadOnlyList<ulong> entityIds)
    {
        enabled = true;
        var progress = new WorkProgress(entityIds.Count);
        foreach (ulong entityId in entityIds)
        {
            _entries.Enqueue(new Entry { EntityId = entityId, Progress = progress });
        }

        return progress;
    }

    public void Cancel()
    {
        foreach (Entry entry in _entries)
        {
            entry.Progress.Finish();
        }

        _entries.Clear();
    }

    private void Update()
    {
        if (_entries.Count == 0)
        {
            // Unity does not call this again until something is added.
            enabled = false;
            return;
        }

        if (Time.unscaledTime < _nextTime)
        {
            return;
        }

        _nextTime = Time.unscaledTime + SecondsBetweenSteps;
        for (int i = 0; i < EntitiesPerStep && _entries.Count > 0 && _entries.Peek().NextCheck <= Time.unscaledTime; i++)
        {
            Entry entry = _entries.Dequeue();
            if (!Safely.Run("Harvesting", () => Process(entry)))
            {
                entry.Progress.Fail();
                entry.Progress.Advance();
            }
        }
    }

    /// <summary>
    /// An entry is only done when the tree or rock is gone. The inventory can fill up between sending the event and
    /// processing it, and then the game leaves it standing.
    /// </summary>
    private void Process(Entry entry)
    {
        if (BuildingManager.buildingManager_getEntityPtr(entry.EntityId) == 0)
        {
            entry.Progress.Advance();
            return;
        }

        ulong player = GameRoot.getClientUsernameHash();
        uint result = Character.RemoveWorldDecorEvent.buildingManager_demolishWorldDecor(
            entry.EntityId, player, validateOnly: IOBool.iotrue, useVisualInventory: IOBool.iofalse,
            placeholderAlreadySpawned: IOBool.iofalse, showPickUpNotificationsOnValidation: IOBool.iofalse);
        if (result == InventoryFull)
        {
            StopWithFullInventory(entry);
            return;
        }

        if ((result != Harvested && result != HarvestedWithSpecialDrop) || entry.Attempts == MaxAttempts)
        {
            Debug.LogWarning($"[ExcavationPlanner] Could not harvest entity {entry.EntityId}, result {result}, "
                + $"attempts {entry.Attempts}");
            entry.Progress.Fail();
            entry.Progress.Advance();
            return;
        }

        GameRoot.addLockstepEvent(new Character.RemoveWorldDecorEvent(player, entry.EntityId, 0uL));
        entry.Attempts++;
        entry.NextCheck = Time.unscaledTime + SecondsToCheck;
        _entries.Enqueue(entry);
    }

    private void StopWithFullInventory(Entry current)
    {
        current.Progress.StopWithFullInventory();
        foreach (Entry entry in _entries)
        {
            entry.Progress.StopWithFullInventory();
        }

        _entries.Clear();
    }

    private sealed class Entry
    {
        public ulong EntityId;
        public WorkProgress Progress;
        public int Attempts;
        public float NextCheck;
    }
}
