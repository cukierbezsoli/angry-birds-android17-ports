# Angry Birds Epic — Android 17 Port & Offline Rebalance (`v1.1`)

Tested on **Google Pixel 7** and **Google Pixel 9 Pro** running **Android 17 (API 37, `arm64-v8a`-only)**.

---

## Technical Changes (Android 15–17 Compatibility)

* **Engine:** Built with **Unity `6000.2.7f2`** (IL2CPP)
* **Architecture:** Native **`arm64-v8a`** only (no legacy 32-bit `armeabi-v7a`)
* **Memory Alignment:** All native libraries (`libil2cpp.so`, `libunity.so`, `libmain.so`) verified **16 KB page-size aligned** (`ELF LOAD Align >= 0x4000`)
* **SDK Levels:** `minSdkVersion = 24`, `targetSdkVersion = 36`, `versionCode = 2` (clean in-place upgrade over `v1.0` without losing save data!)
* **No OBB / Scoped Storage issues:** All 27 Android-compiled `.assetbundle` files are packed inside `StreamingAssets/local/`
* **Legacy Native Plugins Removed:** Disabled obsolete Google Play Games (`0.9.50`) manifest plugin and guarded missing `libchimera.so` (`PlayDoom`) P/Invoke calls

---

## Fair Two-Currency Offline Rebalance (`v1.1` — `OfflineRebalancePatch.cs`)

Designed to feel like a **complete, rewarding single-player RPG** — zero IAP paywalls and zero multi-month grind, while keeping **both currencies (Snoutlings & Lucky Coins)** genuinely meaningful and preserving game challenge.

### 1. Snoutlings (Silver Coins — Everyday Progression)
* **Enemy defeat gold:** kept at **vanilla values** (no inflated 350-coin normal enemy drops!)
* **Chests & battle/dungeon wheels:** gentle **`1.25x`** boost
* **Used for:** standard trainer classes (`100–2,000`), all weapon/offhand/potion crafting recipes, single-class & single-bird Dojo training (`100 / 250`), crafting, and Enchanting

### 2. Lucky Coins (Golden Coins — Earnable Premium Progression)
**Steady offline income (~1,000–1,600+ LC over a normal playthrough):**
* **Level-ups (Lv 1–100):** `5 LC` per level (was `3 LC`) → **495 LC** total
* **Daily Golden Pig (restored!):** respawns every **2 hours** (was set to `10 years` in 3.0.1 sunset) and grants **`8 LC`** (was `1 LC`); Golden Pig Boss grants **`15 LC`**
* **Chronicle Cave Boss Chests (23 bosses):** each guarantees **`10 LC` + `5 Shards` + `3 Friendship Essence`**
* **World Map & Castle Chests:** `1.5x` Lucky Coins
* **Daily Dungeon Wheels:** 3 of the 8 wheel slices replaced with **Lucky Coins (`4` normal / `7` hard)**, **Shards (`3` / `5`)**, and **Friendship Essence (`2` / `4`)**
* **Monthly Calendar:** native `65 LC` per month (`Day 7/14/21/28`) + Shards, Essence, Mastery, and Chests

**Fair Lucky Coin prices:**
* **All 10 Premium Bird Classes:** `40 LC` (Paladin, Bard, Skulkers — was `130 LC`) and `65 LC` (Stone Guard, Thunderbird, Illusionist, Witch, Sea Dog, Frost Savage, Treasure Hunters — was `260 LC`)
* **All 30 Elite Class Upgrades (+10% HP / +10% ATK):** unlocked in the shop (`HideUnlessOnSale = false`, including the 20 previously hidden ones) at **`25 LC`** (was `90 LC`)
* **Permanent Camp Upgrades:** Golden Chili **`45 LC`** (was `125`), Golden Anvil & Cauldron **`40 LC`** (was `125`), Diamond Anvil & Cauldron **`120 LC`** (was `700`)
* **Golden Pig Machine (Gacha):** **`2 LC`** (1x, was `3–5`) / **`15 LC`** (10x, was `27–45`); Set Item chance **`12%`** (**`25%`** during Rainbow Riot, was `2–3%`); Rainbow Bar fills in **10 rolls** (was `50`); free roll every **6 hours**
* **Mighty Eagle's Dojo (All-Birds offer):** **`12 LC`** (was `75 LC`) for **`2,500 Mastery XP`** across all classes
* **Convenience & Emergency:** Revive single bird **`2 LC`** / team **`4 LC`**, Mighty Eagle **`5 LC`**, Chest reroll **`2–15 LC`**, Shards bundles **`5 LC` (10x) / `20 LC` (50x)**, Friendship Essence **`1 LC` (1x) / `5 LC` (10x) / `15 LC` (40x)**, Friendship Gates **`2 LC` per slot** (`10 LC` per gate)

