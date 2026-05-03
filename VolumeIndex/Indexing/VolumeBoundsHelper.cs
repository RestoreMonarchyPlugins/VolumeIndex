using SDG.Unturned;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Indexing
{
    internal static class VolumeBoundsHelper
    {
        private static void Expand(ref Vector3 min, ref Vector3 max, Vector3 p)
        {
            if (p.x < min.x) min.x = p.x;
            if (p.y < min.y) min.y = p.y;
            if (p.z < min.z) min.z = p.z;
            if (p.x > max.x) max.x = p.x;
            if (p.y > max.y) max.y = p.y;
            if (p.z > max.z) max.z = p.z;
        }

        /// <summary>
        /// Compute world-space AABB of a volume (box or sphere).
        /// Returns false if volume is null/destroyed.
        /// </summary>
        public static bool TryGetWorldAabb<TVolume, TManager>(LevelVolume<TVolume, TManager> volume, out Vector3 min, out Vector3 max)
            where TVolume : LevelVolume<TVolume, TManager>
            where TManager : VolumeManager<TVolume, TManager>
        {
            min = max = Vector3.zero;
            if (volume == null || volume.transform == null)
                return false;

            switch (volume.Shape)
            {
                case ELevelVolumeShape.Box:
                {
                    Matrix4x4 m = volume.transform.localToWorldMatrix;
                    min = max = m.MultiplyPoint3x4(new Vector3(-0.5f, -0.5f, -0.5f));
                    Expand(ref min, ref max, m.MultiplyPoint3x4(new Vector3( 0.5f, -0.5f, -0.5f)));
                    Expand(ref min, ref max, m.MultiplyPoint3x4(new Vector3(-0.5f,  0.5f, -0.5f)));
                    Expand(ref min, ref max, m.MultiplyPoint3x4(new Vector3( 0.5f,  0.5f, -0.5f)));
                    Expand(ref min, ref max, m.MultiplyPoint3x4(new Vector3(-0.5f, -0.5f,  0.5f)));
                    Expand(ref min, ref max, m.MultiplyPoint3x4(new Vector3( 0.5f, -0.5f,  0.5f)));
                    Expand(ref min, ref max, m.MultiplyPoint3x4(new Vector3(-0.5f,  0.5f,  0.5f)));
                    Expand(ref min, ref max, m.MultiplyPoint3x4(new Vector3( 0.5f,  0.5f,  0.5f)));
                    return true;
                }
                case ELevelVolumeShape.Sphere:
                {
                    float r = volume.GetSphereRadius();
                    Vector3 p = volume.transform.position;
                    min = new Vector3(p.x - r, p.y - r, p.z - r);
                    max = new Vector3(p.x + r, p.y + r, p.z + r);
                    return true;
                }
                default:
                    return false;
            }
        }

        /// <summary>
        /// Convert world XZ AABB to inclusive region cell range. Clamps to world bounds.
        /// Returns false if AABB is fully outside world.
        /// </summary>
        public static bool TryGetRegionRange(Vector3 min, Vector3 max, out int x0, out int y0, out int x1, out int y1)
        {
            // Mirrors Regions.tryGetCoordinate: x = (point.x + 4096) / 128, y = (point.z + 4096) / 128
            const float WORLD_OFFSET = 4096f;
            const float CELL_SIZE = 128f; // Regions.REGION_SIZE
            int worldSize = Regions.WORLD_SIZE;

            x0 = Mathf.FloorToInt((min.x + WORLD_OFFSET) / CELL_SIZE);
            y0 = Mathf.FloorToInt((min.z + WORLD_OFFSET) / CELL_SIZE);
            x1 = Mathf.FloorToInt((max.x + WORLD_OFFSET) / CELL_SIZE);
            y1 = Mathf.FloorToInt((max.z + WORLD_OFFSET) / CELL_SIZE);

            if (x1 < 0 || y1 < 0 || x0 >= worldSize || y0 >= worldSize)
                return false;

            if (x0 < 0) x0 = 0;
            if (y0 < 0) y0 = 0;
            if (x1 >= worldSize) x1 = worldSize - 1;
            if (y1 >= worldSize) y1 = worldSize - 1;
            return true;
        }
    }
}
