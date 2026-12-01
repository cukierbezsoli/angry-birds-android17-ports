#!/usr/bin/env python3
"""
Binary patcher for Angry Birds Go! v1.8.7 (libABK.so, armeabi-v7a).
Applies Nitro-inspired patches:
  1. 60 FPS everywhere (menus + gameplay)
  2. Max character energy = 15 (instead of 5), 60s replenish, 0 gem full refill
  3. 100% Free-to-Play balance (4x coins & gems, 3 free gems every race, Jenga unlocked)
  4. Microtransactions / IAP disabled & Ads completely disabled (fixes offline/pause crashes)
"""

import shutil
import struct
import sys
from pathlib import Path

# Each patch: (file_offset, expected_arm_word, patched_arm_word, description)
PATCHES = [
    # 1. 60 FPS everywhere: force XGSGraphics_FrameRateDecimator = 0 in CApp::DoPresent()
    (0x226918, 0xEB009447, 0xE3A00000, "60 FPS: CApp::DoPresent() mov r0, #0 instead of GetDebugBool(Target30FPS)"),

    # 2. Energy = 15, fast replenish (60s), free full refill (0 gems)
    (0x24C130, 0xE3A01005, 0xE3A0100F, "Energy: CDebugManager::SetDefaults() MaxEnergy 5 -> 15"),
    (0x24C144, 0xE3A00F96, 0xE3A0003C, "Energy: CDebugManager::SetDefaults() ReplenishInterval 600s -> 60s"),
    (0x24C158, 0xE3A00032, 0xE3A00000, "Energy: CDebugManager::SetDefaults() FullRefillCost 50 -> 0 gems"),

    # 3. 100% Easy F2P economy (4x coins & gems, 3 free gems every race, Jenga unlocked)
    (0x166824, 0xE0811003, 0xE0831101, "F2P: AddSoftCurrencyFromPickup 4x coins (add r1, r3, r1, lsl #2)"),
    (0x1668C8, 0xE0812000, 0xE0802101, "F2P: AddSoftCurrency 4x coins (add r2, r0, r1, lsl #2)"),
    (0x166918, 0xE0851003, 0xE0831105, "F2P: AddSoftCurrency cumulative 4x coins (add r1, r3, r5, lsl #2)"),
    (0x166A20, 0xE0811003, 0xE0831101, "F2P: AddHardCurrencyFromPickup 4x gems (add r1, r3, r1, lsl #2)"),
    (0x166AC4, 0xE0812000, 0xE0802101, "F2P: AddHardCurrency 4x gems (add r2, r0, r1, lsl #2)"),
    (0x166B14, 0xE0851003, 0xE0831105, "F2P: AddHardCurrency cumulative 4x gems (add r1, r3, r5, lsl #2)"),
    (0x135D68, 0xE59F309C, 0xE3A00003, "F2P: GetNumOfFreeGemsInRace() always return 3 (mov r0, #3)"),
    (0x135D6C, 0xE3A025FE, 0xE12FFF1E, "F2P: GetNumOfFreeGemsInRace() bx lr"),
    (0x167B24, 0xE3023864, 0xE3A00001, "F2P: IsJengaUnlocked() always return 1 (mov r0, #1)"),
    (0x167B28, 0xE7D00003, 0xE12FFF1E, "F2P: IsJengaUnlocked() bx lr"),

    # 4. Disable Microtransactions / IAP, Ads & Dead CDN Update Checks (offline-first, even with Wi-Fi ON)
    (0x212A48, 0xE92D4FF0, 0xE12FFF1E, "Offline/Ads: CAdsManager::Initialise() -> bx lr (disables all ads cleanly)"),
    (0x238CFC, 0xE1A02001, 0xE12FFF1E, "NoIAP: CPaymentManager::Purchase_Begin() -> bx lr"),
    (0x238FB4, 0xE92D4010, 0xE12FFF1E, "NoIAP: CPaymentManager::Restore_Begin() -> bx lr"),
    (0x2391F4, 0xE92D4070, 0xE3A00000, "NoIAP: CPaymentManager::GetProductExists() -> mov r0, #0"),
    (0x2391F8, 0xE1A05000, 0xE12FFF1E, "NoIAP: CPaymentManager::GetProductExists() -> bx lr"),
    (0x26D094, 0xE59F3044, 0xE12FFF1E, "Offline/CDN: CBasicDownloadScreen::StartUpdate() -> bx lr (no dead CDN call)"),
    (0x26ECB8, 0x1A000087, 0xEA000087, "Offline/CDN: CBasicDownloadScreen::Process() treat update check as complete (b 0x26eedc)"),
    (0x234710, 0xE92D4030, 0xE12FFF1E, "Offline/CDN: CLiveUpdateManager::CheckForUpdateOfCoreFiles() -> bx lr"),
    (0x2347D0, 0xE92D4FF0, 0xE12FFF1E, "Offline/CDN: CLiveUpdateManager::CheckForForcedUpdateBlocker() -> bx lr"),
    (0x234CE0, 0xE59F30E0, 0xE12FFF1E, "Offline/Episodes: CLiveUpdateManager::BeginRuntimeDownload() -> bx lr"),
    (0x234DE0, 0xE92D4070, 0xE3A00001, "Offline/Episodes: CLiveUpdateManager::RuntimeDownloadSucceeded() -> mov r0, #1"),
    (0x234DE4, 0xE1A05001, 0xE12FFF1E, "Offline/Episodes: CLiveUpdateManager::RuntimeDownloadSucceeded() -> bx lr"),
    (0x234E1C, 0xE92D4038, 0xE3A00000, "Offline/Episodes: CLiveUpdateManager::RuntimeDownloadFailed() -> mov r0, #0"),
    (0x234E20, 0xE1A04000, 0xE12FFF1E, "Offline/Episodes: CLiveUpdateManager::RuntimeDownloadFailed() -> bx lr"),
    (0x235F7C, 0xE92D40F0, 0xE12FFF1E, "Offline/Episodes: CLiveUpdateManager::Process() -> bx lr"),
    (0x221550, 0xE92D4FF0, 0xE12FFF1E, "Offline/Analytics: CAnalyticsManager::Initialise() -> bx lr (fixes std::bad_alloc crash)"),
    (0x2139BC, 0xE92D40F8, 0xE12FFF1E, "Offline/Analytics: CAnalyticsManager::Update() -> bx lr"),
    (0x46C498, 0xE59F3008, 0xE3A00000, "Diag: XGSAndroidCrashIsEnabled() -> mov r0, #0"),
    (0x46C49C, 0xE08F3003, 0xE12FFF1E, "Diag: XGSAndroidCrashIsEnabled() -> bx lr"),

    # 5. Repurpose dead Toons.TV button on main menu to open FPS Settings (zb://fps)
    (0x228478, 0xE5900014, 0xE3A00001, "ToonsTV->FPS: CChannelManager::IsInitialised() -> mov r0, #1"),
    (0x22847C, 0xE2900000, 0xE12FFF1E, "ToonsTV->FPS: CChannelManager::IsInitialised() -> bx lr"),
    (0x228898, 0xE92D4070, 0xE28F0000, "ToonsTV->FPS: CChannelManager::OpenToons() add r0, pc, #0 ('zb://fps')"),
    (0x22889C, 0xE1A04000, 0xEA090317, "ToonsTV->FPS: CChannelManager::OpenToons() b XGSAndroidActivityViewUrl"),
    (0x2288A0, 0xE5901014, 0x2F3A627A, "ToonsTV->FPS: 'zb:/'"),
    (0x2288A4, 0xE24DD030, 0x7370662F, "ToonsTV->FPS: '/fps'"),
    (0x2288A8, 0xE59F3240, 0x00000000, "ToonsTV->FPS: NUL terminator"),
]


def main():
    if len(sys.argv) != 3:
        print(f"Usage: {sys.argv[0]} <input_libABK.so> <output_libABK.so>")
        sys.exit(1)

    src = Path(sys.argv[1])
    dst = Path(sys.argv[2])
    dst.parent.mkdir(parents=True, exist_ok=True)
    shutil.copy2(src, dst)

    data = bytearray(dst.read_bytes())

    for off, expected, patched, desc in PATCHES:
        actual = struct.unpack_from("<I", data, off)[0]
        if actual != expected:
            print(f"ERROR at 0x{off:x} ({desc}): expected 0x{expected:08x}, got 0x{actual:08x}")
            sys.exit(1)
        struct.pack_into("<I", data, off, patched)
        print(f"  [OK] 0x{off:06x}: 0x{expected:08x} -> 0x{patched:08x} | {desc}")

    dst.write_bytes(data)
    print(f"\nPatched {len(PATCHES)} instructions successfully -> {dst}")


if __name__ == "__main__":
    main()
