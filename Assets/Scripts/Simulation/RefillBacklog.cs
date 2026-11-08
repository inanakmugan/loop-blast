using System;
using System.Collections.Generic;
using LoopBlast.Core;

namespace LoopBlast.Simulation
{
    /// <summary>
    /// D59: per Colour, the Cells whose Cube of that Colour was destroyed, in
    /// destruction order, so a Pipe whose chain moves to a stage of that Colour
    /// can first refill them one per tick. Only Colours that are a later stage
    /// (index 1 or more) of some Pipe are tracked; a level without chains has
    /// no backlog at all. Every list is sized at construction to the most Cubes
    /// of its Colour that can ever be destroyed (the starting Cubes plus every
    /// stage capacity of that Colour), so recording never allocates. Entries are
    /// never removed from the middle: a head index passes refilled and stale
    /// ones. An entry is valid while its Cell is empty and the Cell's last
    /// destruction is that entry (a Cell's Colour never changes, so a Cell that
    /// was refilled by anything else, or destroyed again later, is skipped).
    /// </summary>
    internal sealed class RefillBacklog
    {
        private readonly Dictionary<ColorId, ColorList> lists;
        private readonly int[,] lastSerial;
        private int nextSerial = 1;

        private RefillBacklog(Dictionary<ColorId, ColorList> lists, int width, int height)
        {
            this.lists = lists;
            lastSerial = new int[width, height];
        }

        /// <summary>
        /// The backlog for a Board with <paramref name="cubeCounts"/> starting
        /// Cubes per Colour and these elements, or null when no Pipe has a stage
        /// after its first.
        /// </summary>
        public static RefillBacklog Create(int width, int height, IReadOnlyDictionary<ColorId, int> cubeCounts, IReadOnlyList<BoardElement> elements)
        {
            Dictionary<ColorId, ColorList> lists = null;
            foreach (var element in elements)
            {
                if (element.Type != ElementType.Pipe)
                {
                    continue;
                }

                for (var s = 1; s < element.Stages.Count; s++)
                {
                    lists ??= new Dictionary<ColorId, ColorList>();
                    var color = element.Stages[s].Color;
                    if (!lists.ContainsKey(color))
                    {
                        lists.Add(color, null);
                    }
                }
            }

            if (lists == null)
            {
                return null;
            }

            var colors = new List<ColorId>(lists.Keys);
            foreach (var color in colors)
            {
                cubeCounts.TryGetValue(color, out var capacity);
                foreach (var element in elements)
                {
                    if (element.Type != ElementType.Pipe)
                    {
                        continue;
                    }

                    foreach (var stage in element.Stages)
                    {
                        if (stage.Color == color && stage.Capacity > 0)
                        {
                            capacity += stage.Capacity;
                        }
                    }
                }

                lists[color] = new ColorList(capacity);
            }

            return new RefillBacklog(lists, width, height);
        }

        /// <summary>A Cube of <paramref name="color"/> at <paramref name="cell"/> was destroyed.</summary>
        public void Record(Coord cell, ColorId color)
        {
            if (!lists.TryGetValue(color, out var list))
            {
                return;
            }

            if (list.Count == list.Cells.Length)
            {
                throw new InvalidOperationException(
                    $"More Cubes of {color} were destroyed than its Cubes and Pipe capacity allow ({list.Cells.Length}): I1 was violated upstream.");
            }

            var serial = nextSerial++;
            lastSerial[cell.X, cell.Y] = serial;
            list.Cells[list.Count] = cell;
            list.Serials[list.Count] = serial;
            list.Count++;
        }

        /// <summary>True when an earlier destroyed Cell of <paramref name="color"/> is still empty. Read-only.</summary>
        public bool HasValid(ColorId color, ColorId?[,] cells)
        {
            if (!lists.TryGetValue(color, out var list))
            {
                return false;
            }

            for (var i = list.Head; i < list.Count; i++)
            {
                if (IsValid(list, i, cells))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Passes stale entries of <paramref name="color"/> and takes the first
        /// valid one, the earliest destroyed Cell still empty; false when none is left.
        /// </summary>
        public bool TryTake(ColorId color, ColorId?[,] cells, out Coord cell)
        {
            cell = default;
            if (!lists.TryGetValue(color, out var list))
            {
                return false;
            }

            while (list.Head < list.Count)
            {
                var index = list.Head++;
                if (IsValid(list, index, cells))
                {
                    cell = list.Cells[index];
                    return true;
                }
            }

            return false;
        }

        private bool IsValid(ColorList list, int index, ColorId?[,] cells)
        {
            var cell = list.Cells[index];
            return !cells[cell.X, cell.Y].HasValue && lastSerial[cell.X, cell.Y] == list.Serials[index];
        }

        private sealed class ColorList
        {
            public readonly Coord[] Cells;
            public readonly int[] Serials;
            public int Count;
            public int Head;

            public ColorList(int capacity)
            {
                Cells = new Coord[capacity];
                Serials = new int[capacity];
            }
        }
    }
}
