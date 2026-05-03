using HarmonyLib;
using RestoreMonarchy.VolumeIndex.Patches;
using Rocket.Core.Logging;
using Rocket.Core.Plugins;
using SDG.Framework.Devkit;
using SDG.Unturned;
using System;

namespace RestoreMonarchy.VolumeIndex
{
    public class VolumeIndexPlugin : RocketPlugin
    {
        public static VolumeIndexPlugin Instance { get; private set; }

        private const string HarmonyId = "com.restoremonarchy.volumeindex";
        private Harmony harmony;

        protected override void Load()
        {
            Instance = this;
            harmony = new Harmony(HarmonyId);
            harmony.PatchAll(Assembly);

            // Volumes added before patches went live (plugin reload after level load).
            // Re-prime each index from the manager's current volume list.
            if (Level.isLoaded)
            {
                PrimeIndexes();
            }
            else
            {
                Level.onLevelLoaded += OnLevelLoaded;
            }

            Logger.Log($"{Name} {Assembly.GetName().Version} loaded.", ConsoleColor.Yellow);
        }

        protected override void Unload()
        {
            Level.onLevelLoaded -= OnLevelLoaded;

            harmony?.UnpatchAll(HarmonyId);
            harmony = null;

            AmbianceVolumePatches.Index.Clear();
            DeadzoneVolumePatches.Index.Clear();
            HordePurchaseVolumePatches.Index.Clear();
            UndergroundWhitelistVolumePatches.Index.Clear();
            SafezoneVolumePatches.Index.Clear();
            OxygenVolumePatches.Index.Clear();

            Instance = null;
            Logger.Log($"{Name} unloaded.", ConsoleColor.Yellow);
        }

        private void OnLevelLoaded(int level)
        {
            PrimeIndexes();
        }

        private void PrimeIndexes()
        {
            AmbianceVolumePatches.Index.Clear();
            DeadzoneVolumePatches.Index.Clear();
            HordePurchaseVolumePatches.Index.Clear();
            UndergroundWhitelistVolumePatches.Index.Clear();
            SafezoneVolumePatches.Index.Clear();
            OxygenVolumePatches.Index.Clear();

            var ambianceMgr = VolumeManager<AmbianceVolume, AmbianceVolumeManager>.Get();
            if (ambianceMgr != null)
            {
                foreach (var v in ambianceMgr.GetAllVolumes())
                    AmbianceVolumePatches.Index.Add(v);
            }

            var deadzoneMgr = VolumeManager<DeadzoneVolume, DeadzoneVolumeManager>.Get();
            if (deadzoneMgr != null)
            {
                foreach (var v in deadzoneMgr.GetAllVolumes())
                    DeadzoneVolumePatches.Index.Add(v);
            }

            var hordeMgr = VolumeManager<HordePurchaseVolume, HordePurchaseVolumeManager>.Get();
            if (hordeMgr != null)
            {
                foreach (var v in hordeMgr.GetAllVolumes())
                    HordePurchaseVolumePatches.Index.Add(v);
            }

            var undergroundMgr = VolumeManager<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager>.Get();
            if (undergroundMgr != null)
            {
                foreach (var v in undergroundMgr.GetAllVolumes())
                    UndergroundWhitelistVolumePatches.Index.Add(v);
            }

            var safezoneMgr = VolumeManager<SafezoneVolume, SafezoneVolumeManager>.Get();
            if (safezoneMgr != null)
            {
                foreach (var v in safezoneMgr.GetAllVolumes())
                    SafezoneVolumePatches.Index.Add(v);
            }

            var oxygenMgr = VolumeManager<OxygenVolume, OxygenVolumeManager>.Get();
            if (oxygenMgr != null)
            {
                foreach (var v in oxygenMgr.GetAllVolumes())
                    OxygenVolumePatches.Index.Add(v);
            }

            Logger.Log($"VolumeIndex primed: " +
                       $"Ambiance={AmbianceVolumePatches.Index.VolumeCount}, " +
                       $"Deadzone={DeadzoneVolumePatches.Index.VolumeCount}, " +
                       $"HordePurchase={HordePurchaseVolumePatches.Index.VolumeCount}, " +
                       $"UndergroundWhitelist={UndergroundWhitelistVolumePatches.Index.VolumeCount}, " +
                       $"Safezone={SafezoneVolumePatches.Index.VolumeCount}, " +
                       $"Oxygen={OxygenVolumePatches.Index.VolumeCount}");
        }
    }
}
