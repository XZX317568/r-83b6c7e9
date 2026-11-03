#!/usr/bin/env bash
set -euo pipefail
mkdir -p build/ios-products
args=(
  -project "$XCODE_PROJECT_DIR/Unity-iPhone.xcodeproj"
  -scheme Unity-iPhone -configuration Release -sdk iphoneos
  -destination 'generic/platform=iOS'
  -derivedDataPath "$PWD/build/ios-derived"
  "CONFIGURATION_BUILD_DIR=$PWD/build/ios-products"
  ARCHS=arm64 ONLY_ACTIVE_ARCH=NO
  CODE_SIGNING_ALLOWED=NO CODE_SIGNING_REQUIRED=NO CODE_SIGN_IDENTITY=
  DEVELOPMENT_TEAM= PROVISIONING_PROFILE_SPECIFIER=
)
xcodebuild "${args[@]}" -showBuildSettings -json > build/build-settings.json
xcodebuild "${args[@]}" -resultBundlePath "$PWD/build/ios-build.xcresult" build 2>&1 | tee build/xcodebuild.log
