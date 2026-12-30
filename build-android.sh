#!/usr/bin/env bash
# Builds the File Converter Android app (Release).
#
# Needs: .NET 10 SDK, `dotnet workload install android`, Android SDK with platform 36 and
# build-tools 37.0.0, JDK 21. Set ANDROID_HOME (or ANDROID_SDK_ROOT) to the Android SDK.
#
# Optional signing (without it the build is signed with the debug key):
#   export FC_KEYSTORE=/path/to/release.keystore FC_ALIAS=fileconverter FC_PASSWORD=...
#   ./build-android.sh
set -e

ARGS=(-c Release)
if [ -n "${FC_KEYSTORE:-}" ]; then
  ARGS+=(
    -p:AndroidKeyStore=true
    -p:AndroidSigningKeyStore="$FC_KEYSTORE"
    -p:AndroidSigningKeyAlias="${FC_ALIAS:-fileconverter}"
    -p:AndroidSigningKeyPass="${FC_PASSWORD:?FC_PASSWORD is required}"
    -p:AndroidSigningStorePass="${FC_PASSWORD:?FC_PASSWORD is required}"
  )
fi

dotnet build src/Filee.Android/Filee.Android.csproj "${ARGS[@]}" "$@"
