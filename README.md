<p align="center"><img src="Assets/APEIRON_icon.png" alt="APEIRON" width="104"></p>

# APEIRON Voice

Control the Windows microphone and an OBS Studio input from one tray app. A small on-screen indicator shows the mute state of each. Use a shared key to talk to your stream while Discord temporarily mutes you.

**Windows 10/11 x64** · **.NET Framework 4.8** · **v0.4.0-alpha.6** · MIT · [Русская версия](README_RU.md)

## Download

| Interface | Windows x64 | Setup |
| --- | --- | --- |
| English | [Download EN](https://raw.githubusercontent.com/iamtheapeiron-web/apeiron-voice/main/downloads/APEIRON-Voice-v0.4.0-alpha.6-win-x64-EN.zip) | [English guide](docs/README_EN.txt) |
| Русский | [Скачать RU](https://raw.githubusercontent.com/iamtheapeiron-web/apeiron-voice/main/downloads/APEIRON-Voice-v0.4.0-alpha.6-win-x64-RU.zip) | [Инструкция](docs/README_RU.txt) |

[SHA-256 checksums](downloads/SHA256SUMS.txt) · [Changes](CHANGELOG.md)

Choose one ZIP, extract it and run **Voice.exe**. The builds are unsigned. Close the previous tray app before starting Voice. The two editions share settings and cannot run together.

## One key for Discord and OBS

1. Leave your Windows mic on. Connect Voice to the local OBS WebSocket server and choose the input from your mixer.
2. Choose **Hold to stream**. Leave the OBS microphone switch off. A white dot means the switch will keep the input open after you release the key.
3. In Discord, use **Voice Activity** and assign **Push to Mute** to the same physical key you use for OBS hold. Set that key on the Discord tile too. Remove any conflicting Windows hotkey.
4. Verify with a local recording and a Discord listener before going live.

| Key | Selected OBS input | Expected Discord behavior |
| --- | --- | --- |
| Released | Muted | Voice activity |
| Held | On | Muted by Discord |
| Released again | Muted | Voice activity resumes |

The Discord tile reports **key presses only**. Voice has no direct Discord API access. WIN and OBS report individual mute states. The amber question mark means the state is unknown. Check for duplicate audio sources and verify the OBS mixer after losing the connection.

## Upgrading from the earlier apps

Voice combines [Global Mute Overlay](https://github.com/iamtheapeiron-web/apeiron-global-mute-overlay) and [OBS Overlay](https://github.com/iamtheapeiron-web/apeiron-obs-overlay). Exit both tray apps and disable their separate startup entries. Voice can import earlier settings on first launch. Check your device, OBS source and key assignments before saving.

## Building and reporting issues

Run `Build.cmd EN` or `Build.cmd RU` on Windows. Each build writes `Voice.exe` in the project folder and runs the controller tests. Copy the executable before building the other edition. See [test coverage](TESTS.md).

For bug reports include your Windows version, OBS version, edition and steps to reproduce. Omit passwords, settings files and private logs.

[Website](https://apeiron.framer.media/) · [Support the project](https://www.paypal.com/paypalme/StanislavMed) · [License](LICENSE)
