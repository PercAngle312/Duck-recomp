# Windows renderer mods

These source patches accompany the [launcher](../launcher/). They target
the Windows x64 MinGW port and Vulkan. They require a compatible native game
runtime. No translated game payload, ROM, texture rip or save is included.

1. Check out RT64 at d9817c68ffd7328cd0af383af124971489366e18 with its submodules.
   From that checkout use `git apply --check /path/to/rt64-windows.patch`
   followed by `git apply /path/to/rt64-windows.patch`. This includes the
   Windows DXC build changes and scratch-storage fixes for the affected files.
2. Apply pc-backend.patch from the compatible Windows host root containing
   runtime/pc_backend.cpp. The host needs platform_paths.h, SDL and the
   DUCK_GRAPHICS_SETTINGS integration. This patch adds RT64 pack mounting
   after setup and both configurable stick dead zones.
3. Reconfigure CMake and rebuild RT64 and the game together. Rebuild the
   shaders too because the shared frame parameters changed. Place the
   launcher next to the rebuilt game. Enable effects in Mods before Play.

The renderer adjusts side masks and the final viewport for inset widescreen
gameplay. Original 4:3 rendering keeps the original framing. The 4K option
reconstructs textures during sampling. Hold F8 to bypass it temporarily.
The Windows build started and rendered at 2560 × 1440. Specific levels and
cutscenes still need visual checks.
