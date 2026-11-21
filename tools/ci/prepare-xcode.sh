#!/usr/bin/env bash
set -euo pipefail
mkdir -p build
sudo xcode-select --switch "$DEVELOPER_DIR"
sudo xcodebuild -runFirstLaunch 2>&1 | tee build/xcode-first-launch.log
xcodebuild -showsdks > build/xcode-sdks.txt
xcrun simctl list runtimes --json > build/simulator-runtimes-before.json

# ibtool can require a matching platform runtime even for device builds. Test
# the actual launch screen for both shipped device families before spending
# time compiling all IL2CPP sources.
# Universal exports ship separate launch screens per family; older iPad-only
# exports only have the iPad one. Preflight every storyboard that exists.
declare -a pairs=("iphone:$XCODE_PROJECT_DIR/LaunchScreen-iPhone.storyboard"
                  "ipad:$XCODE_PROJECT_DIR/LaunchScreen-iPad.storyboard")
test -f "$XCODE_PROJECT_DIR/LaunchScreen-iPad.storyboard"
preflight_ok=1
for pair in "${pairs[@]}"; do
  device="${pair%%:*}"; storyboard="${pair#*:}"
  test -f "$storyboard" || continue
  if xcrun ibtool --errors --warnings --notices --target-device "$device" \
      --minimum-deployment-target 12.0 --compile "build/LaunchScreen-preflight-$device.storyboardc" \
      "$storyboard" > "build/launchscreen-preflight-$device.log" 2>&1; then
    cat "build/launchscreen-preflight-$device.log"
  else
    cat "build/launchscreen-preflight-$device.log"
    preflight_ok=0
  fi
done
if [ "$preflight_ok" -eq 0 ]; then
  cat build/launchscreen-preflight-*.log
  # Only repair the observed missing Apple platform; all other ibtool failures
  # remain failures. Keep Xcode 16.2 and the app's iOS 12 minimum unchanged.
  grep -q 'iOS 18.2 Platform Not Installed' build/launchscreen-preflight-ipad.log
  xcodebuild -downloadPlatform iOS -buildVersion 18.2 2>&1 | tee build/ios-platform-download.log
  xcrun simctl list runtimes --json > build/simulator-runtimes-after.json
  for pair in "${pairs[@]}"; do
    device="${pair%%:*}"; storyboard="${pair#*:}"
    test -f "$storyboard" || continue
    xcrun ibtool --errors --warnings --notices --target-device "$device" \
      --minimum-deployment-target 12.0 --compile "build/LaunchScreen-after-runtime-$device.storyboardc" \
      "$storyboard" 2>&1 | tee "build/launchscreen-after-runtime-$device.log"
  done
fi
