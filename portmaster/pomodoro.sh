#!/bin/bash

XDG_DATA_HOME=${XDG_DATA_HOME:-$HOME/.local/share}
if [ -d "/opt/system/Tools/PortMaster/" ]; then
  controlfolder="/opt/system/Tools/PortMaster"
elif [ -d "/opt/tools/PortMaster/" ]; then
  controlfolder="/opt/tools/PortMaster"
elif [ -d "$XDG_DATA_HOME/PortMaster/" ]; then
  controlfolder="$XDG_DATA_HOME/PortMaster"
else
  controlfolder="/roms/ports/PortMaster"
fi
source $controlfolder/control.txt
[ -f "${controlfolder}/mod_${CFW_NAME}.txt" ] && source "${controlfolder}/mod_${CFW_NAME}.txt"
get_controls

# Adjust these to your paths and desired godot version
GAMENAME="r36spomodoro"
GAMEDIR=/$directory/ports/r36spomodoro
godot_runtime="godot_4.7.1.mono"
godot_executable="godot471.mono.$DEVICE_ARCH"
dotnet_runtime="dotnet-8.0.12"
dotnet_dir=/tmp/dotnet8
dotnet_hostfxr_dir="$dotnet_dir/host/fxr/8.0.12"
dotnet_runtime_dir="$dotnet_dir/shared/Microsoft.NETCore.App/8.0.12"
pck_filename="$GAMENAME.pck"
mono_data_dir="data_Visual Timer_linuxbsd_arm64"

# Logging
> "$GAMEDIR/log.txt" && exec > >(tee "$GAMEDIR/log.txt") 2>&1

# Create directory for save files
CONFDIR="$GAMEDIR/conf/"
$ESUDO mkdir -p "${CONFDIR}"

if [ ! -f "$GAMEDIR/$mono_data_dir/Visual Timer.dll" ] || [ ! -f "$GAMEDIR/$pck_filename" ]; then
  pm_message "The Godot C# export is incomplete. Re-export the game before launching it."
  exit 1
fi

# Mount Weston runtime
weston_dir=/tmp/weston
$ESUDO mkdir -p "${weston_dir}"
weston_runtime="weston_pkg_0.2"
if [ ! -f "$controlfolder/libs/${weston_runtime}.squashfs" ]; then
  if [ ! -f "$controlfolder/harbourmaster" ]; then
    pm_message "This port requires the latest PortMaster to run, please go to https://portmaster.games/ for more info."
    sleep 5
    exit 1
  fi
  $ESUDO $controlfolder/harbourmaster --quiet --no-check runtime_check "${weston_runtime}.squashfs"
fi
if [[ "$PM_CAN_MOUNT" != "N" ]]; then
    $ESUDO umount "${weston_dir}"
fi
$ESUDO mount "$controlfolder/libs/${weston_runtime}.squashfs" "${weston_dir}"

# Mount Godot Mono runtime
godot_dir=/tmp/godot
$ESUDO mkdir -p "${godot_dir}"
if [ ! -f "$controlfolder/libs/${godot_runtime}.squashfs" ]; then
  if [ ! -f "$controlfolder/harbourmaster" ]; then
    pm_message "This port requires the latest PortMaster to run, please go to https://portmaster.games/ for more info."
    sleep 5
    exit 1
  fi
  $ESUDO $controlfolder/harbourmaster --quiet --no-check runtime_check "${godot_runtime}.squashfs"
fi
if [[ "$PM_CAN_MOUNT" != "N" ]]; then
    $ESUDO umount "${godot_dir}"
fi
$ESUDO mount "$controlfolder/libs/${godot_runtime}.squashfs" "${godot_dir}"

# Mount the .NET runtime required by Godot Mono.
if [ ! -f "$controlfolder/libs/${dotnet_runtime}.squashfs" ]; then
  if [ ! -f "$controlfolder/harbourmaster" ]; then
    pm_message "This port requires the latest PortMaster to run, please go to https://portmaster.games/ for more info."
    sleep 5
    exit 1
  fi
  $ESUDO $controlfolder/harbourmaster --quiet --no-check runtime_check "${dotnet_runtime}.squashfs"
fi
$ESUDO mkdir -p "$dotnet_dir"
if [[ "$PM_CAN_MOUNT" != "N" ]]; then
  $ESUDO umount "$dotnet_dir"
