# R36S Pomodoro

A lightweight Pomodoro-style timer built with Godot 4 and C# for the R36S handheld console.

The app focuses on a single-screen countdown interface with a circular progress ring, adjustable hour/minute/second duration, and simple controls designed for quick, distraction-free timing sessions.

## Features

- Adjustable timer length using hour, minute, and second wheels
- Circular countdown visualization
- Start/pause toggle and reset actions
- Quick duration changes while the timer is stopped
- R36S-friendly layout with large, readable controls
- Completion sound when the timer reaches zero

## Controls

The project is designed around the R36S gamepad layout, but the same behavior can be triggered from the on-screen logic and input actions.

- A button: start or pause the timer
- B button: reset the current timer to its selected duration
- Left / Right: switch between the hour, minute, and second wheels
- Up / Down: increase or decrease the selected wheel value
- L1 / R1: fine-tune the duration in quick steps

## Requirements

- Godot 4.7.2
- .NET SDK 8.0 or newer
- An R36S-compatible handheld or a local desktop environment to run the Godot project

## Installation

### On the R36S

1. Download the latest release from [GitHub Releases](https://github.com/masterDev95/r36s-pomodoro/releases).
2. Extract the release archive into the ports folder on your device:

```bash
/roms/ports
```

3. Launch the application from the R36S ports menu or launcher.

### From source

1. Clone the repository:

```bash
git clone https://github.com/masterDev95/r36s-pomodoro.git
cd r36s-pomodoro
```

2. Open the `project.godot` file in Godot 4.7.2.
3. Ensure the C# project is recognized by Godot.
4. Press Run to launch the project locally.

## Exporting for R36S

The `export-r36s.sh` script uses the `R36S` preset to export only the game pack and its C# assemblies, without shipping a Godot executable. It also assembles the PortMaster metadata and creates a ready-to-submit folder and ZIP. The launcher mounts the Godot Mono and .NET 8 runtimes supplied by PortMaster.

```bash
./export-r36s.sh
```

The resulting package is:

```text
build/
├── r36spomodoro.zip
└── r36spomodoro/
    ├── Pomodoro.sh
    ├── port.json
    ├── README.md
    ├── gameinfo.xml
    ├── screenshot.png
    ├── cover.png
    └── r36spomodoro/
        ├── r36spomodoro.pck
        ├── data_Visual Timer_linuxbsd_arm64/
        └── licenses/
```

The `build/r36spomodoro/` directory follows the PortMaster-New source layout and can be copied to `ports/r36spomodoro/`; its screenshot and cover are at the root. The ZIP is assembled separately for installation and testing, with only `Pomodoro.sh` at its root.

The Godot .NET executable must be available as `godot` on `PATH`. If it has another name or location, set `GODOT_BIN` when exporting, for example `GODOT_BIN=/path/to/godot ./export-r36s.sh`. The separate `Linux x86_64` preset remains available for desktop builds.

Generated files under `build/` are excluded from the project resources so previous exports are not embedded in the new PCK.

## Project structure

- `main.tscn` — main UI scene
- `assets/scripts/Main.cs` — scene coordination and UI rendering
- `assets/scripts/TimerManager.cs` — timer state machine and countdown behavior
- `assets/scripts/InputManager.cs` — gamepad and keyboard input handling
- `assets/scripts/WheelsContainer.cs` — custom hour/minute/second wheel controls
- `assets/scripts/TimerCircle.cs` — circular progress rendering
- `export_presets.cfg` — Godot export configuration for R36S builds

## License

The original game code and assets are licensed under the MIT License. See [LICENSE](LICENSE).
The Handjet typeface is separately licensed under the SIL Open Font License; its license is
included in the PortMaster package.
