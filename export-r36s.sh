#!/usr/bin/env bash
set -euo pipefail

project_dir="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)"
godot_bin="${GODOT_BIN:-godot}"

if ! command -v "$godot_bin" >/dev/null 2>&1; then
  printf 'Godot executable not found: %s\nSet GODOT_BIN to the Godot .NET executable.\n' "$godot_bin" >&2
  exit 1
fi

build_dir="$project_dir/build"
package_dir="$build_dir/r36spomodoro"
output_dir="$package_dir/r36spomodoro"
archive_path="$build_dir/r36spomodoro.zip"
mono_publish_dir="$project_dir/.godot/mono/temp/bin/ExportRelease/linux-arm64"
mono_data_dir="data_Visual Timer_linuxbsd_arm64"

rm -rf "$output_dir"
rm -f "$package_dir/Pomodoro.sh" "$package_dir/pomodoro.sh" \
  "$package_dir/port.json" "$package_dir/README.md" \
  "$package_dir/gameinfo.xml" "$package_dir/screenshot.png"
mkdir -p "$output_dir"
"$godot_bin" --headless --path "$project_dir" --export-pack "R36S" "$output_dir/r36spomodoro.pck"

if [[ ! -f "$mono_publish_dir/Visual Timer.dll" ]]; then
  printf 'Godot did not generate the R36S C# assemblies in %s\n' "$mono_publish_dir" >&2
  exit 1
fi

rm -rf "$output_dir/$mono_data_dir"
mkdir -p "$output_dir/$mono_data_dir"
cp -a "$mono_publish_dir/." "$output_dir/$mono_data_dir/"
find "$output_dir/$mono_data_dir" -type f -exec chmod 644 -- {} +
if [[ -f "$output_dir/$mono_data_dir/createdump" ]]; then
  chmod 755 "$output_dir/$mono_data_dir/createdump"
fi
rm -rf "$output_dir/licenses"
mkdir -p "$output_dir/licenses"
cp "$project_dir/assets/fonts/Handjet/OFL.txt" "$output_dir/licenses/Handjet-OFL.txt"
cp "$project_dir/LICENSE" "$output_dir/licenses/LICENSE.r36spomodoro.txt"

cp "$project_dir/portmaster/port.json" "$package_dir/port.json"
cp "$project_dir/portmaster/README.md" "$package_dir/README.md"
cp "$project_dir/portmaster/gameinfo.xml" "$package_dir/gameinfo.xml"
cp "$project_dir/portmaster/screenshot.png" "$package_dir/screenshot.png"
install -D -m 644 "$project_dir/portmaster/pomodoro.sh" "$package_dir/Pomodoro.sh"

rm -f "$output_dir/r36spomodoro.arm64" "$output_dir/pomodoro.arm64" "$archive_path"
release_dir="$(mktemp -d "$build_dir/.r36spomodoro-release.XXXXXX")"
trap 'rm -rf "$release_dir"' EXIT
mkdir -p "$release_dir/r36spomodoro"
install -m 644 "$package_dir/Pomodoro.sh" "$release_dir/Pomodoro.sh"
cp "$package_dir/port.json" "$package_dir/README.md" \
  "$package_dir/gameinfo.xml" "$release_dir/r36spomodoro/"
cp -a "$output_dir/." "$release_dir/r36spomodoro/"
cp "$package_dir/screenshot.png" "$release_dir/r36spomodoro/screenshot.png"
(
  cd "$release_dir"
  zip -qr "$archive_path" Pomodoro.sh r36spomodoro
)

printf 'PortMaster package created: %s\n' "$archive_path"
