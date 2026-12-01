#!/bin/bash
set -euo pipefail

echo "Uploading IPA to App Store Connect..."
: "${APP_STORE_KEY_ID:?APP_STORE_KEY_ID is not set}"
: "${APP_STORE_ISSUER_ID:?APP_STORE_ISSUER_ID is not set}"
: "${APP_STORE_PRIVATE_KEY_B64:?APP_STORE_PRIVATE_KEY_B64 is not set}"
: "${APP_STORE_APPLE_ID:?APP_STORE_APPLE_ID is not set}"
: "${UNITY_PLAYER_PATH:?UNITY_PLAYER_PATH is not set}"

appstore_key_dir="$HOME/private_keys"
appstore_key_file="$appstore_key_dir/AuthKey_${APP_STORE_KEY_ID}.p8"
umask 077
mkdir -p "$appstore_key_dir"
printf '%s' "$APP_STORE_PRIVATE_KEY_B64" | openssl base64 -d -A > "$appstore_key_file"
chmod 600 "$appstore_key_file"

upload_log="$(mktemp "${TMPDIR:-/tmp}/pour-cycle-altool.XXXXXX")"
trap 'rm -f "$upload_log"' EXIT

# Keep altool output visible in the Cloud Build log while preserving altool's
# own status instead of tee's status.
set +e
xcrun altool --upload-app --type ios --file "$UNITY_PLAYER_PATH" --apiKey "$APP_STORE_KEY_ID" --apiIssuer "$APP_STORE_ISSUER_ID" --apple-id "$APP_STORE_APPLE_ID" 2>&1 | tee "$upload_log"
upload_status=${PIPESTATUS[0]}
set -e

if [ "$upload_status" -ne 0 ]; then
  echo "App Store Connect upload failed with exit code ${upload_status}." >&2
  exit "$upload_status"
fi

# Some altool versions have reported an upload error in their output while
# returning zero. Treat Apple's known failure markers as a failed post-build.
if grep -Eiq 'ERROR ITMS-|UPLOAD FAILED|Failed to upload|The call to the altool completed with a non-zero exit status' "$upload_log"; then
  echo "App Store Connect upload failed even though altool returned zero." >&2
  exit 1
fi

echo "Upload completed successfully. Apple processing must finish before the build appears in TestFlight."
