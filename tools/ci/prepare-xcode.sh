#!/usr/bin/env bash
set -euo pipefail
mkdir -p build
sudo xcode-select --switch "$DEVELOPER_DIR"
sudo xcodebuild -runFirstLaunch 2>&1 | tee build/xcode-first-launch.log
xcodebuild -showsdks > build/xcode-sdks.txt
xcrun simctl list runtimes --json > build/simulator-runtimes-before.json

# ibtool can require a matching platform runtime even for device builds. Test
# the actual launch screen before spending time compiling all IL2CPP sources.
storyboard="$XCODE_PROJECT_DIR/LaunchScreen-iPad.storyboard"
test -f "$storyboard"
if xcrun ibtool --errors --warnings --notices --target-device ipad \
    --minimum-deployment-target 12.0 --compile build/LaunchScreen-preflight.storyboardc \
    "$storyboard" > build/launchscreen-preflight.log 2>&1; then
  cat build/launchscreen-preflight.log
else
  cat build/launchscreen-preflight.log
  # Only repair the observed missing Apple platform; all other ibtool failures
  # remain failures. Keep Xcode 16.2 and the app's iOS 12 minimum unchanged.
  grep -q 'iOS 18.2 Platform Not Installed' build/launchscreen-preflight.log
  xcodebuild -downloadPlatform iOS -buildVersion 18.2 2>&1 | tee build/ios-platform-download.log
  xcrun simctl list runtimes --json > build/simulator-runtimes-after.json
  xcrun ibtool --errors --warnings --notices --target-device ipad \
    --minimum-deployment-target 12.0 --compile build/LaunchScreen-after-runtime.storyboardc \
    "$storyboard" 2>&1 | tee build/launchscreen-after-runtime.log
fi
