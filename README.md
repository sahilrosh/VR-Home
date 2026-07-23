# VR Home

**Sustainable Smart Cities & Urban Innovation** — a digital twin of a studio apartment / house that connects a physical mini smart-home model to an immersive VR experience built with **Unity** and **C#**.

VR Home lets you revisit your living space virtually while staying connected to what is happening in the real world. Toggle lights and fans from a VR headset, or from any phone or laptop browser — without carrying the headset around.

---

## Demo

### Full walkthrough

Main demo — VR Home digital twin in action (1.5× speed):

![VR Home main demo](docs/demo/demo-main.gif)

### Light and Fan control using web-page

![VR Home project overview](docs/demo/demo-overview.gif)

### Room tours

| Green Room | Blue Room | Pink Room |
|:---:|:---:|:---:|
| ![Green room](docs/demo/room-green.gif) | ![Blue room](docs/demo/room-blue.gif) | ![Pink room](docs/demo/room-red.gif) |

---

## Problem We Are Solving

| Challenge | How VR Home helps |
|---|---|
| **Homesickness** | Revisit a faithful 3D model of your apartment or house in VR, so you can feel present in your own space even when you are far away. |
| **Travel anxiety** | Wondering whether you left the lights or fans on? The digital twin stays synced with the physical mini model, so you can check and control devices remotely. |
| **Power outages** | If the real smart home loses power, the ESP32 goes offline. The VR app detects the lost connection and notifies you — you can still explore the 3D space, but electrical controls are disabled until the twin reconnects. |

---

## How It Works

VR Home is a **digital twin**: a virtual copy of a physical space that mirrors live device state in both directions.

```
┌─────────────────────┐         Wi-Fi (ESP32 AP)         ┌──────────────────────┐
│  Physical mini model │  ◄──── HTTP /status, /toggle ───► │  Unity VR experience │
│  ESP32 + LEDs + fans │                                   │  3D apartment + XR   │
└─────────────────────┘                                   └──────────────────────┘
           ▲                                                          ▲
           │                                                          │
           └──────────── Web dashboard (phone / laptop) ──────────────┘
                    http://192.168.4.1
```

### Physical layer (mini model)

A scaled-down version of the apartment uses real electronics to represent home devices:

- **ESP32** — connects to Wi-Fi, runs a MicroPython web server, and exposes a REST-like API.
- **LEDs** — stand in for room lights (hall, bedroom 1, bedroom 2). State is binary: `0` = off, `1` = on.
- **DC motors (via L298N driver)** — stand in for ceiling fans. Spinning = on, stopped = off.

The ESP32 reads and drives GPIO pins, then publishes device state as JSON so Unity and the web UI always see the same values.

### Digital twin layer (Unity + VR)

The Unity scene is a 3D reconstruction of the apartment. Each light and fan is bound to an ESP32 device ID:

| Device ID | Physical hardware | Virtual behavior |
|---|---|---|
| `hall` | Hall LEDs (GPIO 2) | Room light on/off |
| `bed1` | Bedroom 1 LEDs (GPIO 4) | Room light on/off |
| `bed2` | Bedroom 2 LEDs (GPIO 5) | Room light on/off |
| `fan1` | Fan 1 motor (GPIO 13/14) | Fan blades spin / stop |
| `fan2` | Fan 2 motor (GPIO 21/22) | Fan blades spin / stop |

**Sync flow:**

1. `Esp32Client` polls `GET /status` every 0.5 s and receives JSON like `{ "hall": 1, "bed1": 0, ... }`.
2. `DigitalTwinManager` applies that state to every `TwinDeviceBinding` in the scene (lights, spinning fans, indicators).
3. When you flip a switch in VR (`TwinSwitchInteractable`), Unity sends `GET /toggle?device=<name>&state=<0|1>` to the ESP32, which updates the physical model and returns updated status.

Changes made on the web dashboard propagate to VR on the next poll. Changes made in VR propagate to the physical model immediately.

### Web control (no headset required)

When the ESP32 boots, it creates a Wi-Fi access point:

| Setting | Value |
|---|---|
| SSID | `ESP32-LED-Controller` |
| Password | `password123` |
| IP address | `192.168.4.1` (default AP address) |

Connect any phone or laptop to that network and open **http://192.168.4.1** in a browser. A Smart Home Dashboard lets you toggle every light and fan without wearing the VR headset — useful when you are traveling and only have your phone.

**API endpoints** (used by both Unity and the web UI):

| Endpoint | Description |
|---|---|
| `GET /` | HTML control dashboard |
| `GET /status` | JSON device states (`hall`, `bed1`, `bed2`, `fan1`, `fan2`) |
| `GET /toggle?device=<id>&state=<0\|1>` | Turn a device on or off |

### Power outage / offline mode

