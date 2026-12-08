#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
editor="${UNITY_EDITOR:-}"
for path in "$HOME/Unity/Hub/Editor/6000.0.38f1/Editor/Unity" "/Applications/Unity/Hub/Editor/6000.0.38f1/Unity.app/Contents/MacOS/Unity" "/opt/Unity/Editor/Unity";do
 if [[ -z "$editor" && -x "$path" ]];then editor="$path";fi
done
[[ -x "$editor" ]] || { echo 'Set UNITY_EDITOR to the activated Unity 6 executable with Android Build Support.' >&2;exit 2; }
mkdir -p Builds
"$editor" -batchmode -quit -nographics -projectPath "$PWD" -buildTarget Android -executeMethod DumnaBuild.Android -logFile "$PWD/Builds/android.log" || { tail -n 70 Builds/android.log;exit 1; }
test -s Builds/Dumna-Shola.apk
echo "$PWD/Builds/Dumna-Shola.apk"
