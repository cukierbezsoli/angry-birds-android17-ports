# Angry Birds — Android 17 Ports (64-bit / 16 KB / Offline)

Native **64-bit (`arm64-v8a`)**, **16 KB page-size aligned**, **offline & pay-to-win-free** ports and rebalance patches of classic Angry Birds games for modern **Android 15–17** devices (such as Pixel 7 / 8 / 9 / 10 and ARMv9 64-bit-only phones).

---

## Supported Games

| Game | Status | Architecture | Page Size | Target SDK | Notes |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **[Angry Birds Epic (`3.0.1`)](epic/README.md)** | Ready (`v1.0`) | `arm64-v8a` (IL2CPP) | 16 KB aligned | API 36 (tested on Android 17 / API 37) | Full offline mode, no OBB, P2W removed & progression rebalanced |
| **[Angry Birds Go! (`1.8.7`)](go/README.md)** | Ready (`v1.0`) | `arm64-v8a` (ZettaBridge / Dynarmic) | 16 KB aligned | API 35 (tested on Android 17 / API 37) | Full offline mode, 60–144 FPS selector (via Toons.TV button), 15 energy, 4x F2P economy, no ads/IAP |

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

## Disclaimer

This is an unofficial fan preservation & compatibility project. *Angry Birds* and all related assets and trademarks belong to Rovio Entertainment / SEGA. No proprietary game assets are distributed in the Git repository.
