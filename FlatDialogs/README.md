# FlatDialogs (시안 A: 컬러 탭 카드)

WinForms용 Info / Question / Error / Warning 다이얼로그.
프레임리스, 둥근 모서리, 회색 그라데이션 바탕, 종류별 컬러 탭(꼭지와 광택), 그림자, Pretendard 글꼴을 지원합니다.

## 사용법

```csharp
using FlatDialogs;

FlatDialog.Info(this, "저장 완료", "설정이 장치에 저장되었습니다.");

if (FlatDialog.Question(this, "변경 사항 적용", "지금 적용할까요?") == DialogResult.Yes) { /* ... */ }

FlatDialog.Error(this, "연결 실패", "COM3 포트에 연결할 수 없습니다.", DialogButtons.RetryCancel);

FlatDialog.Show(this, DialogKind.Warning, "저장 공간 부족", "여유 공간이 5% 미만입니다.", DialogButtons.OKCancel);
```

- 버튼 조합: `OK`, `OKCancel`, `YesNo`, `YesNoCancel`, `RetryCancel`. 첫 번째 버튼이 강조(종류 색) 버튼이자 Enter 기본 버튼입니다.
- Esc와 ✕는 Cancel, 없으면 No, 그것도 없으면 마지막 버튼의 결과를 돌려줍니다.
- 본문 아무 곳이나 끌어서 창을 옮길 수 있습니다. Ctrl+C로 내용을 복사합니다.
- 문구 변경(다국어): `DialogStrings.OK = "OK";` 등.
- 전역 옵션: `FlatDialog.UseShadow`, `FlatDialog.PlaySound`.

## 빌드

```
dotnet build FlatDialogs/samples/FlatDialogs.Demo
dotnet run --project FlatDialogs/samples/FlatDialogs.Demo
```

라이브러리는 `net48`, `net8.0-windows`를 대상으로 합니다. 데모는 `net8.0-windows`, PerMonitorV2입니다.

## Pretendard 글꼴

찾는 순서: PC에 설치된 Pretendard, 실행 폴더 `Fonts\Pretendard*.ttf`, 맑은 고딕.
배포용 TTF는 `src/FlatDialogs/Fonts/`에 넣으면 출력 폴더로 복사됩니다. 자세한 내용은 그 폴더의 README를 참고하세요.

배포한 TTF는 GDI+(`PrivateFontCollection`)와 GDI(`AddFontResourceEx`, `FR_PRIVATE`) 양쪽에 등록됩니다.
둘 다 이 프로세스 안에서만 보이고 PC에 설치되지는 않습니다.

## 글자 렌더링 (ClearType)

기본값은 `TextRenderer`(GDI) 출력입니다. Windows 기본 컨트롤과 같은 선명한 ClearType으로 그려집니다.

```csharp
FlatDialog.TextRendering = TextRenderMode.Gdi;     // 기본값, ClearType
FlatDialog.TextRendering = TextRenderMode.GdiPlus; // GDI+ ClearTypeGridFit
```

시스템에서 ClearType을 꺼두었다면(제어판의 ClearType 텍스트 조정) 두 방식 모두 회색 안티앨리어싱으로 나옵니다.

## 구조

| 파일 | 역할 |
|---|---|
| `FlatDialog.cs` | 정적 API (`Show`, `Info`, `Question`, `Error`, `Warning`) |
| `FlatDialogForm.cs` | 다이얼로그 본체: 레이아웃(DPI 대응), 그리기, 드래그, 키보드 |
| `FlatButton.cs` | 그라데이션 입체 버튼 (일반, 강조, 닫기) |
| `ShadowForm.cs` | 뒤에 붙는 레이어드 그림자 창, Win10 모서리 계단 현상 보정 |
| `IconPainter.cs` | 벡터 아이콘 (i, ?, ×, !) |
| `FontProvider.cs` | Pretendard 탐색과 로드, 대체 글꼴 |
| `TextPainter.cs` | 글자 측정과 그리기 (GDI ClearType 또는 GDI+) |
| `Palette.cs`, `Shapes.cs`, `NativeMethods.cs` | 색상, 도형 도우미, Win32/DWM 호출 |

## OS별 동작

| | 모서리 | 그림자 |
|---|---|---|
| Windows 11 | DWM 둥근 모서리 (`DWMWA_WINDOW_CORNER_PREFERENCE`), 반지름은 OS 고정(약 8px) | ShadowForm |
| Windows 10 이하 | `Region`으로 14px 자르기, 가장자리는 ShadowForm이 안티앨리어싱으로 보정 | ShadowForm |
