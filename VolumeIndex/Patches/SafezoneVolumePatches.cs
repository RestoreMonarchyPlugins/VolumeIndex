using HarmonyLib;
using RestoreMonarchy.VolumeIndex.Indexing;
using SDG.Unturned;
using System.Collections.Generic;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Patches
{
    [HarmonyPatch(typeof(VolumeManager<SafezoneVolume, SafezoneVolumeManager>))]
    internal static class SafezoneVolumePatches
    {
        internal static readonly VolumeRegionIndex<SafezoneVolume, SafezoneVolumeManager> Index = new();

        [HarmonyPatch(nameof(VolumeManager<SafezoneVolume, SafezoneVolumeManager>.AddVolume))]
        [HarmonyPostfix]
        static void OnAddVolume(object volume)
        {
            if (volume is SafezoneVolume sv) Index.Add(sv);
        }

        [HarmonyPatch(nameof(VolumeManager<SafezoneVolume, SafezoneVolumeManager>.RemoveVolume))]
        [HarmonyPostfix]
        static void OnRemoveVolume(object volume)
        {
            if (volume is SafezoneVolume sv) Index.Remove(sv);
        }

        [HarmonyPatch(nameof(VolumeManager<SafezoneVolume, SafezoneVolumeManager>.GetFirstOverlappingVolume))]
        [HarmonyPrefix]
        static bool GetFirstOverlappingVolume(object __instance, Vector3 position, ref SafezoneVolume __result)
        {
            if (!(__instance is SafezoneVolumeManager)) return true;

            List<SafezoneVolume> candidates = Index.GetCandidates(position);
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    SafezoneVolume v = candidates[i];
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
}
