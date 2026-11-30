# Angry Birds Epic — Android 17 Port & Offline Rebalance (`v1.0`)

Tested on **Google Pixel 7** and **Google Pixel 9 Pro** running **Android 17 (API 37, `arm64-v8a`-only)**.

> **[Download AngryBirdsEpic-Android17-arm64-v1.0.apk (~209 MB)](https://github.com/cukierbezsoli/angry-birds-android17-ports/releases/download/epic-v1.0/AngryBirdsEpic-Android17-arm64-v1.0.apk)** — tap to download and install directly on Android 7–17 (no OBB needed).

---

## Technical Changes (Android 15–17 Compatibility)

* **Engine:** Built with **Unity `6000.2.7f2`** (IL2CPP)
* **Architecture:** Native **`arm64-v8a`** only (no legacy 32-bit `armeabi-v7a`)
* **Memory Alignment:** All native libraries (`libil2cpp.so`, `libunity.so`, `libmain.so`) verified **16 KB page-size aligned** (`ELF LOAD Align >= 0x4000`)
* **SDK Levels:** `minSdkVersion = 24`, `targetSdkVersion = 36` (installs cleanly on Android 17 without `--bypass-low-target-sdk-block`)
* **No OBB / Scoped Storage issues:** All 27 Android-compiled `.assetbundle` files are packed inside `StreamingAssets/local/`
* **Legacy Native Plugins Removed:** Disabled obsolete Google Play Games (`0.9.50`) manifest plugin and guarded missing `libchimera.so` (`PlayDoom`) P/Invoke calls
* **In-place Updates:** Installing newer builds signed with the same keystore preserves existing save data

---

## Offline & Fair Progression Rebalance (`OfflineRebalancePatch.cs`)

All pay-to-win walls, broken online dependencies, and multi-month grind bottlenecks have been rebalanced for comfortable single-player offline play:

### Economy & Shops
* **All 10 premium bird classes** (Paladin, Bard, Skulkers, Stone Guard, Thunderbird, Illusionist, Witch, Sea Dog, Frost Savage, Treasure Hunters): converted from Lucky Coins to **Snoutlings (`1,200–2,000`)**
* **All 30 Elite Class upgrades** (+10% HP / +10% ATK): unlocked in the shop (`HideUnlessOnSale = false`, including the 20 previously hidden ones) and priced at **`1,500` Snoutlings**
* **Permanent Camp Upgrades:** Golden Chili (`1,500`), Golden Anvil & Cauldron (`1,200`), Diamond Anvil & Cauldron (`3,500`) — all in Snoutlings
* **Shards & Friendship Essence:** Buyable with Snoutlings (`250` for 10 Shards, `1,000` for 50 Shards; `25` per Essence, `200` for 10, `600` for 40), plus added as drops to **Dungeon & Chronicle Cave Boss wheels**
* **Battle & Wheel Snoutlings:** `2.5x` multiplier
* **Daily Golden Pig fixed:** Respawn timer restored from `10 years` (`316,224,000s` sunset value) to **30 minutes**, with `5x` Lucky Coin reward
* **Revives, Mighty Eagle, Chest Rerolls & Premium Potions:** Converted from Lucky Coins to affordable Snoutling costs

### Golden Pig Machine (Gacha)
* Roll cost changed to **`150` Snoutlings** (1x) / **`1,200` Snoutlings** (10x)
* Set Item drop rate increased from `2–3%` to **`15%`** (**`30%`** during Rainbow Riot)
* Rainbow Bar fills in **10 rolls** (instead of 50) for a guaranteed Set Item
* Free roll cooldown reduced from 24h to **1 hour**

### Chronicle Caves, Friendship Gates & Timers
* **Chronicle Caves (1–26):** All 464 three-bird battles switched from `2 own + 1 friend` to **3 own birds** (`UsableFriendBirdsCount = 0`)
* **Friendship Gates:** Unlockable with **`50` Snoutlings per slot** (`250` per gate) or instant ad-reward clicks
* **Daily Dungeons:** All 7 dungeons open **every day of the week** with **0s cooldown**
* **Mighty Eagle's Dojo:** Refreshes every **5 minutes** (instead of 3h), **3x Mastery XP** per offer, all offers purchasable with Snoutlings
* **Map Resource Nodes:** Respawn every **30 minutes** (instead of 20h), **25 resources** per node (instead of 10)
* **Rewarded Ad Buttons (`AdServiceLocalImpl`):** Instant reward with **5s cooldown**

### Progression Curves
* **Class Mastery (Ranks 1–100):** Required XP reduced by **75%** (`0.25x`)
* **Player Level (1–100):** Required XP reduced by **35%** (`0.65x`)
* **Enchanting (0–10):** Snoutling and Shard costs reduced by **50%**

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
     -outputApk Builds/AngryBirdsEpic-Android17-arm64-v1.0.apk
   ```
5. Verify binary compatibility & install via ADB:
   ```bash
   ./epic/scripts/verify_android17_apk.sh Builds/AngryBirdsEpic-Android17-arm64-v1.0.apk --install
   ```

---

## Credits & Acknowledgments

* **Angry Birds Epic 3.0.1 Decomp Contributors & Angry Birds Epic Central Community** — base Unity 6 `3.0.1` decompilation project and offline asset/ad/widescreen scaffolding (`LocalAssets.cs`, `AssetsServiceLocalImpl.cs`, `AdServiceLocalImpl.cs`, `LockToScreenSize.cs`, `BuildAssetBundles.cs`).
* **[AssetRipper](https://github.com/AssetRipper/AssetRipper)** — Unity project extraction and `AudioMixerPostprocessor` (`AssetRipperPatches`).
* **[morluto/rea](https://github.com/morluto/rea)** — reverse-engineering analysis toolkit used while auditing the original `3.0.27463.4821` APK.
* **[Apktool](https://github.com/iBotPeaches/Apktool)** & **[JADX](https://github.com/skylot/jadx)** — manifest and DEX analysis.
* **Rovio Entertainment & Chimera Entertainment** — original developers of *Angry Birds Epic*.
