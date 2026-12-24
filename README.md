[AI work guide](AI_WORK_GUIDE.md) | [Shared development rules](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

[한국어](README_KO.md) | [English](README.md)

# Scenario Part Clipboard

A quality-of-life mod for the **RimWorld 1.7** scenario editor. It adds Copy, Paste, Duplicate, and drag-to-reorder controls to scenario-part headers.

## Features

- **Copy:** Clone a scenario part into a temporary in-memory clipboard.
- **Paste:** Insert a new clone below the selected scenario part.
- **Duplicate:** Clone the selected scenario part directly below its original.
- **Drag to reorder:** Move a part using the vanilla scenario editor's reorder restrictions. While dragging, the source row is highlighted in blue and a gold line shows whether the part will be inserted above or below the row under the pointer.

## Cloning behavior

The mod recursively clones arrays, dictionaries, lists, generic collections, and ordinary mod-owned data objects. A reference map preserves cycles and shared references within the cloned graph, preventing recursive loops while ensuring cloned mutable data is independent from the original.

Engine-owned objects are deliberately preserved as references. This includes Defs, Things, components, maps, worlds, factions, Scenarios, Unity objects, and types from the Verse/RimWorld runtime namespaces. Delegates, reflection metadata, and immutable primitive/value data are also preserved.

Some custom collection types without a usable parameterless constructor or fields that cannot be assigned may fail to clone. The operation is rejected with a message and details in Player.log rather than silently claiming the clone is independent.

The clipboard exists only while the game is running. It is not the Windows clipboard or persistent file storage.

## Build

Run `Build.bat` from the mod root. The project targets .NET 10 and references RimWorld 1.7 `Assembly-CSharp.dll`, `UnityStubs.dll`, and Harmony 3.0. The output is `Assemblies/ScenarioPartClipboard.dll`.

## GitHub Actions build

Every branch push and manual workflow run builds the Release DLL on `windows-latest` with .NET SDK 10. CI uses the three reference assemblies from `RimWorldModBase/dll`. When the generated DLL differs, only `Assemblies/ScenarioPartClipboard.dll` is committed back to the same branch; About version and CHANGELOG are updated in that build commit.
