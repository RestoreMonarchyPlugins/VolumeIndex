using HarmonyLib;
using RestoreMonarchy.VolumeIndex.Indexing;
using SDG.Unturned;
using System.Collections.Generic;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Patches
{
    [HarmonyPatch(typeof(VolumeManager<OxygenVolume, OxygenVolumeManager>))]
    internal static class OxygenVolumePatches
    {
        internal static readonly VolumeRegionIndex<OxygenVolume, OxygenVolumeManager> Index = new();

        [HarmonyPatch(nameof(VolumeManager<OxygenVolume, OxygenVolumeManager>.AddVolume))]
        [HarmonyPostfix]
        static void OnAddVolume(object volume)
        {
            if (volume is OxygenVolume ov) Index.Add(ov);
        }

        [HarmonyPatch(nameof(VolumeManager<OxygenVolume, OxygenVolumeManager>.RemoveVolume))]
        [HarmonyPostfix]
        static void OnRemoveVolume(object volume)
        {
            if (volume is OxygenVolume ov) Index.Remove(ov);
        }

        [HarmonyPatch(nameof(VolumeManager<OxygenVolume, OxygenVolumeManager>.GetFirstOverlappingVolume))]
        [HarmonyPrefix]
        static bool GetFirstOverlappingVolume(object __instance, Vector3 position, ref OxygenVolume __result)
        {
            if (!(__instance is OxygenVolumeManager)) return true;

            List<OxygenVolume> candidates = Index.GetCandidates(position);
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    OxygenVolume v = candidates[i];
                    if (v != null && v.IsPositionInsideVolume(position))
                    {
                        __result = v;
                        return false;
                    }
                }
            }
            __result = null;
            return false;
        }
    }

    // OxygenVolumeManager has two custom methods that scan sub-lists by isBreathable.
    // Replace them with bucket-filtered scans matching the same alpha-aware semantics.
    [HarmonyPatch(typeof(OxygenVolumeManager))]
    internal static class OxygenVolumeManagerPatches
    {
        [HarmonyPatch(nameof(OxygenVolumeManager.IsPositionInsideBreathableVolume))]
        [HarmonyPrefix]
        static bool IsPositionInsideBreathableVolume(Vector3 position, out float maxAlpha, ref bool __result)
        {
            __result = ScanByBreathability(position, breathable: true, out maxAlpha);
            return false;
        }

        [HarmonyPatch(nameof(OxygenVolumeManager.IsPositionInsideNonBreathableVolume))]
        [HarmonyPrefix]
        static bool IsPositionInsideNonBreathableVolume(Vector3 position, out float maxAlpha, ref bool __result)
        {
            __result = ScanByBreathability(position, breathable: false, out maxAlpha);
            return false;
        }

        private static bool ScanByBreathability(Vector3 position, bool breathable, out float maxAlpha)
        {
            maxAlpha = 0f;
            bool result = false;
            List<OxygenVolume> candidates = OxygenVolumePatches.Index.GetCandidates(position);
            if (candidates == null) return false;
            for (int i = 0; i < candidates.Count; i++)
            {
                OxygenVolume v = candidates[i];
                if (v == null || v.isBreathable != breathable) continue;
                if (v.IsPositionInsideVolumeWithAlpha(position, out float alpha))
                {
                    result = true;
                    if (alpha > maxAlpha) maxAlpha = alpha;
                    if (maxAlpha > 0.9999f)
                    {
                        maxAlpha = 1f;
                        break;
                    }
                }
            }
            return result;
        }
    }
}
