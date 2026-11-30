#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 1 ]]; then
  echo "Usage: $0 <path_to.apk> [--install]"
  exit 1
fi

APK="$1"
DO_INSTALL="${2:-}"

if [[ ! -f "$APK" ]]; then
  echo "ERROR: File not found: $APK"
  exit 1
fi

TMPDIR="$(mktemp -d)"
trap 'rm -rf "$TMPDIR"' EXIT

echo "=========================================="
echo " Android 17 (API 37) APK Verification"
echo " File: $APK"
echo "=========================================="

echo ""
echo "[1/5] Badging (package, SDK, ABI):"
BADGING="$(aapt2 dump badging "$APK")"
echo "$BADGING" | grep -E "^(package:|sdkVersion:|targetSdkVersion:|native-code:|uses-gl-es:)" || true

if echo "$BADGING" | grep -q "arm64-v8a"; then
  echo "  OK: Contains arm64-v8a"
else
  echo "  ERROR: Missing arm64-v8a architecture!"
  exit 1
fi

echo ""
echo "[2/5] Checking 16 KB ELF page alignment (LOAD Align >= 0x4000):"
unzip -q "$APK" "lib/arm64-v8a/*.so" -d "$TMPDIR" || true
SO_COUNT=0
FAIL_16K=0
for so in "$TMPDIR"/lib/arm64-v8a/*.so; do
  [[ -e "$so" ]] || continue
  SO_COUNT=$((SO_COUNT + 1))
  BAD_LOAD="$(readelf -lW "$so" | awk '/LOAD/ {align=$NF; if (strtonum(align) < 16384) print $0}')"
  if [[ -n "$BAD_LOAD" ]]; then
    echo "  ERROR 16KB: $(basename "$so") has LOAD segment < 16KB:"
    echo "    $BAD_LOAD"
    FAIL_16K=1
  else
    echo "  OK 16KB: $(basename "$so")"
  fi
done
if [[ "$SO_COUNT" -eq 0 ]]; then
  echo "  ERROR: No libraries found in lib/arm64-v8a/"
  exit 1
fi
if [[ "$FAIL_16K" -ne 0 ]]; then
  echo "  ERROR: At least one native library is not 16 KB aligned!"
  exit 1
fi

echo ""
echo "[3/5] Checking android:exported on components with intent-filter:"
aapt2 dump xmltree "$APK" --file AndroidManifest.xml > "$TMPDIR/manifest.txt"
python3 - "$TMPDIR/manifest.txt" << 'EOF'
import sys
with open(sys.argv[1]) as f:
    lines = f.readlines()
stack, comps = [], []
for line in lines:
    indent = len(line) - len(line.lstrip())
    s = line.strip()
    if s.startswith("E: "):
        tag = s.split()[1]
        while stack and stack[-1][0] >= indent:
            p = stack.pop()
            if p[1] in ("activity", "service", "receiver", "provider") and p[2]:
                comps.append(p[2])
        meta = {"tag": tag, "name": None, "exported": None, "has_if": False} if tag in ("activity", "service", "receiver", "provider") else None
        if tag == "intent-filter" and stack and stack[-1][2]:
            stack[-1][2]["has_if"] = True
        stack.append((indent, tag, meta))
    elif s.startswith("A: ") and stack and stack[-1][2]:
        if "android:name(" in s and 'Raw: "' in s:
            stack[-1][2]["name"] = s.split('Raw: "')[1].split('"')[0]
        elif "android:exported(" in s:
            stack[-1][2]["exported"] = s.split("=")[1].strip()
while stack:
    p = stack.pop()
    if p[1] in ("activity", "service", "receiver", "provider") and p[2]:
        comps.append(p[2])
missing = [c for c in comps if c["has_if"] and c["exported"] is None]
if missing:
    print("  ERROR: Components with intent-filter missing android:exported:")
    for c in missing:
        print(f"    - [{c['tag']}] {c['name']}")
    sys.exit(1)
print(f"  OK: All components ({len(comps)}) valid for Android 12-17.")
EOF

echo ""
echo "[4/5] Verifying APK signature (v2/v3):"
apksigner verify --print-certs "$APK"

echo ""
echo "[5/5] Verifying bundled StreamingAssets/local:"
BUNDLE_CNT="$(unzip -l "$APK" | grep -c "assets/local/.*\.assetbundle" || true)"
echo "  .assetbundle count in APK: $BUNDLE_CNT"

echo ""
echo "=========================================="
echo " ALL BINARY CHECKS PASSED!"
echo "=========================================="

if [[ "$DO_INSTALL" == "--install" ]]; then
  echo ""
  echo "Installing via ADB..."
  adb install -r "$APK"
  echo "Installed! View Unity logs with:"
  echo "  adb logcat -s Unity AndroidRuntime"
fi
