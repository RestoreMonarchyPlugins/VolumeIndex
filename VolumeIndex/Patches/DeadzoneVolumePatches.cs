using HarmonyLib;
using RestoreMonarchy.VolumeIndex.Indexing;
using SDG.Framework.Devkit;
using SDG.Unturned;
using System.Collections.Generic;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Patches
{
    [HarmonyPatch(typeof(VolumeManager<DeadzoneVolume, DeadzoneVolumeManager>))]
    internal static class DeadzoneVolumePatches
    {
        internal static readonly VolumeRegionIndex<DeadzoneVolume, DeadzoneVolumeManager> Index = new();

        [HarmonyPatch(nameof(VolumeManager<DeadzoneVolume, DeadzoneVolumeManager>.AddVolume))]
        [HarmonyPostfix]
        static void OnAddVolume(object volume)
        {
            if (volume is DeadzoneVolume dv) Index.Add(dv);
        }

        [HarmonyPatch(nameof(VolumeManager<DeadzoneVolume, DeadzoneVolumeManager>.RemoveVolume))]
        [HarmonyPostfix]
        static void OnRemoveVolume(object volume)
        {
            if (volume is DeadzoneVolume dv) Index.Remove(dv);
        }

        [HarmonyPatch(nameof(VolumeManager<DeadzoneVolume, DeadzoneVolumeManager>.GetFirstOverlappingVolume))]
        [HarmonyPrefix]
        static bool GetFirstOverlappingVolume(object __instance, Vector3 position, ref DeadzoneVolume __result)
        {
            if (!(__instance is DeadzoneVolumeManager)) return true;

            List<DeadzoneVolume> candidates = Index.GetCandidates(position);
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    DeadzoneVolume v = candidates[i];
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

    [HarmonyPatch(typeof(DeadzoneVolumeManager))]
    internal static class DeadzoneVolumeManagerPatches
    {
        [HarmonyPatch(nameof(DeadzoneVolumeManager.GetMostDangerousOverlappingVolume))]
        [HarmonyPrefix]
        static bool GetMostDangerousOverlappingVolume(Vector3 position, ref DeadzoneVolume __result)
        {
            // This patch targets the non-generic concrete subclass method, so no
            // shared-generic dispatch concern; runs only for DeadzoneVolumeManager.
            List<DeadzoneVolume> candidates = DeadzoneVolumePatches.Index.GetCandidates(position);
            DeadzoneVolume best = null;
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    DeadzoneVolume v = candidates[i];
                    if (v == null) continue;
                    if ((best == null || v.DeadzoneType > best.DeadzoneType) && v.IsPositionInsideVolume(position))
                    {
                        best = v;
                        if (best.DeadzoneType == EDeadzoneType.FullSuitRadiation)
                            break;
                    }
                }
            }
            __result = best;
            return false;
        }
    }
}
