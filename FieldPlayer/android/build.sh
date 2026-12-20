#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
: "${ANDROID_JAR:=${ANDROID_HOME:-}/platforms/android-35/android.jar}"
: "${TOOLS:=${ANDROID_HOME:-}/build-tools/35.0.0}"
export PATH="$TOOLS:$PATH"
out=${OUTPUT:-public/downloads/DEAD-EARTH-field.apk}
mkdir -p "$(dirname "$out")"
out=$(realpath "$out")
tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT
mkdir -p "$tmp/compiled" "$tmp/bundle"
cp -r dist/index.html dist/game "$tmp/bundle/"
javac --release 8 -encoding UTF-8 -classpath "$ANDROID_JAR" -d "$tmp/compiled" android/FieldActivity.java
if [[ -n ${R8_JAR:-} ]]; then d8=(java -cp "$R8_JAR" com.android.tools.r8.D8); else d8=(d8); fi
"${d8[@]}" --min-api 26 --lib "$ANDROID_JAR" --output "$tmp" "$tmp/compiled/com/mamarzas/deadearth/field/"*.class
aapt2 compile --dir android/res -o "$tmp/resources.zip"
aapt2 link -o "$tmp/field.apk" --manifest android/AndroidManifest.xml -I "$ANDROID_JAR" -A "$tmp/bundle" "$tmp/resources.zip"
(cd "$tmp" && zip -q field.apk classes.dex)
zipalign -f 4 "$tmp/field.apk" "$tmp/aligned.apk"
# Ephemeral development signature only. No key or reusable password is part of this project.
export FIELD_TEST_PASS="$(python3 -c 'import secrets;print(secrets.token_hex(24))')"
keytool -genkeypair -keystore "$tmp/dev.p12" -storepass:env FIELD_TEST_PASS -alias field -keyalg RSA -keysize 2048 \
  -validity 3650 -dname 'CN=DEAD-EARTH Field Test' >/dev/null
apksigner sign --v4-signing-enabled false --ks "$tmp/dev.p12" --ks-pass env:FIELD_TEST_PASS --out "$out" "$tmp/aligned.apk"
unset FIELD_TEST_PASS
apksigner verify --verbose "$out"
zipalign -c 4 "$out"
aapt2 dump badging "$out" | grep -E '^(package:|minSdkVersion|targetSdkVersion|launchable-activity|application-label:|uses-permission)'