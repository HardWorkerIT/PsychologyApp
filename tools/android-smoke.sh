#!/usr/bin/env bash
# Installs the Release package on the running emulator/device, starts it, drives it with random input and fails on a native crash,
# an unhandled exception, an ANR or a cold start slower than MAX_START_MS. Needs adb on PATH. Usage: tools/android-smoke.sh <apk-dir> [package]
set -uo pipefail
APK_DIR="${1:?apk directory}"
PKG="${2:-com.subconscious.psychologyapp}"
MAX_START_MS="${MAX_START_MS:-8000}"

# Retain the package-manager and launch diagnostics even when an early step fails.
: > install.txt
trap 'if [ ! -s logcat.txt ]; then timeout 15s adb logcat -d > logcat.txt 2>&1 || true; fi' EXIT
shopt -s nullglob
apks=("$APK_DIR"/*-Signed.apk)
if [ "${#apks[@]}" -ne 1 ]; then
  echo "FAIL: expected exactly one signed APK in $APK_DIR, found ${#apks[@]}"
  exit 1
fi
APK=${apks[0]}
echo "installing $APK"
if ! adb install -r "$APK" 2>&1 | tee install.txt; then
  echo "FAIL: adb could not install the signed APK"
  exit 1
fi

# Use the emulator's clock for both buffers. Clearing them can fail on older images.
if ! log_start=$(adb shell "date '+%m-%d %H:%M:%S'" | tr -d '\r') \
  || [[ ! "$log_start" =~ ^[0-9]{2}-[0-9]{2}\ [0-9]{2}:[0-9]{2}:[0-9]{2}$ ]]; then
  echo "FAIL: adb could not read the Android clock"
  exit 1
fi
log_start+=.000
if ! COMPONENT=$(adb shell cmd package resolve-activity --brief "$PKG" | tail -1 | tr -d '\r') \
  || [[ "$COMPONENT" != "$PKG/"* ]]; then
  echo "FAIL: no launch activity resolved for $PKG: $COMPONENT" | tee start.txt
  exit 1
fi
echo "starting $COMPONENT"
if ! adb shell am start -W -n "$COMPONENT" 2>&1 | tee start.txt; then
  echo "FAIL: adb could not start $COMPONENT"
  exit 1
fi

TOTAL=$(grep -oE "TotalTime: [0-9]+" start.txt | grep -oE "[0-9]+" || true)
if [ -z "$TOTAL" ]; then
  # Newer Android releases may report only WaitTime from `am start -W`.
  TOTAL=$(grep -oE "WaitTime: [0-9]+" start.txt | grep -oE "[0-9]+" || true)
fi
echo "cold start: ${TOTAL:-unknown} ms (limit $MAX_START_MS)"

STATUS=0
CRASH=0
MONKEY_FAILED=0
APP_PIDS=""
# `am start -W` can return before the app process is available on low-memory emulator images.
for attempt in {1..30}; do
  APP_PIDS=$(adb shell pidof "$PKG" | tr -d '\r' || true)
  [ -n "$APP_PIDS" ] && break
  sleep 0.5
done

if [ -z "$APP_PIDS" ]; then
  echo "FAIL: the app process did not become ready after startup"; STATUS=1; MONKEY_FAILED=1
  : > monkey.txt
else
  echo "app process IDs before interaction: $APP_PIDS"
  # Let the first frame acquire focus before injecting random input.
  sleep 2
  if ! adb shell monkey --ignore-crashes --ignore-security-exceptions -p "$PKG" --throttle 300 --pct-syskeys 0 -s 7 2000 > monkey.txt 2>&1; then
    echo "FAIL: monkey could not complete the interaction run"; STATUS=1; MONKEY_FAILED=1
  fi
  if ! grep -q "Events injected: 2000" monkey.txt; then
    echo "FAIL: monkey did not inject all 2000 events"; STATUS=1; MONKEY_FAILED=1
  fi
fi
if [ "$MONKEY_FAILED" -ne 0 ]; then
  cat monkey.txt
fi
if ! adb logcat -d -T "$log_start" -v threadtime > logcat.txt; then
  echo "FAIL: unable to read the Android log"
  STATUS=1
fi

# am_anr fields begin with [user, pid, process, ...]. Match the process field, not the reason text.
if anr_events=$(adb logcat -b events -d -T "$log_start" -v raw -s 'am_anr:I'); then
  app_anrs=$(printf '%s\n' "$anr_events" | awk -F, -v pkg="$PKG" '/^\[/ {
    process = $3; gsub(/^[[:space:]]+|[[:space:]]+$/, "", process)
    if (process == pkg || index(process, pkg ":") == 1) print
  }')
  if [ -n "$app_anrs" ]; then
    echo "FAIL: the app stopped responding during the smoke run"
    printf '%s\n' "$app_anrs" | tee -a logcat.txt
    STATUS=1
  fi
else
  echo "FAIL: unable to read Android ANR events"
  STATUS=1
fi

if [ -z "$TOTAL" ] || [ "$TOTAL" -ge "$MAX_START_MS" ]; then
  echo "FAIL: cold start missing or slower than ${MAX_START_MS} ms"; STATUS=1
fi
# AndroidRuntime logs the crashing process and PID immediately after the exception header.
# Match that record to the same logging PID and accept only the app or its named subprocesses.
managed_crashes=$(awk -v pkg="$PKG" '
  $5 == "E" && $6 == "AndroidRuntime:" && /FATAL EXCEPTION:/ { headers[$3] = $0; next }
  $5 == "E" && $6 == "AndroidRuntime:" && $7 == "Process:" && ($3 in headers) {
    process = $8; sub(/,$/, "", process)
    if (process == pkg || index(process, pkg ":") == 1) print headers[$3] "\n" $0
    delete headers[$3]
  }
' logcat.txt)
if [ -n "$managed_crashes" ]; then
  printf '%s\n' "$managed_crashes"
  CRASH=1
fi
if [ -n "$APP_PIDS" ]; then
  native_crashes=$(awk -v pids=" $APP_PIDS " '$3 != "" && index(pids, " "$3" ") && /Fatal signal|plt_entry/ { print; found=1 } END { if (!found) exit 1 }' logcat.txt || true)
  if [ -n "$native_crashes" ]; then
    printf "%s\n" "$native_crashes"
    CRASH=1
  fi
fi
if [ "$CRASH" -ne 0 ]; then
  echo "FAIL: the app crashed during the interaction run"
  STATUS=1
fi
if ! adb shell pidof "$PKG" > /dev/null; then
  echo "FAIL: the app is not running at the end"; STATUS=1
fi
[ "$STATUS" -eq 0 ] && echo "smoke test passed"
exit "$STATUS"
