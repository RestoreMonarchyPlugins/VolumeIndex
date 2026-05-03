using HarmonyLib;
using RestoreMonarchy.VolumeIndex.Indexing;
using SDG.Unturned;
using System.Collections.Generic;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Patches
{
    [HarmonyPatch(typeof(VolumeManager<HordePurchaseVolume, HordePurchaseVolumeManager>))]
    internal static class HordePurchaseVolumePatches
    {
        internal static readonly VolumeRegionIndex<HordePurchaseVolume, HordePurchaseVolumeManager> Index = new();

        [HarmonyPatch(nameof(VolumeManager<HordePurchaseVolume, HordePurchaseVolumeManager>.AddVolume))]
        [HarmonyPostfix]
        static void OnAddVolume(object volume)
        {
            if (volume is HordePurchaseVolume hpv) Index.Add(hpv);
        }

        [HarmonyPatch(nameof(VolumeManager<HordePurchaseVolume, HordePurchaseVolumeManager>.RemoveVolume))]
        [HarmonyPostfix]
        static void OnRemoveVolume(object volume)
        {
            if (volume is HordePurchaseVolume hpv) Index.Remove(hpv);
        }

        [HarmonyPatch(nameof(VolumeManager<HordePurchaseVolume, HordePurchaseVolumeManager>.GetFirstOverlappingVolume))]
        [HarmonyPrefix]
        static bool GetFirstOverlappingVolume(object __instance, Vector3 position, ref HordePurchaseVolume __result)
        {
            if (!(__instance is HordePurchaseVolumeManager)) return true;

            List<HordePurchaseVolume> candidates = Index.GetCandidates(position);
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    HordePurchaseVolume v = candidates[i];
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
