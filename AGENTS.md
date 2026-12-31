# MiSoNyeo

- 작업 목록: 구현, 수정, 검증을 시작하기 전에 [TODO.md](TODO.md)를 읽고 그 안의 작성 규칙에 따라 담당과 상태를 갱신한다. 목록에 없는 작업은 먼저 추가한다.

## 구조

데이터(ScriptableObject) → 로직(일반 C#) → 화면(Canvas, SpriteRenderer) 순서로만 의존한다. 로직은 화면을 참조하지 않으며 UI와 이미지 없이 테스트할 수 있어야 한다.

### 데이터: 플레이 중 바뀌지 않는 원본

| 클래스 | 에셋 | 내용 |
|---|---|---|
| `CharacterData` | 주인공 1개 | 이름, 최대 체력, 기본 대치·기본 표정·패배 표정 이미지, 고유 표정의 이름·이미지·대사, 상황별 대사(전투 시작, 체력 50% 이하, 승리, 패배) |
| `EnemyData : CharacterData` | 적 5개 | 대결 장소 배경, 전투 전후 대화 장면, 고유 표정 상성, AI 경향과 확률, 필살기 재대결 대사 |
| `TutorialData : EnemyData` | 어머니 1개 | 오프닝 내레이션, 단계별 고정 표정·강조 대상·대사, 판정별 대사. 본선 스테이지 순서에는 넣지 않는다 |
| `BattleConfig` | 1개 | 기본 상성표, 피해량, 주인공, 튜토리얼, 스테이지 순서(`EnemyData` 목록) |

### 로직: 일반 C# 클래스

| 클래스 | 역할 |
|---|---|
| `ExpressionJudge` | 기본·고유 표정의 승·패·무 판정 |
| `Battle` | 체력, 턴 진행, 필살기 대결 전환 |
| `EnemyAI` | 선택 기록을 보고 표정 선택 |
| `Tutorial` | 프롤로그 연습 대결. 이기는 표정만 `Battle`에 전달 |
| `StageProgress` | 다음 스테이지, 재도전, 자동 저장, 최종 이벤트 진입 |
| `VolumeSettings` | 음성·배경음악의 음량과 음소거 저장 |

현재 체력, 턴 상태, 선택 기록은 이 객체들의 인스턴스 필드에 둔다. Play Mode 도메인 리로드가 꺼져 있어 static 값과 ScriptableObject에 쓴 값은 다음 실행까지 남는다.

### 화면

- 씬은 `Title`과 `Battle` 2개다. `TitleScreen`이 시작·이어하기를 `StageProgress.StartOver`로 전하고 `Battle`을 연다. 엔딩의 `타이틀로` 버튼은 `Title`로 돌아간다. 스테이지가 바뀌면 전투 씬은 그대로 두고 `EnemyData`만 교체한다.
- UI는 모두 Canvas(uGUI, TextMesh Pro)로 만든다. 캐릭터와 배경은 SpriteRenderer를 쓴다.
- `BattleScreen`이 버튼 입력을 `Battle`에 전달하고 결과를 표시한다.
- `SplitSpark`가 분할 화면에서 대치하는 동안 분할선의 스파크를 그린다. 켜고 끄는 시점은 `BattleScreen`이 정한다.
- `GlassShatter`가 피니시에서 적의 필살기 표정에 금을 내고 조각으로 깨뜨리며, `FocusLines`가 집중선을 그린다. 둘 다 이미지 파일 없이 코드로 그린다.
- `QuillPointer`가 마우스 커서와 클릭 효과를 표시한다. 커서의 입력 잠금 상태는 `BattleScreen`이 정한다.
- `VolumePanel`이 스피커 버튼과 음량 설정 창을 표시한다. 두 씬 모두 `Assets/Prefabs/Volume.prefab`을 쓰므로 위치와 모양은 프리팹에서 고친다. 창이 열려 있는 동안 `Time.timeScale`을 0으로 두어 게임을 멈추고 소리는 계속 재생한다. 음성과 배경음악의 음량은 `VolumeSettings`에 저장하고 `SoundPlayer`가 씬마다 적용한다.
- 효과음은 `SoundPlayer.Play(Sfx)`로 재생한다. `Sfx` 값은 기획서의 SFX 번호와 같다.
- 배경음악은 `SoundPlayer.PlayMusic(Bgm)`로 재생한다. `Bgm` 값은 기획서의 BGM 번호와 같다. 같은 곡을 다시 지정하면 끊지 않고 이어서 재생한다.
- 음성은 캐릭터 데이터 에셋의 음성 칸에 넣고 `SoundPlayer.PlayPlayerVoice`, `PlayEnemyVoice`로 재생한다. 비어 있는 칸은 소리 없이 넘어간다.
- 캐릭터와 배경 이미지는 `ImageSlot`으로 표시한다. 데이터 에셋의 이미지 칸이 비어 있으면 임시 이미지와 이름표가 나오고, 채우면 자리에 맞춰 표시된다. 자리에 맞춰 잘릴 때 얼굴이 보이도록 캐릭터 스프라이트의 기준점(pivot)은 얼굴에 둔다.

### 폴더

- `Assets/Data/`: ScriptableObject 에셋
- `Assets/Art/Backgrounds/`: 대결 장소 배경
- `Assets/Art/Characters/`: 캐릭터 이미지. 인물마다 데이터 에셋과 같은 이름의 폴더(`Player`, `Mother`, `Enemy1`~`Enemy4`, `Boss`)에 둔다
- `Assets/Art/UI/`: `Battle`(전투 화면), `Expressions`(표정 버튼), `Pointer`(커서), `Title`(타이틀), `Volume`(음량 설정 창)
- `Assets/Audio/BGM/`: 배경음악. 곡명과 제작자는 `CREDITS.md`에 적는다
- `Assets/Audio/SFX/`: 효과음. 파일 이름은 기획서의 SFX 번호와 같다
- `Assets/Audio/Voice/`: 캐릭터 음성. 파일 이름은 기획서의 VOICE 번호와 같다
- `Assets/Prefabs/`: 여러 씬이 함께 쓰는 UI
- `Assets/Scripts/Data/`, `Battle/`, `UI/`: 데이터 클래스, 로직, 화면
- `Assets/Editor/`: 에디터 전용 스크립트. `SingleHtmlBuild`가 WebGL 빌드를 HTML 파일 하나로 묶는다
- `Assets/Tests/EditMode/`: 로직 테스트
- 어셈블리 정의는 `Assets/Scripts/`와 `Assets/Tests/EditMode/`에 하나씩 둔다.
