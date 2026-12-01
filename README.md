# Angry Birds — Android 17 Ports (64-bit / 16 KB / Offline)

Native **64-bit (`arm64-v8a`)**, **16 KB page-size aligned**, **offline & pay-to-win-free** ports and rebalance patches of classic Angry Birds games for modern **Android 15–17** devices (such as Pixel 7 / 8 / 9 / 10 and ARMv9 64-bit-only phones).

---

## Quick Download (Android APK)

Don't know how GitHub works? Just tap a link below on your phone to download the ready-to-install APK:

* **[Download Angry Birds Epic (`3.0.1` — `v1.1`, ~210 MB)](https://github.com/cukierbezsoli/angry-birds-android17-ports/releases/download/epic-v1.1/AngryBirdsEpic-Android17-arm64-v1.1.apk)**
* **[Download Angry Birds Go! (`1.8.7` — `v1.1`, ~332 MB)](https://github.com/cukierbezsoli/angry-birds-android17-ports/releases/download/go-v1.1/AngryBirdsGo-1.8.7-Android17-arm64-v1.1.apk)**

> **How to install:** Tap the downloaded `.apk` file on your Android phone, allow *"Install unknown apps"* if prompted, and open the game. Everything is self-contained (no OBB or extra files needed). You can also browse all versions on the **[Releases page](https://github.com/cukierbezsoli/angry-birds-android17-ports/releases)**.

---

## Supported Games

| Game | Download | Status | Architecture | Page Size | Target SDK | Notes |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **[Angry Birds Epic (`3.0.1`)](epic/README.md)** | **[Download APK](https://github.com/cukierbezsoli/angry-birds-android17-ports/releases/download/epic-v1.1/AngryBirdsEpic-Android17-arm64-v1.1.apk)** | Ready (`v1.1`) | `arm64-v8a` (IL2CPP) | 16 KB aligned | API 36 (tested on Android 17 / API 37) | Full offline mode, no OBB, balanced two-currency progression (Snoutlings + Lucky Coins) |
| **[Angry Birds Go! (`1.8.7`)](go/README.md)** | **[Download APK](https://github.com/cukierbezsoli/angry-birds-android17-ports/releases/download/go-v1.1/AngryBirdsGo-1.8.7-Android17-arm64-v1.1.apk)** | Ready (`v1.1`) | `arm64-v8a` (ZettaBridge / Dynarmic) | 16 KB aligned | API 35 (tested on Android 17 / API 37) | Full offline mode, 60–144 FPS selector (via Toons.TV button), all episodes unlocked, 15 energy, 4x F2P economy, no ads/IAP |

---

## Why This Project Exists

Original mobile releases of classic Angry Birds titles were built as **32-bit (`armeabi-v7a`)** apps targeting legacy Android APIs (e.g. API 27) with external OBB files, 4 KB ELF alignment, and online-only servers / microtransactions that have since been shut down. Modern Android 15–17 devices reject 32-bit binaries outright (`INSTALL_FAILED_NO_MATCHING_ABIS`) and enforce 64-bit + 16 KB page-size compatibility.

This repository hosts the **patches, build automation, and verification scripts** needed to compile clean, self-contained 64-bit Android builds that play comfortably offline without paywalls or excessive grind.

---

## Repository Structure

```text
angry-birds-android17-ports/
├── README.md
├── epic/
│   ├── README.md                  # Detailed changelog, rebalance summary & build guide
│   ├── editor/
│   │   └── BuildAndroid17.cs      # Unity 6.2 headless & menu APK + AssetBundle builder
│   ├── patches/
│   │   ├── OfflineRebalancePatch.cs
│   │   ├── AdServiceLocalImpl.cs
│   │   ├── DIContainerConfig.cs
│   │   ├── DIContainerBalancing.cs
│   │   └── RequirementOperationServiceRealImpl.cs
│   └── scripts/
│       └── verify_android17_apk.sh # Automated ABI / 16 KB / manifest / signature audit
└── go/
    ├── README.md                  # Detailed changelog, FPS pacer, F2P patches & build guide
    └── patches/
        └── patch_libabk.py        # ARM32 binary patcher for Exient XGS libABK.so (v1.8.7)
```

---

## Credits & Acknowledgements

This project builds on the awesome work of open-source developers and the reverse-engineering, preservation, and modding communities:

* **[ZailoxTT/ZettaBridge](https://github.com/ZailoxTT/ZettaBridge)** — ARM32→ARM64 Android translation layer (including community PRs for OpenSL ES audio, `ANativeActivity_finish`, `PluginContext`, and `AAsset_getBuffer` lifecycle) that makes running 32-bit native games like *Angry Birds Go!* on 64-bit-only Android 15–17 devices possible.
* **[MerryMage/dynarmic](https://github.com/MerryMage/dynarmic)** — ARM dynamic recompiler powering ZettaBridge's CPU translation.
* **[LSPosed/AndroidHiddenApiBypass](https://github.com/LSPosed/AndroidHiddenApiBypass)** — hidden API bypass used by the ZettaBridge launcher.
* **Angry Birds Epic 3.0.1 Decomp Contributors & Angry Birds Epic Central Community** — for the Unity 6 `3.0.1` decompilation project and foundational offline patches (`LocalAssets`, `AssetsServiceLocalImpl`, `AdServiceLocalImpl`, `LockToScreenSize`, `BuildAssetBundles`).
* **Angry Birds Go! Nitro community** — inspiration behind the 60 FPS unlock, increased energy cap, and fair offline F2P balance.
* **[jooapa/Angry_Birds_Decompilation](https://github.com/jooapa/Angry_Birds_Decompilation)** — classic Angry Birds reverse-engineering and decompilation reference.
* **[AssetRipper](https://github.com/AssetRipper/AssetRipper)** — Unity asset extraction and `AssetRipperPatches` tooling.
* **[morluto/rea](https://github.com/morluto/rea)** (*Reverse Engineer Anything*) — reverse-engineering analysis toolkit used during APK/binary investigation.
* **[Apktool](https://github.com/iBotPeaches/Apktool)** & **[JADX](https://github.com/skylot/jadx)** — Android APK resource & DEX inspection tools.
* **Rovio Entertainment, Chimera Entertainment & Exient** — original creators of *Angry Birds Epic* and *Angry Birds Go!*.

---

## Bug Reports & Feedback

Found a bug, crash, or compatibility issue on your device? Please open an issue on **[GitHub Issues](https://github.com/cukierbezsoli/angry-birds-android17-ports/issues)** and include your device model, Android version, and the steps to reproduce it (a `logcat` excerpt is also very helpful).

---

## Disclaimer

This is an unofficial fan preservation & compatibility project. *Angry Birds* and all related assets and trademarks belong to Rovio Entertainment / SEGA. No proprietary game assets are distributed in the Git repository.
