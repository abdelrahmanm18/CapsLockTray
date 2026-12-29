# CapsLockTray

I built CapsLockTray because my 60% keyboard has no Caps Lock indicator. It adds a small icon to the Windows taskbar that shows the current state, pulses when Caps Lock is on, and plays a different sound when it turns on or off.

<img src="assets/CapsLockTray-art.png" alt="CapsLockTray key artwork" width="360">

- **Green, pulsing icon:** Caps Lock is on
- **Gray icon:** Caps Lock is off
- A different sound plays when Caps Lock turns on or off

## Download and open

[Download CapsLockTray.exe](https://github.com/abdelrahmanm18/CapsLockTray/raw/refs/heads/main/CapsLockTray.exe) and double-click it. The sounds are built into the executable, so it runs by itself without the script or WAV files.

Look for the `C` icon by the clock. Hover over it to read the current state. To close the app, right-click the tray icon and choose **Exit**.

## Keep the icon visible

If the icon is under the hidden icons arrow, open **Settings → Personalization → Taskbar → Other system tray icons** and turn on CapsLockTray.

## Start automatically when you sign in

Create a shortcut to `CapsLockTray.exe`, then press `Win+R`, type `shell:startup`, and move the shortcut into the Startup folder.

## Build from source

The C# source is in `CapsLockTrayApp.cs`. Run `Build.ps1` from the project folder to compile the executable. The WAV files are embedded into the output file.

