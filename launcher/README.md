# Duck Dodgers Windows launcher

Build with Build.cmd or Build.ps1 using .NET Framework 4.8 on Windows x64.
Put DuckLauncher.exe beside a compatible DuckDodgers.exe and its runtime DLLs.
The launcher has one file picker under Settings for a user-supplied USA
multilingual .z64. It checks the 16 MiB file against the expected SHA-256.
You can also drop the ROM onto the window or put it in the roms folder.

Play at bottom left saves and starts the game. The right panel holds Settings
and Mods. Ctrl+Tab switches tabs. Ctrl+S saves. Esc returns to Settings.
View controls shows the button chart. In game the guide starts hidden.
Press F6 to toggle it or F7 to cycle layouts. F5 opens graphics settings
and F11 toggles fullscreen on a compatible runtime.

A local cover.png or cover.jpg overrides the default artwork. Put a
Cover.jpg beside Build.ps1 before compiling to embed a personal background.
The 1280 by 898 JPEG cover uses a viewport that hides console packaging.
Other images fill the window. Without artwork the launcher draws a star field.

## Integration

Preferences stay in launcher.json. Display settings share userdata/graphics.json
with the F5 panel. The game receives its ROM as one quoted argument.
The following environment variables apply to that game process only.

- DUCK_LEFT_ZONE and DUCK_RIGHT_ZONE specify stick dead zones from 0 to 50 percent.
- DUCK_TEXTURE_4K enables edge-aware virtual reconstruction of original sampled
  tiles up to 4096 pixels on the long side. It creates no offline texture pack.
- DUCK_PACKS lists selected RT64 pack basenames separated by a vertical bar.
  Put trusted .rtz, .zip or folders with rt64.json at the root in Mods and
  select Refresh. Imported replacements take precedence.

Mods start off and apply at launch. The game runtime must implement these
options. The launcher alone does not provide a game or graphics renderer.

Run Build.ps1 -Test for the settings, layout and pack checks. The optional
-Rom argument also tests SHA-256, process arguments, mod flags and two
mock launches. All test data goes to a temporary folder.