fi
if ! $ESUDO mount "$controlfolder/libs/${dotnet_runtime}.squashfs" "$dotnet_dir"; then
  pm_message "Could not mount the .NET 8 runtime."
  exit 1
fi
if [ ! -f "$dotnet_hostfxr_dir/libhostfxr.so" ] || [ ! -f "$dotnet_runtime_dir/libcoreclr.so" ]; then
  pm_message "The mounted .NET 8 runtime is missing hostfxr or CoreCLR."
  $ESUDO umount "$dotnet_dir"
  exit 1
fi

export DOTNET_ROOT="$dotnet_dir"
export DOTNET_ROOT_ARM64="$dotnet_dir"
dotnet_ld_library_path="$dotnet_hostfxr_dir:$dotnet_runtime_dir:$dotnet_dir${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
if ! DOTNET_ROOT="$dotnet_dir" DOTNET_ROOT_ARM64="$dotnet_dir" \
  LD_LIBRARY_PATH="$dotnet_ld_library_path" "$dotnet_dir/dotnet" --list-runtimes; then
  pm_message "The mounted .NET 8 runtime could not be started. Check log.txt."
  $ESUDO umount "$dotnet_dir"
  exit 1
fi

# Expose the game's managed assemblies where the Mono runtime expects them.
mono_dir=/tmp/gdcs
mono_data_path="${mono_dir}/${mono_data_dir}"
$ESUDO rm -rf "$mono_data_path"
$ESUDO mkdir -p "$mono_data_path"
for managed_file in "$GAMEDIR/$mono_data_dir"/*; do
  [ -f "$managed_file" ] || continue
  if ! $ESUDO ln -s "$managed_file" "$mono_data_path/${managed_file##*/}"; then
    pm_message "Could not stage the game's managed assemblies."
    $ESUDO rm -rf "$mono_data_path"
    exit 1
  fi
done
for runtime_library in "$dotnet_hostfxr_dir"/*.so "$dotnet_runtime_dir"/*.so; do
  [ -f "$runtime_library" ] || continue
  if ! $ESUDO ln -s "$runtime_library" "$mono_data_path/${runtime_library##*/}"; then
    pm_message "Could not expose the .NET runtime libraries to Godot."
    $ESUDO rm -rf "$mono_data_path"
    exit 1
  fi
done
if ! $ESUDO ln -s "$dotnet_dir/shared" "$mono_data_path/shared"; then
  pm_message "Could not expose the .NET shared frameworks to Godot."
  $ESUDO rm -rf "$mono_data_path"
  exit 1
fi
$ESUDO touch "${mono_dir}/${godot_executable}"
if [ ! -x "$godot_dir/$godot_executable" ]; then
  pm_message "The Godot Mono runtime is missing $godot_executable."
  exit 1
fi
$ESUDO mount --bind "$godot_dir/$godot_executable" "$mono_dir/$godot_executable"

cd $GAMEDIR
$GPTOKEYB "$godot_executable" xbox360 &

pm_platform_helper "$mono_dir/$godot_executable"

# Start Westonpack and Godot
# Put CRUSTY_SHOW_CURSOR=1 after "env" if you need a mouse cursor
$ESUDO env CRUSTY_BLOCK_INPUT=1 \
DOTNET_ROOT="$dotnet_dir" DOTNET_ROOT_ARM64="$dotnet_dir" \
LD_LIBRARY_PATH="$dotnet_ld_library_path" \
$weston_dir/westonwrap.sh headless noop kiosk crusty_x11egl \
DOTNET_ROOT="$dotnet_dir" DOTNET_ROOT_ARM64="$dotnet_dir" \
XDG_DATA_HOME=$CONFDIR \
$mono_dir/$godot_executable --verbose \
--resolution ${DISPLAY_WIDTH}x${DISPLAY_HEIGHT} -f \
--rendering-driver opengl3_es --audio-driver ALSA --main-pack "$GAMEDIR/$pck_filename"
#Clean up after ourselves
$ESUDO $weston_dir/westonwrap.sh cleanup
$ESUDO umount "$dotnet_dir"
$ESUDO umount "$mono_dir/$godot_executable"
$ESUDO rm -rf "$mono_data_path"
if [[ "$PM_CAN_MOUNT" != "N" ]]; then
    $ESUDO umount "${weston_dir}"
    $ESUDO umount "${godot_dir}"
fi
pm_finish
