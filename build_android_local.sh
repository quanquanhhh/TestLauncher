#!/bin/bash

set -e

PROJECT_PATH="$(cd "$(dirname "$0")" && pwd)"
UNITY_PATH="/Applications/Unity/Hub/Editor/2022.3.62f2/Unity.app/Contents/MacOS/Unity"

# 第一个参数作为分支名；如果没传，默认 
BRANCH="${1:-master}"

echo "=================================="
echo "Project path: $PROJECT_PATH"
echo "Build branch: $BRANCH"
echo "=================================="

cd "$PROJECT_PATH"

echo "Fetch latest code..."
git fetch origin

echo "Check remote branch exists..."
if ! git ls-remote --exit-code --heads origin "$BRANCH" > /dev/null; then
  echo "Remote branch does not exist: $BRANCH"
  exit 1
fi

echo "Switch to branch: $BRANCH"
git checkout -B "$BRANCH" "origin/$BRANCH"

echo "Reset to origin/$BRANCH"
git reset --hard "origin/$BRANCH"

echo "Clean untracked files..."
git clean -fd

echo "Start Unity Android build..."

"$UNITY_PATH" \
  -quit \
  -batchmode \
  -projectPath "$PROJECT_PATH" \
  -buildTarget Android \
  -executeMethod JenkinsBuild.BuildAndroid \
  -logFile "$PROJECT_PATH/build_android.log"

echo "Build finished."
echo "APK path: $PROJECT_PATH/Builds/Android/Game.apk"