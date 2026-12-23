# CapsLockTray

I built CapsLockTray because my 60% keyboard has no Caps Lock indicator. It adds a small icon to the Windows taskbar that shows the current state, pulses when Caps Lock is on, and plays a different sound when it turns on or off.

- **Green, pulsing icon:** Caps Lock is on
- **Gray icon:** Caps Lock is off
- A different sound plays when Caps Lock turns on or off

## Download and open

1. Download the latest ZIP from **Releases** and extract it.
2. Open the extracted `CapsLockTray` folder and double-click `Start-CapsLockTray.vbs`.
3. Look for the `C` icon by the clock. Hover over it to read the current state.

The app runs in the background. To close it, right-click the tray icon and choose **Exit**.

## Keep the icon visible

If the icon is under the hidden icons arrow, open **Settings → Personalization → Taskbar → Other system tray icons** and turn on CapsLockTray.

## Start automatically when you sign in

1. Create a shortcut to `Start-CapsLockTray.vbs` in the extracted app folder.
2. Press `Win+R`, type `shell:startup`, and press Enter.
3. Move the shortcut into the Startup folder.

Keep the extracted app folder in the same location so the shortcut can find the app files.

