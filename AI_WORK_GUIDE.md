# AI_WORK_GUIDE.md

## Project overview

- Mod: Scenario Part Clipboard
- Package ID: `chatgpt.scenariopartclipboard`
- Target game version: RimWorld 1.7
- Purpose: Add per-scenario-part copy, paste, duplicate, and drag-to-reorder controls to the vanilla scenario editor.
- Harmony is used for patching. No separate gameplay mod dependency is declared by the implementation.

## Project layout

- `About/About.xml`: Mod metadata, description, supported game version, and mod version.
- `Source/ScenarioPartClipboard.csproj`: .NET project targeting `net10.0`.
- `Source/ScenarioPartClipboard.cs`: Main implementation; all current C# feature code is in this file.
- `Build.bat`: Release build entry point.
- `Assemblies/ScenarioPartClipboard.dll`: Build output consumed by the game.
- `README.md` and `README_KO.md`: Project overview and Korean usage notes.
- `CHANGELOG.txt`: Commit-by-commit change history.

## Implementation map

- `Bootstrap`: Applies the Harmony patches using the mod's package ID.
- `ScenarioEditorContextPatch`: Tracks the Scenario being drawn by `ScenarioUI.DrawScenarioEditInterface` and completes pending drag drops after the draw call.
- `ScenarioPartHeaderControlsPatch`: Adds Copy, Paste, Duplicate, and conditional drag-handle controls to scenario-part header rows returned by `Listing_ScenEdit.GetScenPartRect`. It reads the Scenario's `parts` field through reflection.
- `ScenarioPartDragState`: Tracks a dragged part and moves it with the vanilla `Scenario.CanReorder` and `Scenario.Reorder` methods.
- `ScenarioPartClipboardActions`: Owns the in-memory clipboard, clone operations, and insertion immediately after the selected part.

## Known behavior and limitations

- The clipboard is a static in-memory object. It is not the Windows clipboard and is not serialized to a save or external file.
- Cloning constructs a new instance of the source ScenPart type and copies mutable instance fields through reflection.
- Arrays are cloned; IDictionary and IList values are copied into new containers. Elements inside those containers and other nested objects are not recursively deep-copied, so references may be shared.
- A scenario part may fail to clone if instance creation or field copying throws. The implementation logs a warning and displays a rejection message; inspect Player.log for details.
- The drag handle is displayed only when the vanilla Scenario reports that the part can move up or down. The actual movement also uses vanilla reorder checks.
- Keep the implementation compatible with RimWorld 1.7. Do not assume newer game APIs without checking the RimWorld 1.7 reference assemblies and source.

## Work instructions

- Before making changes, read this guide and the shared [RimWorldModBase README.MD](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD).
- The shared README defines common build, path, About version, CHANGELOG, and documentation rules. Do not duplicate those common rules here.
- Inspect the existing implementation and related game APIs before changing patches or reflection targets.
- Preserve the current package ID and Harmony ID unless the user explicitly requests a migration.
- After changing behavior, update this guide so it reflects the actual implementation. Do not describe unimplemented behavior as available.