The ESP32 needs power and Wi-Fi to stay online. If the real smart home loses electricity:

1. The ESP32 shuts down and stops responding to `/status`.
2. Unity's `Esp32Client` marks the connection as **offline** (`IsConnected = false`).
3. The user sees a notification that the digital twin is disconnected.
4. **View-only mode** — you can still walk through and revisit the 3D apartment in VR, but switches and device controls are disabled until the ESP32 comes back online.

This keeps the "revisit your space" experience available even when live control is not.

---

## Features

- **Immersive VR exploration** — walk through a 3D apartment using XR Interaction Toolkit (Meta Quest / OpenXR).
- **Two-way digital twin sync** — physical model, VR scene, and web dashboard share one source of truth.
- **Wall switches in VR** — interact with switches via XR controllers or mouse (desktop testing).
- **Remote web control** — manage lights and fans from a browser while traveling.
- **Connection awareness** — offline detection when the ESP32 is unreachable (e.g., power outage).
- **Debug panel** — on-screen controls for testing without VR hardware.

---

## Project Structure

```
VRHome/
├── Assets/
│   ├── Scenes/              # title screen + main apartment scene
│   ├── Scripts/
│   │   ├── DigitalTwin/     # ESP32 client, manager, device bindings, VR switches
│   │   └── UI/              # title screen navigation
│   ├── pyesp32/             # MicroPython firmware (boot.py, main.py)
│   ├── SocketsAndSwitches/  # 3D assets (switches, sockets, textures)
│   └── XR/                  # XR / OpenXR configuration
├── ProjectSettings/
├── Packages/                # Unity package manifest
└── README.md
```

### Key scripts

| Script | Role |
|---|---|
| `Esp32Client.cs` | HTTP client — polls `/status`, sends `/toggle` requests |
| `DigitalTwinManager.cs` | Keeps Unity scene in sync with ESP32; routes VR toggles |
| `TwinDeviceBinding.cs` | Drives lights, fan rotation, and indicators from device state |
| `TwinSwitchInteractable.cs` | VR / mouse-interactive wall switches |
| `DigitalTwinDebugUI.cs` | Desktop debug panel for connection status and toggles |
| `pyesp32/main.py` | ESP32 web server, GPIO control, and HTML dashboard |
| `pyesp32/boot.py` | Wi-Fi access point setup on boot |

---

## Getting Started

### Requirements

- **Unity** 2022.3 LTS (tested with 2022.3.62f1)
- **VR headset** with OpenXR support (e.g., Meta Quest) — optional for desktop testing
- **ESP32** board flashed with MicroPython
- Physical components: LEDs, L298N motor driver, DC motors, wiring

### 1. Flash the ESP32

Copy the firmware files from `Assets/pyesp32/` to the ESP32:

- `boot.py` — starts the Wi-Fi access point on boot
- `main.py` — runs the web server on port 80

Use `download.py` or any MicroPython file transfer tool to deploy the scripts.

### 2. Wire the hardware

GPIO mapping (defined in `main.py`):

| Device | GPIO pin(s) |
|---|---|
| Hall light | 2 |
| Bedroom 1 light | 4 |
| Bedroom 2 light | 5 |
| Fan 1 (L298N IN1/IN2) | 13, 14 |
| Fan 2 (L298N IN3/IN4) | 21, 22 |

### 3. Connect and verify

1. Power on the ESP32.
2. Join Wi-Fi network **ESP32-LED-Controller** (password: `password123`).
3. Open **http://192.168.4.1** — confirm lights and fans respond from the dashboard.

### 4. Run the Unity project

1. Open the project in Unity 2022.3.
2. Open `Assets/Scenes/SampleScene.unity` (or launch from the title screen scene).
3. Ensure your PC or VR headset is on the same ESP32 Wi-Fi network.
4. Press Play — the scene polls the ESP32 and syncs device states automatically.

For desktop testing without VR, enable the debug panel on `DigitalTwinDebugUI`.

---

## Tech Stack

| Layer | Technology |
|---|---|
| VR / 3D | Unity 2022.3, C#, XR Interaction Toolkit, OpenXR |
| Embedded | ESP32, MicroPython |
| Networking | Wi-Fi AP mode, HTTP (REST-like GET endpoints) |
| Hardware | LEDs, DC motors, L298N motor driver |

---

## Contributing & Git

This is a standard Unity project. Do **not** commit generated folders (`Library/`, `Temp/`, `Logs/`, build outputs). See `.gitignore` for the full list.

Tracked source: `Assets/`, `ProjectSettings/`, `Packages/manifest.json`, `Packages/packages-lock.json`.

Expected repository size after ignoring generated files: **~300 MB** (mostly 3D textures and assets).

---

## License

Academic / educational project — Sustainable Smart Cities & Urban Innovation.
