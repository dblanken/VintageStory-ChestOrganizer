#!/usr/bin/env bash
# Builds both mods into Releases/. With --install, the add-on is also put in the
# game's Mods folder, replacing any other version of it. Other arguments go to Cake.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")"

install=false
args=()
for arg in "$@"; do
    if [[ $arg == --install ]]; then
        install=true
    else
        args+=("$arg")
    fi
done

dotnet run --project ./ZZCakeBuild/CakeBuild.csproj -- "${args[@]}"

if $install; then
    mods="${VINTAGE_STORY_DATA:-${XDG_CONFIG_HOME:-$HOME/.config}/VintagestoryData}/Mods"
    if [[ ! -d $mods ]]; then
        echo "Mods folder not found: $mods" >&2
        echo "Set VINTAGE_STORY_DATA to the game's data folder." >&2
        exit 1
    fi
    rm -f "$mods"/chestorganizerperish_*.zip
    cp -v Releases/chestorganizerperish_*.zip "$mods"/
    echo "Installed. Restart the game if it is running."
fi
