# Angry Birds Go! (`1.8.7`) — Android 17 Port & F2P Rebalance (`v1.1`)

Tested on **Google Pixel 9 Pro** running **Android 17 (API 37, `arm64-v8a`-only, 16 KB page size)**.

> **[Download AngryBirdsGo-1.8.7-Android17-arm64-v1.1.apk (~332 MB)](https://github.com/cukierbezsoli/angry-birds-android17-ports/releases/download/go-v1.1/AngryBirdsGo-1.8.7-Android17-arm64-v1.1.apk)** — tap to download and install directly on Android 8–17 (no OBB needed).

---

## Technical Changes (Android 15–17 Compatibility)

* **Engine:** Original native C++ **Exient XGS** engine (`libABK.so` v1.8.7) running inside a self-contained **64-bit (`arm64-v8a`)** standalone launcher powered by **[ZettaBridge](https://github.com/ZailoxTT/ZettaBridge)** (Dynarmic ARM32→ARM64 JIT + EGL/GLES2 + OpenSL ES 1.0.1 over Android `AudioTrack`/`MediaPlayer`)
* **Architecture & Memory Alignment:** Native **`arm64-v8a`** only; all host libraries (`libzbridge.so`, `libzbproxy.so`) compiled with `-Wl,-z,max-page-size=16384` and verified **16 KB ELF + ZIP aligned** (`zipalign -c -P 16 4`)
* **SDK Levels:** `minSdkVersion = 26`, `targetSdkVersion = 35` (installs cleanly on Android 8–17 without workarounds)
* **Self-Contained Single APK (No OBB / No External Data):** All 901 additional episode, track, character animation, and audio assets are merged directly into the bundled APK; first launch automatically prepares the game in internal storage (subsequent launches jump straight into the game)
* **Runtime Stability Fixes:**
  * Fixed multi-threaded `HostAssets` buffer cache race condition (eliminated Android 17 bionic `Scudo` allocator crashes)
  * Fixed OpenSL ES `mixer_main` / `player_destroy` deadlocks (unlinked `MediaPlayer` `busy` leak & AB-BA callback mutex lock that caused random freezes near the finish line / when power-up sounds ended)
  * Fixed `ALooper` null-callback FD registration in ZettaBridge so `NativeActivity` input & window events deliver reliably
  * Forced `sensorLandscape` on the guest activity stub to prevent cropped viewports when launched from portrait
  * Guarded legacy 2015 SDK background exceptions (GCM `PendingIntent`, AdX `org.apache.http`, Play Services) in `MainLooperGuard`

---

## Built-in FPS & Refresh Rate Selector

* **Default:** Rock-solid **60.0 FPS** (`16.66 ms` average, `< 0.2 ms` jitter verified via `SurfaceFlinger` on Pixel 9 Pro)
* **How to change FPS:** Tap the **Toons.TV** button at the bottom of the main menu (repurposed to open **FPS Settings**), or long-press the app icon → **FPS Settings**
* **Available presets:** **30 FPS** (Battery saver), **60 FPS** (Recommended — smooth), **90 FPS**, **120 FPS**, **144 FPS**, and **Unlimited** (Native display Hz)
* **Dual-layer frame pacing:** Combines Android `preferredRefreshRate` / `Surface.setFrameRate` (hardware LTPO refresh switching) with a high-precision `CLOCK_MONOTONIC` frame pacer in `eglSwapBuffers` — changes apply immediately without restarting the game

---

## Offline & Fair Free-to-Play Rebalance (`patch_libabk.py`)

40 verified ARM32 binary patches applied directly to `libABK.so` (inspired by *Angry Birds Go! Nitro*, designed for 100% offline single-player without custom servers):

### Energy & Stamina
* **Max Energy (Cupcakes):** increased from `5` to **`15`**
* **Energy Replenish Interval:** reduced from `600s` (10 min) to **`60s`** (1 min)
* **Full Energy Refill Cost:** reduced from `50` gems to **`0` gems** (free)

### Economy & Unlocks
* **Coins & Gems Multiplier:** **`4x`** on all pickups and race rewards (`AddSoftCurrency*` / `AddHardCurrency*`)
* **Free Gems per Race:** always **`3` free gems** in every race (`GetNumOfFreeGemsInRace()`)
* **Jenga Mode:** unlocked out of the box (`IsJengaUnlocked()`)

### Zero Ads, Zero IAP, Zero Dead Servers
* **Microtransactions / IAP disabled:** `CPaymentManager::Purchase_Begin`, `Restore_Begin`, and `GetProductExists` cleanly stubbed
* **Ads & Analytics disabled:** `CAdsManager::Initialise`, `CAnalyticsManager::Initialise` & `Update` stubbed (prevents offline/pause crashes and `std::bad_alloc`)
* **Dead CDN Update & Episode Download Checks bypassed:** `CBasicDownloadScreen::StartUpdate`, `Process`, and `CLiveUpdateManager` (`CheckForUpdateOfCoreFiles`, `CheckForForcedUpdateBlocker`, `BeginRuntimeDownload`, `RuntimeDownloadSucceeded -> 1`, `RuntimeDownloadFailed -> 0`, `Process`) patched so all episodes (Seedway, Rocky Road, Sub Zero, Air, Stunt) open immediately without *"Calculating download"* both offline and with Wi-Fi enabled
* **Toons.TV → FPS Settings:** `CChannelManager::OpenToons` redirected to `zb://fps`, intercepted by the launcher to open the native FPS settings screen

---

## How to Apply Binary Patches & Verify

1. Patch an original `armeabi-v7a` `libABK.so` from Angry Birds Go! `v1.8.7`:
   ```bash
   python3 go/patches/patch_libabk.py /path/to/original/libABK.so /path/to/patched/libABK.so
   ```
2. Repack the patched `libABK.so` (along with the full game `assets/data/`) into the guest APK, bundle it into the 64-bit ZettaBridge launcher, align with `zipalign -P 16 -f 4`, and sign (`apksigner` v2/v3).
3. Verify Android 17 binary compliance:
   ```bash
   ./epic/scripts/verify_android17_apk.sh AngryBirdsGo-1.8.7-Android17-arm64-v1.0.apk
   zipalign -c -P 16 4 AngryBirdsGo-1.8.7-Android17-arm64-v1.0.apk
   ```

---

## Credits & Acknowledgements

* **[ZailoxTT/ZettaBridge](https://github.com/ZailoxTT/ZettaBridge)** (plus PRs #9 OpenSL ES audio, #10 `ANativeActivity_finish`, #11 `PluginContext` `RECEIVER_EXPORTED`, and #18 `AAsset_getBuffer` cleanup) — the 64-bit ARM32 translation runtime at the heart of this port.
* **[MerryMage/dynarmic](https://github.com/MerryMage/dynarmic)** — ARM32→ARM64 dynamic recompiler used by ZettaBridge.
* **[LSPosed/AndroidHiddenApiBypass](https://github.com/LSPosed/AndroidHiddenApiBypass)** — framework hook support in the launcher.
* **Angry Birds Go! Nitro community** — inspiration for the 60 FPS unlock, increased energy cap, and fair F2P economy balance.

