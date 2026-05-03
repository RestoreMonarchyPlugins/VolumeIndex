using SDG.Unturned;
using System.Collections.Generic;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Indexing
{
    /// <summary>
    /// Region-bucketed spatial index for one volume type. Each region cell holds the list
    /// of volumes whose world-space AABB overlaps it. Lookup walks the single cell that
    /// contains the query point, replacing the engine's linear scan over all volumes.
    ///
    /// Not thread-safe. All access goes through Unity main thread per Unturned conventions.
    /// </summary>
    internal class VolumeRegionIndex<TVolume, TManager>
        where TVolume : LevelVolume<TVolume, TManager>
        where TManager : VolumeManager<TVolume, TManager>
    {
        // 64x64 cells. Lazily allocate each list on first volume insert.
        private readonly List<TVolume>[,] cells;
        private readonly Dictionary<TVolume, RegionRange> volumeCells;
        private readonly int worldSize;

        private struct RegionRange
        {
            public int x0, y0, x1, y1;
        }

        public int VolumeCount => volumeCells.Count;

        public VolumeRegionIndex()
        {
            worldSize = Regions.WORLD_SIZE;
            cells = new List<TVolume>[worldSize, worldSize];
            volumeCells = new Dictionary<TVolume, RegionRange>(64);
        }

        public void Add(TVolume volume)
        {
            if (volume == null) return;
            if (volumeCells.ContainsKey(volume)) return; // double-add guard

            if (!VolumeBoundsHelper.TryGetWorldAabb<TVolume, TManager>(volume, out Vector3 min, out Vector3 max))
                return;
            if (!VolumeBoundsHelper.TryGetRegionRange(min, max, out int x0, out int y0, out int x1, out int y1))
                return;

            for (int x = x0; x <= x1; x++)
            {
                for (int y = y0; y <= y1; y++)
                {
                    var list = cells[x, y];
                    if (list == null)
                    {
                        list = new List<TVolume>(2);
                        cells[x, y] = list;
                    }
                    list.Add(volume);
                }
            }
            volumeCells[volume] = new RegionRange { x0 = x0, y0 = y0, x1 = x1, y1 = y1 };
        }

        public void Remove(TVolume volume)
        {
            if (volume == null) return;
            if (!volumeCells.TryGetValue(volume, out RegionRange range)) return;

            for (int x = range.x0; x <= range.x1; x++)
            {
                for (int y = range.y0; y <= range.y1; y++)
                {
                    var list = cells[x, y];
                    list?.Remove(volume);
                }
            }
            volumeCells.Remove(volume);
        }

        public void Clear()
        {
            for (int x = 0; x < worldSize; x++)
                for (int y = 0; y < worldSize; y++)
                    cells[x, y] = null;
            volumeCells.Clear();
        }

        /// <summary>
        /// Get the list of volume candidates for the cell containing position. Returns null
        /// if position outside world or cell empty. Caller still does precise IsPositionInsideVolume.
        /// </summary>
        public List<TVolume> GetCandidates(Vector3 position)
        {
            if (!Regions.tryGetCoordinate(position, out byte x, out byte y))
                return null;
            return cells[x, y];
        }

        /// <summary>
        /// Returns max bucket size, total bucket entries (including duplicates from overlap),
        /// and number of non-empty cells.
        /// </summary>
        public void GetStats(out int maxBucket, out int totalEntries, out int nonEmptyCells)
        {
            maxBucket = 0;
            totalEntries = 0;
            nonEmptyCells = 0;
            for (int x = 0; x < worldSize; x++)
            {
                for (int y = 0; y < worldSize; y++)
                {
                    var list = cells[x, y];
                    if (list == null || list.Count == 0) continue;
                    nonEmptyCells++;
                    totalEntries += list.Count;
                    if (list.Count > maxBucket) maxBucket = list.Count;
                }
            }
        }
    }
}
