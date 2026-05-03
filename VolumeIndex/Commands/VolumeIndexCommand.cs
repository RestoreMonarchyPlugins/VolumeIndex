using RestoreMonarchy.VolumeIndex.Indexing;
using RestoreMonarchy.VolumeIndex.Patches;
using Rocket.API;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.Framework.Devkit;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace RestoreMonarchy.VolumeIndex.Commands
{
    public class VolumeIndexCommand : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Both;
        public string Name => "volumeindex";
        public string Help => "Stats and verification for VolumeIndex spatial buckets";
        public string Syntax => "[stats|verify|bench]";
        public List<string> Aliases => new() { "vidx" };
        public List<string> Permissions => new() { "volumeindex.admin" };

        public void Execute(IRocketPlayer caller, string[] args)
        {
            string sub = args.Length > 0 ? args[0].ToLowerInvariant() : "stats";

            switch (sub)
            {
                case "stats":
                    PrintStats(caller);
                    break;
                case "verify":
                    Verify(caller, args.Length > 1 && int.TryParse(args[1], out int n) ? n : 1000);
                    break;
                case "bench":
                    Bench(caller, args.Length > 1 && int.TryParse(args[1], out int b) ? b : 10000);
                    break;
                default:
                    Send(caller, "Usage: /volumeindex [stats|verify <n>|bench <n>]");
                    break;
            }
        }

        private static void PrintStats(IRocketPlayer caller)
        {
            ReportStats(caller, "Ambiance", AmbianceVolumePatches.Index);
            ReportStats(caller, "Deadzone", DeadzoneVolumePatches.Index);
            ReportStats(caller, "HordePurchase", HordePurchaseVolumePatches.Index);
            ReportStats(caller, "UndergroundWhitelist", UndergroundWhitelistVolumePatches.Index);
            ReportStats(caller, "Safezone", SafezoneVolumePatches.Index);
            ReportStats(caller, "Oxygen", OxygenVolumePatches.Index);
        }

        private static void ReportStats<TV, TM>(IRocketPlayer caller, string label, VolumeRegionIndex<TV, TM> idx)
            where TV : LevelVolume<TV, TM>
            where TM : VolumeManager<TV, TM>
        {
            idx.GetStats(out int max, out int total, out int cells);
            float avg = cells > 0 ? (float)total / cells : 0f;
            Send(caller, $"[{label}] volumes={idx.VolumeCount} cells_used={cells} max_bucket={max} avg_bucket={avg:F1} total_bucket_entries={total}");
        }

        private static void Verify(IRocketPlayer caller, int sampleCount)
        {
            int totalChecked = 0;
            int mismatches = 0;
            mismatches += VerifyType(AmbianceVolumePatches.Index,
                VolumeManager<AmbianceVolume, AmbianceVolumeManager>.Get(),
                sampleCount, ref totalChecked);
            mismatches += VerifyType(DeadzoneVolumePatches.Index,
                VolumeManager<DeadzoneVolume, DeadzoneVolumeManager>.Get(),
                sampleCount, ref totalChecked);
            mismatches += VerifyType(HordePurchaseVolumePatches.Index,
                VolumeManager<HordePurchaseVolume, HordePurchaseVolumeManager>.Get(),
                sampleCount, ref totalChecked);
            mismatches += VerifyType(UndergroundWhitelistVolumePatches.Index,
                VolumeManager<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager>.Get(),
                sampleCount, ref totalChecked);
            mismatches += VerifyType(SafezoneVolumePatches.Index,
                VolumeManager<SafezoneVolume, SafezoneVolumeManager>.Get(),
                sampleCount, ref totalChecked);
            mismatches += VerifyType(OxygenVolumePatches.Index,
                VolumeManager<OxygenVolume, OxygenVolumeManager>.Get(),
                sampleCount, ref totalChecked);
            Send(caller, $"Verify: {mismatches} mismatches across {totalChecked} samples (6 types x {sampleCount})");
        }

        private static int VerifyType<TV, TM>(VolumeRegionIndex<TV, TM> idx, TM mgr, int sampleCount, ref int totalChecked)
            where TV : LevelVolume<TV, TM>
            where TM : VolumeManager<TV, TM>
        {
            if (mgr == null) return 0;
            int mismatch = 0;
            System.Random rng = new System.Random(42);
            var allVolumes = mgr.GetAllVolumes();
            for (int i = 0; i < sampleCount; i++)
            {
                Vector3 p = new Vector3(
                    (float)(rng.NextDouble() * 8192.0 - 4096.0),
                    (float)(rng.NextDouble() * 1024.0 - 256.0),
                    (float)(rng.NextDouble() * 8192.0 - 4096.0));

                // Linear ground-truth: scan engine's allVolumes
                TV truth = null;
                for (int j = 0; j < allVolumes.Count; j++)
                {
                    if (allVolumes[j].IsPositionInsideVolume(p))
                    {
                        truth = allVolumes[j];
                        break;
                    }
                }

                // Index lookup
                TV indexed = null;
                List<TV> candidates = idx.GetCandidates(p);
                if (candidates != null)
                {
                    for (int j = 0; j < candidates.Count; j++)
                    {
                        if (candidates[j] != null && candidates[j].IsPositionInsideVolume(p))
                        {
                            indexed = candidates[j];
                            break;
                        }
                    }
                }

                // Both must match (either both null, or both same volume).
                // Note: linear may pick a different volume than index if multiple overlap and
                // scan order differs. We accept either-of-overlapping as correct: just check
                // that "found something" matches, and that the indexed result is actually inside.
                bool truthHas = truth != null;
                bool indexedHas = indexed != null;
                if (truthHas != indexedHas)
                    mismatch++;
                else if (indexedHas && !indexed.IsPositionInsideVolume(p))
                    mismatch++;

                totalChecked++;
            }
            return mismatch;
        }

        private static void Bench(IRocketPlayer caller, int iterations)
        {
            BenchOne(caller, "Ambiance",
                AmbianceVolumePatches.Index,
                VolumeManager<AmbianceVolume, AmbianceVolumeManager>.Get(),
                iterations);
            BenchOne(caller, "Deadzone",
                DeadzoneVolumePatches.Index,
                VolumeManager<DeadzoneVolume, DeadzoneVolumeManager>.Get(),
                iterations);
            BenchOne(caller, "UndergroundWhitelist",
                UndergroundWhitelistVolumePatches.Index,
                VolumeManager<UndergroundWhitelistVolume, UndergroundWhitelistVolumeManager>.Get(),
                iterations);
            BenchOne(caller, "Safezone",
                SafezoneVolumePatches.Index,
                VolumeManager<SafezoneVolume, SafezoneVolumeManager>.Get(),
                iterations);
            BenchOne(caller, "Oxygen",
                OxygenVolumePatches.Index,
                VolumeManager<OxygenVolume, OxygenVolumeManager>.Get(),
                iterations);
        }

        private static void BenchOne<TV, TM>(IRocketPlayer caller, string label,
            VolumeRegionIndex<TV, TM> idx, TM mgr, int iterations)
            where TV : LevelVolume<TV, TM>
            where TM : VolumeManager<TV, TM>
        {
            if (mgr == null) return;
            var all = mgr.GetAllVolumes();
            System.Random rng = new System.Random(42);

            // Pre-generate points so RNG isn't part of timing
            Vector3[] pts = new Vector3[iterations];
            for (int i = 0; i < iterations; i++)
            {
                pts[i] = new Vector3(
                    (float)(rng.NextDouble() * 8192.0 - 4096.0),
                    (float)(rng.NextDouble() * 1024.0 - 256.0),
                    (float)(rng.NextDouble() * 8192.0 - 4096.0));
            }

            // Warm up
            for (int i = 0; i < 100 && i < iterations; i++)
            {
                _ = LinearScan<TV, TM>(all, pts[i]);
                _ = IndexScan<TV, TM>(idx, pts[i]);
            }

            Stopwatch sw = Stopwatch.StartNew();
            for (int i = 0; i < iterations; i++) LinearScan<TV, TM>(all, pts[i]);
            sw.Stop();
            long linearMs = sw.ElapsedMilliseconds;
            long linearTicks = sw.ElapsedTicks;

            sw.Restart();
            for (int i = 0; i < iterations; i++) IndexScan<TV, TM>(idx, pts[i]);
            sw.Stop();
            long indexMs = sw.ElapsedMilliseconds;
            long indexTicks = sw.ElapsedTicks;

            float speedup = indexTicks > 0 ? (float)linearTicks / indexTicks : 0f;
            Send(caller, $"[{label}] linear={linearMs}ms index={indexMs}ms speedup={speedup:F1}x ({iterations} queries, {idx.VolumeCount} volumes)");
        }

        private static TV LinearScan<TV, TM>(IReadOnlyList<TV> all, Vector3 p)
            where TV : LevelVolume<TV, TM>
            where TM : VolumeManager<TV, TM>
        {
            for (int j = 0; j < all.Count; j++)
                if (all[j].IsPositionInsideVolume(p))
                    return all[j];
            return null;
        }

        private static TV IndexScan<TV, TM>(VolumeRegionIndex<TV, TM> idx, Vector3 p)
            where TV : LevelVolume<TV, TM>
            where TM : VolumeManager<TV, TM>
        {
            var candidates = idx.GetCandidates(p);
            if (candidates == null) return null;
            for (int j = 0; j < candidates.Count; j++)
                if (candidates[j] != null && candidates[j].IsPositionInsideVolume(p))
                    return candidates[j];
            return null;
        }

        private static void Send(IRocketPlayer caller, string msg)
        {
            if (caller is UnturnedPlayer up)
                UnturnedChat.Say(up, msg, Color.cyan);
            else
                Rocket.Core.Logging.Logger.Log(msg);
        }
    }
}
