# VolumeIndex

> ## :warning: Deprecated - no longer needed
>
> **As of Unturned 3.26.3.0 (April 30, 2026) and refined in 3.26.3.1 (May 4, 2026), the engine itself ships a regional spatial index for volumes that does exactly what this plugin did - faster, more correctly, and with native support for runtime-added volumes.**
>
> Vanilla `VolumeManager<T>` now has:
> - `regionalVolumes` (built-in `RegionList<T>` spatial index)
> - `benefitsFromStaticVolumes = true` opt-in already enabled for every type this plugin patched (Ambiance, Deadzone, HordePurchase, Oxygen, Safezone, UndergroundWhitelist) plus a few more (KillVolume, PlayerClip, NoStructures, WaterVolume)
> - `InitStaticVolumes()` builds the index on level load
> - `GetOverlapTestVolumes(position)` returns only volumes in the region at that position
> - A separate `dynamicVolumes` list for volumes added at runtime - which this plugin did not handle
>
> **On Unturned >= 3.26.3.0 this plugin is at best redundant, and at worst harmful**: its Harmony prefixes redirect lookups through its own index and bypass vanilla's dynamic-volume path, so safezones / deadzones / etc. created at runtime can be missed.
>
> **Uninstall VolumeIndex.** This repository is archived; no further releases will be published.
>
> Credit: SmartlyDressedGames added the native fix in their May 2026 updates, resolving the issue originally diagnosed in [Unturned-3.x-Community#5464](https://github.com/SmartlyDressedGames/Unturned-3.x-Community/issues/5464).

---

Spatial index for Unturned's `VolumeManager` lookups. Replaces the engine's linear scans with region-bucketed lookups, eliminating per-tick volume scan cost on large maps.

## Why (historical)
Vanilla `VolumeManager.GetFirstOverlappingVolume` iterated every volume of a given type on every call. `PlayerMovement.updateRegionAndBound`, `CharacterControllerExtension.CheckedMove`, and `PlayerLife.simulate` called into this per player per tick, so server CPU scaled with `players × volumes × tick_rate`. On California 2 (321 AmbianceVolumes, 212 UndergroundWhitelistVolumes) this dominated the server frame at high player counts.

This plugin Harmony-patched the affected `VolumeManager` methods to query a 64×64 region grid instead. Same results, dictionary-lookup speed.

## Credits
- **RBMKBlaze** for diagnosing the volume-scan hot path and posting the original Harmony band-aid fix that pointed straight at the problem. See [Unturned-3.x-Community#5464](https://github.com/SmartlyDressedGames/Unturned-3.x-Community/issues/5464).
- **SmartlyDressedGames** for shipping a proper native fix in Unturned 3.26.3.0 / 3.26.3.1.

## Benchmarks (pre-native-fix)
Real numbers from California 2 (`/volumeindex bench 100000`):

| Volume type | Volumes | Linear | Indexed | Speedup |
|---|---:|---:|---:|---:|
| Ambiance | 321 | 4821 ms | 19 ms | **252×** |
| UndergroundWhitelist | 212 | 2844 ms | 4 ms | **601×** |
| Safezone | 38 | 678 ms | 3 ms | **204×** |
| Deadzone | 26 | 527 ms | 3 ms | **134×** |
| Oxygen | 23 | 504 ms | 8 ms | **60×** |

`/volumeindex verify 30000` reported 0 mismatches across all 6 types.
