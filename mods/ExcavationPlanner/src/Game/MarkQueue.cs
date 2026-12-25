using System.Collections.Generic;
using ExcavationPlanner.Core;
using UnityEngine;

namespace ExcavationPlanner.Game
{
    /// <summary>
    /// Marks many boxes one after another, also while the map is closed. A single queue keeps the order, so that Unmark
    /// also works while marks are still being added. Lives as long as the loaded world.
    /// </summary>
    internal sealed class MarkQueue : MonoBehaviour
    {
        private const float SecondsBetweenBoxes = 0.1f;

        private readonly Queue<(IGame Game, BlockBox Box, bool Mark)> boxes = new Queue<(IGame, BlockBox, bool)>();
        private float nextTime;

        public static MarkQueue Get()
        {
            GameObject owner = GameRoot.getSingleton().gameObject;
            return owner.TryGetComponent(out MarkQueue queue) ? queue : owner.AddComponent<MarkQueue>();
        }

        public void Add(IGame game, IEnumerable<BlockBox> newBoxes, bool mark)
        {
            foreach (BlockBox box in newBoxes)
            {
                boxes.Enqueue((game, box, mark));
            }
        }

        private void Update()
        {
            if (boxes.Count == 0 || Time.unscaledTime < nextTime)
            {
                return;
            }
            nextTime = Time.unscaledTime + SecondsBetweenBoxes;
            (IGame game, BlockBox box, bool mark) = boxes.Dequeue();
            Safely.Run("Marking a chunk", () => game.SetMiningArea(box, mark));
        }
    }
}
