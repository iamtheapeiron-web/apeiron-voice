APEIRON Voice 0.4.0-alpha.6 | Windows 10/11 x64 | .NET Framework 4.8

Start here

1. Exit any earlier APEIRON microphone utility from its tray menu. Extract the
   archive into its own folder and run Voice.exe. No installer is required.
2. In Microphones, select the Windows recording device. Check that the microphone
   is on. Windows mute affects every application using that device.
3. In OBS Studio, open Tools > WebSocket Server Settings. Enable the server.
   Enter its password in Voice and click Connect OBS. The default port is 4455.
   Select the microphone by its exact name in the OBS mixer.
4. Select Hold to stream. Connecting in this mode mutes the selected OBS input.
   Keep the OBS switch off for push-to-talk. Test the on-screen button first.
   It controls OBS only.
5. To talk to your stream while muting Discord, enable Voice Activity in Discord.
   In User Settings > Keybinds add Push to Mute. Assign the same physical key
   to Discord, the Discord key indicator in Voice and OBS hold in Voice.
   Remove conflicting Windows and OBS shortcuts. Avoid blocking this key.
6. Click Save for next time. To connect automatically, enable Connect on startup
   in Connection options. Remember password is optional. The local connection
   uses 127.0.0.1. Windows DPAPI protects the saved password for your user.
   Do not share settings.xml.

Dashboard

Click the microphone switch for a persistent change. The key next to Toggle
sets a shortcut. Hold changes the state temporarily. Windows hold reverses
the current mute state. During a hold, release the key before toggling.
The Windows tile power button disables its controls. It does not mute the device.
Turning off the OBS tile disconnects and disables automatic connection.
Use the gear for settings. Discord shows only whether a key is pressed.
Disabling its indicator leaves Discord shortcuts active.

OBS modes

Monitor only shows the mixer mute state. Hold to stream mutes on connection,
opens while held and mutes again on release. Using the persistent switch can
keep the input open after release. Toggle changes the state on each press.
Invert while held reverses the state temporarily. Hold to mute temporarily
silences the selected input. After changing sources, check the previous input.

On-screen indicator

WIN and OBS show independent mute states. Green means on, crossed red means
muted, amber ? means unknown. A white dot on OBS means the switch is keeping
the input open in Hold to stream. Adjust placement and transparency under
Appearance. Enable Overlay in Connection options. The combined indicator has
a minimum size of 56 pixels. Fullscreen games can hide it. Display capture
can include it. Level meters appear when data is available on the dashboard.

Test before going live

With the OBS input muted, record locally. Say 'one' before pressing the key,
'two' while holding it and 'three' after releasing. The recording should contain
only 'two'. Ask a Discord listener to confirm they hear only 'one' and 'three'.
Check for duplicate audio sources. An open input does not confirm the audience
can hear you. Recheck the OBS mixer after connection loss, an app crash or exit.
Do not rely on this setup for private conversations without verifying it.

Updating

Both languages share %LOCALAPPDATA%\APEIRON_Voice. On first launch the app
can import legacy settings. Re-enter your OBS password if requested.
To change language, exit from the tray and run the other package. Recheck
startup settings if you moved the application. The executable is unsigned.
