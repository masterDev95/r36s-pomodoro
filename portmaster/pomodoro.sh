#!/bin/bash

# PortMaster preamble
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
pck_filename="$GAMENAME.pck"
mono_data_dir="data_Visual Timer_linuxbsd_arm64"

# Logging
> "$GAMEDIR/log.txt" && exec > >(tee "$GAMEDIR/log.txt") 2>&1

# Create directory for save files
CONFDIR="$GAMEDIR/conf/"
$ESUDO mkdir -p "${CONFDIR}"

if [ ! -d "$GAMEDIR/$mono_data_dir" ] || [ ! -f "$GAMEDIR/$pck_filename" ]; then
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

# Expose the game's managed assemblies where the Mono runtime expects them.
mono_dir=/tmp/gdcs
$ESUDO mkdir -p "${mono_dir}/${mono_data_dir}"
$ESUDO touch "${mono_dir}/${godot_executable}"
if [ ! -x "$godot_dir/$godot_executable" ]; then
  pm_message "The Godot Mono runtime is missing $godot_executable."
  exit 1
fi
$ESUDO mount --bind "$godot_dir/$godot_executable" "$mono_dir/$godot_executable"
$ESUDO mount --bind "$GAMEDIR/$mono_data_dir" "$mono_dir/$mono_data_dir"

cd $GAMEDIR
$GPTOKEYB "$godot_executable" xbox360 &

# Start Westonpack and Godot
# Put CRUSTY_SHOW_CURSOR=1 after "env" if you need a mouse cursor
$ESUDO env CRUSTY_BLOCK_INPUT=1 \
$weston_dir/westonwrap.sh headless noop kiosk crusty_x11egl \
XDG_DATA_HOME=$CONFDIR $mono_dir/$godot_executable \
--resolution ${DISPLAY_WIDTH}x${DISPLAY_HEIGHT} -f \
--rendering-driver opengl3_es --audio-driver ALSA --main-pack "$GAMEDIR/$pck_filename"
#Clean up after ourselves
$ESUDO $weston_dir/westonwrap.sh cleanup
$ESUDO umount "$mono_dir/$mono_data_dir"
$ESUDO umount "$mono_dir/$godot_executable"
if [[ "$PM_CAN_MOUNT" != "N" ]]; then
    $ESUDO umount "${weston_dir}"
    $ESUDO umount "${godot_dir}"
fi
pm_finish
