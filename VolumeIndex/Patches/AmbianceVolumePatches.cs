using HarmonyLib;
using RestoreMonarchy.VolumeIndex.Indexing;
using SDG.Framework.Devkit;
using SDG.Unturned;
using System.Collections.Generic;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Patches
{
    [HarmonyPatch(typeof(VolumeManager<AmbianceVolume, AmbianceVolumeManager>))]
    internal static class AmbianceVolumePatches
    {
        internal static readonly VolumeRegionIndex<AmbianceVolume, AmbianceVolumeManager> Index = new();

        // Mono shares the JIT body of generic methods between closed types when type args
        // are reference types, so this postfix can be invoked with the wrong volume type.
        // The `is` check filters those out.

        [HarmonyPatch(nameof(VolumeManager<AmbianceVolume, AmbianceVolumeManager>.AddVolume))]
        [HarmonyPostfix]
        static void OnAddVolume(object volume)
        {
            if (volume is AmbianceVolume av) Index.Add(av);
        }

        [HarmonyPatch(nameof(VolumeManager<AmbianceVolume, AmbianceVolumeManager>.RemoveVolume))]
        [HarmonyPostfix]
        static void OnRemoveVolume(object volume)
        {
            if (volume is AmbianceVolume av) Index.Remove(av);
        }

        [HarmonyPatch(nameof(VolumeManager<AmbianceVolume, AmbianceVolumeManager>.GetFirstOverlappingVolume))]
        [HarmonyPrefix]
        static bool GetFirstOverlappingVolume(object __instance, Vector3 position, ref AmbianceVolume __result)
        {
            if (!(__instance is AmbianceVolumeManager)) return true; // let original run for other closed generics

            List<AmbianceVolume> candidates = Index.GetCandidates(position);
            if (candidates != null)
            {
                for (int i = 0; i < candidates.Count; i++)
                {
                    AmbianceVolume v = candidates[i];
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
