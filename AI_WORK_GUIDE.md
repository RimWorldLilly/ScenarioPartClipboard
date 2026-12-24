# AI_WORK_GUIDE.md

## Project overview

- Mod: Scenario Part Clipboard
- Package ID: `chatgpt.scenariopartclipboard`
- Target: RimWorld 1.7
- Purpose: per-scenario-part copy, paste, duplicate and drag-to-reorder controls.
- Dependency: Harmony 3.0.

## Project layout

- `About/About.xml`: mod metadata, icon, supported version and mod version.
- `Source/ScenarioPartClipboard.csproj`: .NET 10 project.
- `Source/ScenarioPartClipboard.cs`: UI patches, drag state, clipboard operations and recursive object cloning.
- `Build.bat`: root Release build.
- `Assemblies/ScenarioPartClipboard.dll`: game assembly output.
- `README.md`, `README_KO.md`: user documentation.
- `CHANGELOG.txt`: commit history.

## Implementation map

- `ScenarioEditorContextPatch`: tracks the active Scenario during the scenario editor draw call.
- `ScenarioPartHeaderControlsPatch`: adds Copy/Paste/Duplicate and conditional drag controls. It reconstructs the full scenario-part row from the right-half rectangle returned by `GetScenPartRect`, highlights the dragged row in blue, and draws a gold insertion marker above or below the hovered target row. Drop targeting is evaluated for every row, even when that target cannot itself be moved.
- `ScenarioPartDragState`: tracks the source part, current-frame hover target and pending drop. It clears per-frame hover state, cancels stale drags after focus loss, and uses vanilla `Scenario.CanReorder` / `Scenario.Reorder` for the final move.
- `ScenarioPartClipboardActions`: owns the in-memory clipboard and insertion behavior.
- `DeepClone`: recursively clones arrays, dictionaries, lists, generic collections and ordinary custom objects. A reference-identity dictionary preserves cycles and shared references.
- Engine runtime objects remain references: Defs, Things, ThingComps, maps, worlds, factions, Scenarios, Unity objects and Verse/RimWorld namespace objects. Delegates, reflection metadata and primitive immutable data also remain shared/value copies.
- Collection types that cannot be instantiated or readonly fields that cannot be assigned cause the clone operation to fail visibly and log details rather than silently falling back to a shallow reference.

## Known behavior and limitations

- The clipboard is static and in-memory only; it is not serialized or shared with the Windows clipboard.
- Deep clone behavior applies to ordinary mod-owned data objects. Game engine objects are intentionally shared.
- Some custom collection implementations or immutable fields may not be writable. These cases are reported in Player.log and the copy/paste operation is rejected.
- The drag handle is shown only when the part can move up or down. While the left mouse button is held, the source row receives a blue fill/outline and a gold line marks whether the pointer would insert before or after the target row. Releasing over a different row queues the move; the final reorder still follows vanilla restrictions.

## Work instructions

Read the shared [RimWorldModBase README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD) before changing the project. Preserve the package ID and Harmony ID. Update this guide when implementation details or limitations change.

## GitHub Actions

`.github/workflows/build.yml` checks out `RimWorldModBase/dll`, installs .NET SDK 10, and builds `Source/ScenarioPartClipboard.csproj` with `RimWorldDir` and `HarmonyPath` pointing to those reference files. A changed Release DLL is committed to `Assemblies/ScenarioPartClipboard.dll`; unchanged output creates no commit. The build commit updates `About/About.xml` and `CHANGELOG.txt` and includes `[skip ci]`.
