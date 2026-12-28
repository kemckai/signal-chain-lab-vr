# Signal Chain Lab VR (HTC Vive)

The original Spectacles AR lens lives at [kemckai/signal-chain-lab](https://github.com/kemckai/signal-chain-lab).

Fully virtual studio for the **original HTC Vive (2016)**: SteamVR, Lighthouse base stations, Vive wand controllers, Windows PC. The Vive front camera is too low-res for passthrough, so this is VR, not AR.

This repository is the standalone HTC Vive project. The Spectacles / Lens Studio app is in [signal-chain-lab](https://github.com/kemckai/signal-chain-lab).

The board is the same three pedals as the Lens:

- **Dunlop Cry Baby** wah (starts on the right, nearest the guitar jack)
- **Death By Audio Fuzz War**
- **IdiotBox** momentary delay (starts last in the chain)

Default order: `Guitar → Wah → Fuzz War → Delay → Amp`.

## Requirements

- Windows 10/11 PC with a GPU that can run the original Vive
- Steam and **SteamVR**
- Original HTC Vive, two Lighthouse base stations, two Vive wands
- **Unity 6.3 LTS** (`6000.3.31f1` or another 6000.3.x). Unity 6.0+ can open the project; Hub may offer to upgrade the patch version.
- Unity modules: **Windows Build Support (Mono)**
- Optional, for live playing: a USB audio interface or sound card with an instrument / Hi-Z / line input, plus headphones or monitors on that same PC

SteamVR must be the OpenXR runtime:

1. Open SteamVR.
2. SteamVR menu → **Settings → OpenXR**.
3. Click **Set SteamVR as OpenXR runtime**.

## Open the project

1. Install Unity Hub and Unity **6000.3.31f1** (or your existing Unity 6.3 editor).
2. In Unity Hub: **Add → Add project from disk** and choose `SignalChainLabVR`.
3. Wait for Package Manager to import OpenXR, XR Interaction Toolkit, Input System, and glTFast.
4. Open `Assets/Scenes/Studio.unity`.
5. Menu: **Signal Chain Lab VR → Configure OpenXR + Vive**. Confirm:
   - **Edit → Project Settings → XR Plug-in Management → Windows**: OpenXR is enabled
   - **OpenXR → Interaction Profiles**: **HTC Vive Controller Profile** is enabled
   - **Player → Active Input Handling**: **Both**

## Run in the Editor with the headset

1. Put on the Vive, start SteamVR, confirm both wands are tracked.
2. In Unity, press **Play**. The Game view should show the headset view.
3. If the studio is offset, press either wand **Menu** button, or the **Recenter** HUD button.

Without a headset, Play still builds the studio. Use WASD to move, hold right mouse to look, left click to stomp, drag a pedal to reorder, mouse wheel to turn knobs.

## Play with a real instrument

The Vive PC can take a guitar, bass, or other instrument from a sound card or USB interface. Unity sees those inputs as recording devices.

### Windows setup

1. Plug the interface into the Vive PC.
2. Plug the instrument into the interface **instrument / Hi-Z / Input 1** jack. A passive guitar needs Hi-Z or a DI; a line-level keyboard can use line in.
3. Windows: **Settings → System → Sound → Input**. Select the interface, not the Vive or a webcam mic.
4. Set the interface sample rate to **48000 Hz** if the driver allows it.
5. Turn **direct monitoring off** on the interface (or keep it low). Otherwise you hear the dry guitar mixed with the delayed Unity chain.
6. Listen on headphones or monitors connected to the **same PC**. The Vive HDMI audio is not required; Windows default output is fine.
7. In the app, choose **Loop / Instrument**, then **Next Input** until the status line shows the interface name. Use **Gain + / −** if the guitar is too quiet or clipping.

The app prefers names like Focusrite, Scarlett, Behringer UMC, Steinberg, MOTU, PreSonus, and inputs labeled Line In / Instrument. It skips Stereo Mix and headset mics when a better device is present.

Live input uses Unity’s `Microphone` API. That is the built-in path for a Windows recording device. Latency depends on the interface driver and the Unity DSP buffer (the app requests a 256-sample buffer). Exclusive-mode ASIO is not used.

If no device appears:

- Unplug and replug the interface, then click **Next Input**
- Allow desktop apps to use the microphone: Windows **Privacy → Microphone**
- Close other apps that have exclusive control of the interface (some DAWs)

The built-in dry guitar loop still works with no interface.

## Wand controls

| Input | Action |
| --- | --- |
| **Grip** | Grab a pedal and drop it on another slot to reorder the chain |
| **Trigger** | Stomp: Wah and Fuzz War toggle; Delay is momentary while held |
| **Touchpad** | Turn knobs: Fuzz gain, Delay time/mix, Wah sweep |
| **Wand tilt** while pointing at the Cry Baby | Wah rocker |
| **Menu** | Recenter |
| HUD **Reset Board** | Restore default order and knob values |
| HUD **Board on Table / Floor** | Seated table height or standing floor board |
| HUD **Seated / Room-scale** | Device vs floor tracking |

Room-scale: walk around the board. Seated: use **Seated** plus **Board on Table**.

## Audio chain

Guitar loop or live instrument → pedals **in slot order** → amp.

- Wah: swept resonant band-pass
- Fuzz War: high-gain clip
- Delay: feedback delay

Reordering changes the tone (wah into fuzz is not the same as fuzz into wah).

## Build a Windows .exe

### From the Editor

1. **File → Build Settings → Windows**.
2. Confirm `Studio` is in the scene list.
3. **Build** and choose an output folder.
4. Run `SignalChainLabVR.exe` with SteamVR already running.

Or use **Signal Chain Lab VR → Build Windows EXE**.

### From the command line (Windows)

```bat
"C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath "%CD%\SignalChainLabVR" -executeMethod SignalChainLabVR.Editor.WindowsPlayerBuild.BuildWindows -buildOutput Builds\Windows\SignalChainLabVR.exe -logFile vr-build.log
```

`scripts/build-windows.ps1` wraps the same call.

### GitHub Actions

`.github/workflows/vr-vive-windows.yml` builds with [game-ci](https://game.ci/docs/github/builder/). Add these repository secrets first:

- `UNITY_LICENSE` — contents of your Unity `.ulf` license file
- `UNITY_EMAIL`
- `UNITY_PASSWORD`

Then run the **Signal Chain Lab VR Windows** workflow and download the `SignalChainLabVR-Windows` artifact. Until those secrets exist, the workflow skips the Unity build instead of failing the pull request.

This cloud VM has no Unity license, so a Windows player was not produced here.

## Owner checklist (original Vive)

1. Install SteamVR, pair the 2016 Vive, set SteamVR as the OpenXR runtime.
2. Open `SignalChainLabVR` in Unity 6.3, run **Configure OpenXR + Vive**.
3. Start SteamVR, press Play, confirm the studio appears in the headset.
4. Grip-drag a pedal to another slot. Confirm cables and tone change.
5. Trigger-stomp Fuzz War and Wah. Hold trigger on the Delay.
6. Point at the Cry Baby and tilt the wand to rock the wah.
7. Touchpad on the Fuzz War to change gain.
8. Plug the instrument into the sound card, choose **Loop / Instrument**, pick the interface, play.
9. Try **Board on Floor** standing and **Seated** at the table. Press Menu to recenter.
10. Build a Windows exe if you want to run without the Editor.

## What still needs a real Vive

Headset tracking, wand grip/trigger/touchpad feel, SteamVR OpenXR, room-scale vs seated height, live interface latency, and Windows microphone permissions can only be confirmed on the owner’s PC.
