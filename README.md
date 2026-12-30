# Duck Dodgers — native PC recompilation

[Development roadmap](ROADMAP.md) · [Windows CI](https://github.com/PercAngle312/Duck-recomp/actions) · [Portable ROM setup](docs/ROM-SETUP.md)

## Windows x64 build

[Download Duck-Dodgers-PC.zip](https://github.com/PercAngle312/Duck-recomp/raw/refs/heads/main/Duck-Dodgers-PC.zip)

Extract the entire ZIP to a writable folder and run **DuckLauncher.exe**.
In Settings, select your own USA multilingual 16 MiB big-endian .z64 game file and press Play.
Keep DuckDodgers.exe and the DLLs together. See PLAY.txt for controls and requirements.

The Mods tab includes screen-space ray-traced contact shadows, on-demand virtual 4K texture upscaling and RT64 replacement pack support. The guide starts hidden. Press F6 to show it.
The ZIP includes the compiled Windows runtime. The ROM, user settings, saves and translated game source are excluded.

SHA-256 `47c550d8af076dbc896b7d928b06824b0823e0f32c476ea85451ba67d6d5b7a4`

## Public source checkpoint

The source tree below predates this binary and cannot rebuild the full game on its own.

## Verified on Windows Server 2022

- Native Win32 dual RDRAM aliasing and the imported Phase 11 mapper, including coherent 8 MiB views and cleanup
- Graphics option parsing and controller button translation
- Windows executable-relative portable save folder handling
- Automatic recognition of exactly one correctly structured 16 MiB big-endian `.z64` file in `roms/` (test uses synthetic data, **not** the actual game)

**[CMake / Release 6/6 passing CI run](https://github.com/PercAngle312/Duck-recomp/actions/runs/40166192168)**

The Linux reference build previously reached the opening menus and 3D scene with Lavapipe. Full campaign validation is pending.

## Source import

`port/runtime` contains source-level Windows mapper, graphics, controller, save path and ROM locator components from / inspired by the recovered Phase 11 checkpoint. `port/tests` contains the associated Windows regression tests. `scripts/package-release.ps1` stages a future portable ZIP **only after** a real `DuckDodgers.exe` is available. `game/` remains a missing full-game source integration target; translated proprietary game code and ROM are not committed here.

## Copyright and release constraints

Never commit game ROMs, extracted game assets, EEPROM saves or proprietary game payloads. The launcher should request the user-supplied ROM locally and validate it. Release ZIPs should contain only materials that can legally be redistributed, along with required licenses. A complete dependency and clean-machine test is required before describing the Windows package as standalone.
