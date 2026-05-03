using HarmonyLib;
using RestoreMonarchy.VolumeIndex.Indexing;
using SDG.Framework.Devkit;
using SDG.Unturned;
using System.Collections.Generic;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Patches
{
    [HarmonyPatch(typeof(VolumeManager<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager>))]
    internal static class UndergroundWhitelistVolumePatches
    {
        internal static readonly VolumeRegionIndex<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager> Index = new();

        [HarmonyPatch(nameof(VolumeManager<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager>.AddVolume))]
        [HarmonyPostfix]
        static void OnAddVolume(object volume)
        {
            if (volume is UndergroundWhitelistVolume uwv) Index.Add(uwv);
        }

        [HarmonyPatch(nameof(VolumeManager<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager>.RemoveVolume))]
        [HarmonyPostfix]
        static void OnRemoveVolume(object volume)
        {
            if (volume is UndergroundWhitelistVolume uwv) Index.Remove(uwv);
        }

        [HarmonyPatch(nameof(VolumeManager<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager>.GetFirstOverlappingVolume))]
        [HarmonyPrefix]
        static bool GetFirstOverlappingVolume(object __instance, Vector3 position, ref UndergroundWhitelistVolume __result)
        {
            if (!(__instance is UndergroundWhitelistVolumeManager)) return true;

            List<UndergroundWhitelistVolume> candidates = Index.GetCandidates(position);
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    UndergroundWhitelistVolume v = candidates[i];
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
