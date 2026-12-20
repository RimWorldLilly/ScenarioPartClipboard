# Scenario Part Clipboard

A quality-of-life mod for the **RimWorld 1.7** scenario editor. It adds controls to copy, paste, duplicate, and reorder individual scenario parts without changing the scenario's gameplay rules.

## Features

- **Copy:** Clone the selected scenario part into a temporary in-memory clipboard.
- **Paste:** Insert a clone from the clipboard immediately below the selected part.
- **Duplicate:** Clone the selected part and insert it directly below the original.
- **Drag to reorder:** Move a part by dragging its handle and dropping on the upper or lower area of another part's header. Reordering follows the vanilla scenario editor's restrictions.

The clipboard exists only while the game is running. Cloning creates new collection containers for arrays, lists, and dictionaries, but does not recursively deep-copy their contents; nested object references may remain shared. Some custom scenario parts may not be cloneable, with details written to Player.log.

## 한국어 문서

자세한 사용 방법과 테스트 체크리스트는 [README_KO.md](README_KO.md)를 참고하세요.

## Source

The C# implementation is in [Source/ScenarioPartClipboard.cs](Source/ScenarioPartClipboard.cs). The mod uses Harmony and does not require a separate gameplay mod.