### 3. Progression Curves, Caves & Timers
* **Chronicle Caves (1–26):** all 464 three-bird battles allow **3 own birds** (`UsableFriendBirdsCount = 0`)
* **Daily Dungeons:** all 7 dungeons open **every day of the week** with a **30-minute cooldown** (was 24h + weekday-locked)
* **Mighty Eagle's Dojo:** refreshes every **30 minutes** (was 3h), **2x–2.5x Mastery XP** per offer
* **Class Mastery (Ranks 1–100):** required XP reduced by **60%** (`0.40x`) — steady, rewarding pace without hitting max rank overnight
* **Player Level (1–100):** required XP reduced by **20%** (`0.80x`)
* **Enchanting (0–10):** Snoutling & Shard costs reduced by **35%** (`0.65x`), LC skip reduced to `2–25 LC`
* **Map Resource Nodes:** respawn every **2 hours** (was 20h), **15 resources** per node (was 10)
* **Rewarded Ad Buttons (`AdServiceLocalImpl`):** balanced non-spam cooldowns — **15 min** general/battle, **4h** Gacha video roll, **5 min** Friendship Gate

---

## How to Build from a `3.0.1` Unity `6000.2.7f2` Project

1. Copy the files from `epic/patches/` into your Unity project:
   * `OfflineRebalancePatch.cs` → `Assets/Scripts/Patch/OfflineRebalancePatch.cs`
   * `AdServiceLocalImpl.cs` → `Assets/Scripts/Patch/AdServiceLocalImpl.cs`
   * `DIContainerConfig.cs` → `Assets/Scripts/Assembly-CSharp/DIContainerConfig.cs`
   * `DIContainerBalancing.cs` → `Assets/Scripts/Assembly-CSharp/DIContainerBalancing.cs`
   * `RequirementOperationServiceRealImpl.cs` → `Assets/Scripts/Assembly-CSharp/ABH/Services/Logic/RequirementOperationServiceRealImpl.cs`
2. Copy `epic/editor/BuildAndroid17.cs` → `Assets/Editor/BuildAndroid17.cs`.
3. Disable `Assets/GooglePlayGames/Plugins/Android/GooglePlayGamesManifest.plugin` for Android in Inspector (`.meta`).
4. Build via Unity menu **`Build → Build Android 17 (ARM64) APK`** or via CLI:
   ```bash
   Unity -batchmode -nographics -quit \
     -projectPath /path/to/3.0.1Decomp \
     -buildTarget Android \
     -executeMethod BuildAndroid17.BuildCLI \
     -outputApk Builds/AngryBirdsEpic-Android17-arm64-v1.1.apk
   ```
5. Verify binary compatibility & install via ADB:
   ```bash
   ./epic/scripts/verify_android17_apk.sh Builds/AngryBirdsEpic-Android17-arm64-v1.1.apk --install
   ```

---

## Credits & Acknowledgments

* **Angry Birds Epic 3.0.1 Decomp Contributors & Angry Birds Epic Central Community** — base Unity 6 `3.0.1` decompilation project and offline asset/ad/widescreen scaffolding (`LocalAssets.cs`, `AssetsServiceLocalImpl.cs`, `AdServiceLocalImpl.cs`, `LockToScreenSize.cs`, `BuildAssetBundles.cs`).
* **[AssetRipper](https://github.com/AssetRipper/AssetRipper)** — Unity project extraction and `AudioMixerPostprocessor` (`AssetRipperPatches`).
* **[morluto/rea](https://github.com/morluto/rea)** — reverse-engineering analysis toolkit used while auditing the original `3.0.27463.4821` APK.
* **[Apktool](https://github.com/iBotPeaches/Apktool)** & **[JADX](https://github.com/skylot/jadx)** — manifest and DEX analysis.
* **Rovio Entertainment & Chimera Entertainment** — original developers of *Angry Birds Epic*.
