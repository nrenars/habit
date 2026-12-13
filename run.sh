#!/bin/bash
trap 'kill 0' INT TERM

open HabitManager.Maui/bin/Debug/net10.0-maccatalyst/maccatalyst-arm64/HabitManager.Maui.app

~/Library/Android/sdk/emulator/emulator -avd pixel > emulator.log 2>&1 &
~/Library/Android/sdk/platform-tools/adb wait-for-device
until [ "$(~/Library/Android/sdk/platform-tools/adb shell getprop sys.boot_completed | tr -d '\r')" = "1" ]; do sleep 2; done
dotnet build HabitManager.Maui -f net10.0-android -t:Run > maui.log 2>&1 &

wait