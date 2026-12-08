set -euo pipefail
export PATH="$ANDROID_HOME/emulator:$ANDROID_HOME/platform-tools:$ANDROID_HOME/cmdline-tools/latest/bin:$PATH"
mkdir -p frames
pkg=com.bilvok.dumna.shola
image='system-images;android-30;google_apis;x86_64'
sudo chown "$(id -un)" /dev/kvm
sdkmanager --install "$image" "emulator" >/tmp/sdk.log 2>&1 || { tail -c 1500 /tmp/sdk.log; exit 1; }
echo no | avdmanager create avd -f -n dumna -k "$image" -d pixel_2
emulator -avd dumna -no-window -no-audio -no-snapshot -no-boot-anim -gpu swiftshader -memory 4096 -cores 2 -camera-back none -camera-front none >/tmp/emulator.log 2>&1 &
trap 'tail -50 /tmp/emulator.log; adb logcat -d -s Unity AndroidRuntime DEBUG | tail -100; adb emu kill || true' EXIT
timeout 180 adb wait-for-device
timeout 200 bash -c 'until adb shell getprop sys.boot_completed | grep -q 1; do sleep 2; done'
adb shell getprop ro.product.cpu.abilist
adb shell wm size 1080x1920
adb shell wm density 420
adb shell input keyevent 82
adb install "$RUNNER_TEMP/game.apk"
adb shell monkey -p "$pkg" -c android.intent.category.LAUNCHER 1
shot(){ adb exec-out screencap -p > "frames/$1.png"; }
sleep 20
shot start
sleep 14
shot home
adb shell input tap 380 1490
for i in {01..18}; do
 sleep 1
 shot run-$i
 case $i in
  02|06|10|15) adb shell input swipe 500 1350 500 500 220;;
  04|09) adb shell input swipe 250 900 830 900 200;;
  07|12) adb shell input swipe 850 900 240 900 200;;
 esac
done
ls -lh frames/
