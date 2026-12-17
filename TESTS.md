# APEIRON Voice 0.4.0-alpha.6

The EXE was built with Mono 6.12 and GNU windres for x64 Windows. The Windows rebuild script uses .NET Framework csc. Build.cmd runs the controller regression suite.

The C# tests reference the actual Voice.exe assembly. The audio endpoint is a fake. The manual mute test requires an external mute to win over an active unmute hold. For the protocol suite, run Protocol/mock.py with Python 3 and websockets 16 on a development machine, then compile Protocol/Verify.cs referencing Voice.exe and run it alongside Voice.exe. The server binds to 127.0.0.1 port 18455. The tests substitute a physical-key function and exercise the production WebSocket client with all five modes. No Discord integration or authorization is used.

These checks do not validate actual hardware, Windows hooks, UI, DPAPI, OBS Studio, Discord, UAC, real reconnect timing or frame rates. The UI and hardware require Windows testing. The build script is provided for local rebuilding and was not run on Windows.

Alpha 2 tested challenge authentication, invalid password, input listing, missing and rejected inputs, Cyrillic source, simulated mouse-button signal without physical key, dropped connection and muted reconnection. The Windows Forms mouse events and real device were not exercised.


Alpha 3 passed the controller suite (66,205 assertions) and the mock WebSocket suite, including combined toggle and hold, gate cancellation, meter subscription updates and peak extraction. A Mono/Xvfb layout smoke check constructed the form and rendered the dashboard with test values. Mono used the fallback application icon. This is not a native Windows test.

Alpha 4: owner-drawn dashboard and stacked status indicator. Preview images use sample values under Mono/Xvfb. Native Windows appearance and game overlay behavior still require a Windows test.

Alpha 5 was compiled with -nostdlib and explicit Mono 4.8-api reference assemblies. Protocol/ApiCheck.cs rejects the single-char Split call seen in alpha 4. Protocol/RenderCheck.cs exercises the compiled assembly with synthetic data using Mono/Xvfb, compares every button after different background fills, and draws 24 overlay variants. Run separately on an isolated development desktop, not with a live mic. Protocol and controller tests passed. Windows itself was not available for testing.

Alpha 6: Protocol/PanelCheck.cs uses the mock server on 127.0.0.1:18455 and a simulated key reader. The dashboard remained selected after connect, reconnect, missing source and incorrect password. All five OBS modes passed independent Discord key indicator checks. Native Windows and live Discord untested.

Separate English and Russian packages were rebuilt from alpha.6. Both editions passed the controller, API compatibility and mock OBS protocol tests. Each language was selected at build time. Physical Windows device and game testing remains outstanding for these repackaged builds.
