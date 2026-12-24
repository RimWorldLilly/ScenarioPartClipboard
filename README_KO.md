[AI 작업 가이드](AI_WORK_GUIDE.md) | [공통 개발 지침](https://github.com/RimWorldLilly/RimWorldModBase/blob/master/README.MD)

[한국어](README_KO.md) | [English](README.md)

# Scenario Part Clipboard (RimWorld 1.7)

## 기능
- 시나리오 편집기의 각 항목 제목줄에 Copy, Paste, Duplicate 아이콘과 드래그 핸들을 표시합니다.
- Copy는 항목을 임시 클립보드에 복사하고, Paste와 Duplicate는 새 항목을 삽입합니다.
- 드래그 중에는 이동할 원본 항목이 파란색으로 강조되고, 포인터가 위치한 항목의 위쪽 또는 아래쪽에 금색 삽입선이 표시됩니다. 마우스를 놓으면 바닐라 재정렬 규칙에 따라 순서를 변경합니다.

## 복제 방식
- 배열, 딕셔너리, 리스트, 일반 제네릭 컬렉션 및 모드가 정의한 일반 데이터 객체를 재귀적으로 복제합니다.
- 순환 참조와 동일 객체를 여러 곳에서 참조하는 구조는 참조 추적 테이블로 보존합니다. 복제본 내부에서는 동일한 공유 관계가 유지되지만 원본의 변경 가능한 데이터와는 분리됩니다.
- Def, Thing, 컴포넌트, 맵, 월드, 팩션, Scenario, Unity 객체와 Verse/RimWorld 런타임 네임스페이스의 객체는 게임 엔진 소유 객체이므로 참조를 유지합니다.
- 매개변수 없는 생성자를 제공하지 않는 일부 컬렉션이나 수정할 수 없는 필드는 복제에 실패할 수 있습니다. 이 경우 독립 복제에 실패한 사실을 안내하고 Player.log에 원인을 기록합니다.

임시 클립보드는 게임이 실행 중일 때만 유지되며 Windows 클립보드나 파일로 저장되지 않습니다.

## 빌드
모드 루트의 `Build.bat`을 실행합니다. .NET 10, RimWorld 1.7의 `Assembly-CSharp.dll` 및 `UnityStubs.dll`, Harmony 3.0을 사용하며 출력은 `Assemblies/ScenarioPartClipboard.dll`입니다.

## 테스트 체크리스트
- 기본 시나리오 항목 및 모드가 추가한 ScenPart 복제
- 배열/리스트/딕셔너리 내부의 사용자 데이터 객체 변경 독립성
- 중첩 객체와 순환 참조 복제
- Def, Thing 및 기타 엔진 객체 참조 유지
- 빈 클립보드 붙여넣기, 드래그 중 원본 강조 및 삽입 위치 표시, 드래그 재정렬 제한

## GitHub Actions 빌드

브랜치에 push하거나 수동 실행하면 Windows 러너와 .NET SDK 10으로 Release 빌드를 수행합니다. 참조 DLL은 `RimWorldModBase/dll`에서 가져오며, 빌드 결과가 변경된 경우에만 `Assemblies/ScenarioPartClipboard.dll`을 같은 브랜치에 커밋합니다. DLL 빌드 커밋에는 About 버전과 CHANGELOG 갱신도 포함되며 `[skip ci]`로 재실행을 방지합니다.
