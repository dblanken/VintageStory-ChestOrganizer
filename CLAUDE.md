# ChestOrganizer Mod — Claude Notes

## What Is In This Repo
Two client-side Vintage Story mods, installed side by side:

- **`ChestOrganizer/`** — Kathanon's Chest Organizer, ported to VS 1.22. Adds sorting, search, and multi-chest merging to container UIs. Uses Harmony to patch `GuiElementDialogTitleBar` and `GuiDialogBlockEntityInventory` without touching server-side code.
- **`ChestOrganizerPerish/`** — our add-on, which patches Chest Organizer at runtime with Harmony. Adds sorting by freshness (ctrl+sort), ordering of merged containers by how well they preserve food, and remembering the order they are dragged into.

**Our features go in the add-on.** Keep `ChestOrganizer/` to upstream plus the 1.22 port (`port-1.22` branch), so that upstream releases stay easy to take in. The `main-perish` branch is the older approach, a fork with perish sort built in; it does not have the add-on's later features.

## Project Setup
- **Target framework**: `net10.0` for all projects (required by VS 1.22+; upstream is `net7.0`)
- **VS install path**: `$VINTAGE_STORY` → `/opt/vintagestory`
- Build both mods: `./build.sh` → `Releases/chestorganizer_<version>.zip` and `Releases/chestorganizerperish_<version>.zip`. It empties `Releases/` first.
- Build and install the add-on: `./build.sh --install` replaces it in `~/.config/VintagestoryData/Mods` (set `$VINTAGE_STORY_DATA` for another data folder). The main mod is not installed.
- Build only the add-on: `dotnet build -c Release ChestOrganizerPerish` → zip in `ChestOrganizerPerish/bin/`
- The add-on's version is in both its `modinfo.json` and its `.csproj`; they must match, or `build.sh` does not find the zip
- Tests: `dotnet test ChestOrganizerPerish.Tests`. They run the add-on's patches on the actual `ChestOrganizer` project and use game classes, so `$VINTAGE_STORY` must point at a VS install. `TestGame.cs` has the fake client.

## modinfo.json conventions
- VS warns when `dependencies.game` exactly equals the installed version ("might not work properly"), so keep it below that. Both mods actually require 1.22 at runtime.
- The add-on depends on `chestorganizer` 1.2.3 or later

## VS 1.22 Sound API
- `BlockEntityOpenableContainer.OpenSound` / `.CloseSound` and `GuiDialogBlockEntityInventory.CloseSound` are `SoundAttributes`, not `AssetLocation`
- `IGuiAPI.PlaySound` has both a `SoundAttributes` overload and an `(AssetLocation, bool, float)` overload
- `SoundAttributes` constructor: `new SoundAttributes(AssetLocation location, bool randomizePitch)`
- `SoundAttributes` fields: `Location`, `Pitch` (NatFloat), `Volume` (NatFloat), `Type`, `Range`

## Key Architecture: ChestOrganizer
- `Patch_ChestDialog.cs` — Harmony patches; hooks into title bar construction to inject buttons
- `TitleBarAdditions.cs` — Adds Sort / Find icons to container, player-inventory, and merged-view title bars; containers also get Merge, the merged view gets Split
- `MergedInventory.cs` — Virtual `InventoryBase` that aggregates multiple container inventories
- `GuiDialogMergedInventory.cs` — Dialog for the merged view, with block list + scrollable slot grid
- `ExtensionMethods.cs` — Helpers for finding sounds, dialog titles, column counts from block entities

## Key Architecture: ChestOrganizerPerish
- `Reflect.cs` — Chest Organizer is only accessed by reflection, so the add-on does not need a rebuild for each of its releases. Missing members throw, and `Main.cs` then disables only the feature that needs them.
- `SortPatch.cs` — Makes ctrl+sort use `PerishComparer`, and replaces the sort tooltip
- `FreshnessReader.cs` / `Freshness.cs` — Freshness regardless of the storage container (but including a crock's own effect), so moving food does not change its place. Rounded in the same steps as tooltips: `Sorter` only merges neighbouring stacks, so near-equal stacks must compare as equal.
- `OrderPatch.cs` — Orders the merged view, by patching `MergedInventory.AddPart` and `Reorder`
- `PerishRate.cs` / `ContainerRanking.cs` — Automatic order: average perish speed over the food categories (container type and room included), ties settled by the type list in the config
- `ManualOrder.cs` — Dragged order, by block position. Containers without a saved place are fitted in by rank, and are saved the next time anything is dragged.
- `Config.cs` — `ModConfig/chestorganizerperish.json`; the dragged order is in `ModConfig/chestorganizerperish/order-<world id>.json`

`Func<>` is ambiguous between `System` and `Vintagestory.API.Common`; write `System.Func<>`.

## Modifier Key Detection
`ModifierDown(Modifier)` in `ExtensionMethods.cs` reads `ICoreClientAPI.Input.KeyboardKeyState` directly rather than using VS modifier APIs, which proved more stable across versions.
