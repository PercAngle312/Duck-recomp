<p align="center">
  <img src="docs/duck-orbit.svg" alt="Duck Dodgers Recompiled" width="100%">
</p>

<p align="center">
  <strong>The 24½th century, now running natively on Windows.</strong><br>
  A fan-made PC recompilation of <em>Duck Dodgers Starring Daffy Duck</em> for Nintendo 64.
</p>

<p align="center">
  <img alt="Windows x64" src="https://img.shields.io/badge/Windows-x64-458BFF?style=flat-square&amp;labelColor=161E38">
  <img alt="Graphics via RT64 and Vulkan" src="https://img.shields.io/badge/RT64-Vulkan-FF745E?style=flat-square&amp;labelColor=161E38">
  <img alt="Built with N64Recomp" src="https://img.shields.io/badge/Built_with-N64Recomp-FFC866?style=flat-square&amp;labelColor=161E38">
  <img alt="Xbox, PS5 and keyboard" src="https://img.shields.io/badge/Input-Xbox_·_PS5_·_Keyboard-87DFCB?style=flat-square&amp;labelColor=161E38">
</p>

<p align="center">
  <a href="https://github.com/PercAngle312/Duck-recomp/raw/refs/heads/main/Duck-Dodgers-PC.zip"><img alt="Download the Windows x64 ZIP" src="https://img.shields.io/badge/↓%20Download%20for%20Windows-ZIP%20%C2%B7%20x64-203261?style=for-the-badge&amp;labelColor=1961C3"></a>
</p>

<p align="center">
  <a href="#quick-start">Quick start</a> · <a href="#mods">Mods</a> · <a href="ROADMAP.md">Roadmap</a> · <a href="https://github.com/PercAngle312/Duck-recomp/issues">Report a bug</a>
</p>

## Quick start

The Windows ZIP above includes the launcher redraw fix, background ROM checks and widescreen border adjustments. Ray tracing has been removed. The older v0.1.0 release remains available separately.

Bring your own **USA multilingual** cartridge dump in big-endian `.z64` format (16 MiB). The download includes the launcher, game executable and runtime libraries. The ROM is separate.

1. Extract [Duck-Dodgers-PC.zip](https://github.com/PercAngle312/Duck-recomp/raw/refs/heads/main/Duck-Dodgers-PC.zip) to a writable folder. Keep the files together.
2. Open **DuckLauncher.exe** and choose your ROM under **Settings → Game file**. You can also drag the file onto the launcher.
3. Set your resolution and press **Play**.

> Updating? Back up `userdata` and `launcher.json` first. Your saves live in `userdata/saves` by default.

## Mods

Open **Mods** beside Settings. Enable **4K textures** or select a texture pack, then press Play. Hold **F8** to compare the built-in filter with the original textures.

| Option | What changes |
| --- | --- |
| **4K textures** | Upscales original textures as you play, up to 4096 pixels on the long edge. For 2160p rendering, also select **9×** internal resolution. |
| **Texture packs** | Drop an RT64 `.rtz`, `.zip` or folder with `rt64.json` at its root into `Mods`. Select **Refresh** and check the pack. |

## In game

| Key | Action |
| --- | --- |
| <kbd>F5</kbd> | Open graphics settings |
| <kbd>F6</kbd> | Show or hide the button guide |
| <kbd>F7</kbd> | Cycle Xbox, PS5 and keyboard layouts |
| <kbd>F8</kbd> | Hold to bypass the 4K filter |
| <kbd>F11</kbd> | Toggle fullscreen |

The guide starts hidden. **View controls** in the launcher shows the full layout before you play.

<details>
<summary><strong>Windows requirements and download checksum</strong></summary>

Windows x64 with VirtualAlloc2 support, Vulkan graphics drivers, .NET Framework 4.8 and the Visual C++ 2015–2022 x64 runtime. See `PLAY.txt` in the ZIP for controller mappings and troubleshooting.

**ZIP SHA-256**

`4ce077bbafa449ccb60b22076330af92e1be8b5a6a0f9b3e4032b86d6000892a`

</details>

<details>
<summary><strong>Source, build status and integration</strong></summary>

The [launcher source and tests](launcher/README.md) and [renderer patches](mods/README.md) accompany the current download. The rest of the public source predates this build. It covers memory mapping, graphics settings, controller input, saves and ROM discovery. Rebuilding the complete game requires additional translated source. Full campaign verification is still pending.

[Runtime](port/runtime) · [Regression tests](port/tests) · [Windows CI results](https://github.com/PercAngle312/Duck-recomp/actions/runs/40166192168) · [Project metadata](.recomp.json) · [Launcher setup](launcher/setup.json)

Keep ROMs, extracted game assets, saves and proprietary game payloads out of contributions.

</details>
