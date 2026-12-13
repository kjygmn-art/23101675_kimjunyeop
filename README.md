# 🌌 VR Rhythm Beat — Cosmic Galaxy Highway

기획 내역을 리드미 파일로 만들어달라니까 애가 폭주했어요...

> **Unity 6 URP + OpenXR 기반 4레일 곡선 아치 PC VR 리듬 게임**  
> 4K 딥 스페이스 성운 위를 가로지르는 반투명 스모크 글래스 하이웨이에서, 양손 정밀 에너지 세이버로 날아오는 V자 쉐브론 노트를 타격하는 VR 리듬 액션 게임입니다.

---

## 📌 프로젝트 개요

| 항목 | 내용 |
| :--- | :--- |
| **장르** | PC VR 4레일 리듬 액션 게임 |
| **엔진 / 렌더 파이프라인** | Unity `6000.6.6f1` / Universal Render Pipeline (URP `17.6.0`) |
| **VR SDK** | OpenXR `1.18.0`, XR Interaction Toolkit `3.6.1` |
| **타깃 플랫폼** | Windows x64 PC VR (`RhythmGame.exe`) |
| **수록곡** | Alan Walker — *Fade* (NCS, `90 BPM`, 4종 채보 지원) |
| **핵심 컨셉** | **Cosmic Glass Highway** — 눈부심을 억제한 고대비 딥 스페이스 + 스모크 글래스 + 아이스 시안 정밀 에너지 세이버 |
| **플레이 영상** | [Google Drive에서 시청하기](https://drive.google.com/file/d/1SCJmnpWwmTOW76tgWgNbpvD2Cio51SxT/view?usp=drive_link) |

---

## 🎬 플레이 영상 (Gameplay Video)

- **실제 VR 플레이 시연 영상 (Google Drive):** [VR Rhythm Beat 플레이 영상 보기](https://drive.google.com/file/d/1SCJmnpWwmTOW76tgWgNbpvD2Cio51SxT/view?usp=drive_link)

---

## 🎮 게임 흐름 (Game Flow)

```mermaid
flowchart LR
    A["Lobby<br/>(00_VRCore)"] -->|"SONG SELECT"| B["Song Select<br/>(난이도·속도·싱크 설정)"]
    A -->|"QUICK PLAY"| C["Stick Grab Intro<br/>(암전 베일 + 양손 그랩)"]
    B -->|"PLAY"| C
    C -->|"양손 스틱 그랩 완료"| D["4-Lane Gameplay<br/>(01_GameStage Additive)"]
    D <-->|"|| / Menu / P"| E["Pause Menu<br/>(3-2-1 복귀 카운트다운)"]
    D -->|"곡 종료"| F["Stage Result<br/>(등급·정확도·최고기록 저장)"]
    F -->|"RETRY"| D
    F -->|"SONG SELECT"| B
    F -->|"LOBBY"| A
```

---

## ✨ 핵심 기획 및 게임플레이 설계

### 1. 인체공학적 4레일 곡선 아치 (`CurvedLaneTrack`)
- **배치:** 플레이어 정면 `1.08m` 반경에 좌→우 4개 레일(`-42° / -14° / +14° / +42°`)을 수평 반원형 아치로 배치하여, 고개를 크게 돌리지 않고도 4개 타격 지점과 다가오는 노트를 한눈에 파악할 수 있습니다.
- **등속 곡선 주행:** 3차 베지어 곡선(Cubic Bezier) 위에 128구간 호 길이 룩업 테이블(Arc-Length LUT)을 적용해, 곡선 구간에서도 노트 체감 속도가 일정하게 유지됩니다.
- **HMD 눈높이 자동 보정 (`CockpitHeightCalibrator`):** 서 있거나 앉은 자세의 HMD 눈높이를 자동 감지해 콕핏 아치 전체 높이를 편안한 타격 위치(`0.81m ~ 0.85m`)로 실시간 보정하며, 일시정지 메뉴에서 언제든 재보정할 수 있습니다.

### 2. 양손 그랩 정밀 에너지 세이버 (`StickController`)
- **드리프트 제로 그랩:** `XRGrabInteractable`에 `useDynamicAttach = false`, 고정 `GripAttachPoint`, `MovementType.Instantaneous`, `Toggle` 그랩 방식을 적용해 빠른 연속 스윙에서도 손목 각도나 위치가 밀리지 않습니다.
- **시네마틱 그랩 인트로 (`StageIntroRevealController`):** 스테이지 진입 시 암전 집중 베일(`StageFocusVeil`) 속에서 눈앞에 떠 있는 에너지 세이버 2개를 양손으로 집으면, 시야가 부드럽게 열리며 4레일 우주 하이웨이가 펼쳐지고 곡이 시작됩니다.
- **자동 도크 복귀:** 플레이 중 실수로 그랩을 놓쳐도 바닥에 떨어지지 않고 눈높이 도크 위치로 부드럽게 복귀합니다.

### 3. DSP 절대 시간 동기화 & 시간 기반 공정 판정 (`RhythmConductor`, `JudgmentManager`)
- **오디오-노트 동기화:** `Time.deltaTime` 누적 오차를 배제하고 `AudioSettings.dspTime`을 기준으로 노트 스폰·이동·판정을 동기화하며, 유저별 블루투스/오디오 지연 보정용 **`SYNC (±10ms)` 오프셋**을 지원합니다.
- **스크롤 속도 독립형 시간 판정:** 노트 속도(`5.0 ~ 14.0`)를 변경해도 판정 공정성이 깨지지 않도록 밀리초(ms) 기준 판정을 적용했습니다.

| 판정 | 허용 시간 오차 | 기본 점수 | 비주얼 / 오디오 피드백 |
| :--- | :---: | :---: | :--- |
| **PERFECT** | `±68 ms` | `100` | 일렉트릭 사파이어 블루 3파트 V점등 + 샤프 스파크 + 2중 충격파 링 + 수직 페이드 빛기둥 + 고음 SF 차임 |
| **GOOD** | `±135 ms` | `50` | 에메랄드 민트 3파트 V점등 + 스파크 + 충격파 링 + 수직 빛기둥 + 저음 SF 차임 + `FAST / SLOW` 힌트 |
| **MISS** | `> +135 ms` | `0` (콤보 초기화) | 코랄 경고 점멸 |

- **콤보 피버 시스템:** `20 Combo` 이상 **×2 배수**, `50 Combo` 이상 **×4 배수**가 적용되며, `ArenaBeatPulse`가 BPM과 드롭 구간·피버 상태에 맞춰 판정 아치 라인과 좌우 상승 피버 파티클을 실시간 연출합니다.

### 4. 채보 구성 (`BeatmapData` — Alan Walker *Fade*, 90 BPM)
- **단일 노트(아이스 사파이어)**와 **양손 동시타 노트(스타라이트 골드)** 2색 체계로 시인성을 극대화했습니다.
- 동일 레일 최소 연타 간격을 강제 검증(`Easy/Normal ≥ 0.50s`, `Hard ≥ 0.30s`)해 VR 팔 피로를 방지했습니다.

| 난이도 | 재생 길이 | 노트 수 | 동시타(Double) | 특징 |
| :--- | :---: | :---: | :---: | :--- |
| **DEMO 60s** | `1:00` | `158` | `8` | 시연·체험용 하이라이트 60초 압축 채보 |
| **EASY** | `4:24` | `618` | `16` | 정박 위주의 입문용 편안한 리듬 |
| **NORMAL** | `4:24` | `829` | `44` | 멜로디와 양손 동시타가 어우러진 표준 채보 |
| **HARD** | `4:24` | `1,043` | `171` | 드롭 구간 8비트 교차 연타와 다수의 동시타 |

---

## 🎨 아트 · UI · 오디오 디자인

- **우주 은하수 하이웨이 (Cosmic Glass Highway):**
  - 4K 딥 스페이스 성운 스카이박스(`Skybox7`)가 `CosmicEnvironmentAnimator`로 천천히 공전하며, 발밑 바닥 메시와 안개를 제거해 360° 개방된 우주 공간감을 구현했습니다.
  - 4레일 트랙은 별빛이 은은하게 투과되는 **반투명 스모크 글래스**와 초슬림 아이스 시안 광섬유 가이드 라인으로 구성했습니다.
- **순수 발광 3D V자 쉐브론 노트 & 이중 V자 홀로그램 레이저 크래들:**
  - 이음새 없는 단일 3D 베벨 V자 쉐브론 프리즘 코어 + 반투명 가산(Additive) 플라즈마 외곽 오라 셸로 노트를 제작했습니다.
  - 타격 지점은 불투명 버튼 덩어리를 없애고 **전면 네온 V 레일 + 별빛 투과 반투명 V 타격 필드 + 후면 화이트-시안 V 라인**의 3중 홀로그램 크래들로 통일했으며, 타격 시 아래(`-Y`)로 경쾌하게 눌렸다 복귀합니다.
- **정밀 에너지 세이버:**
  - 매트 블랙 아노다이징 카본 그립 + 브러시드 티타늄 3중 그립 링 + LED 이미터 칼라 + 순백 코어 & 반투명 시안 플라즈마 이중 발광 블레이드 + 스윙 잔상 트레일(`TrailRenderer`)로 구성했습니다.
- **통일된 글래스 VR UI & SF 오디오:**
  - 로비·곡 선택·일시정지·결과 4개 월드 스페이스 UI를 보더리스 다크 글래스 + 아이스 시안/인디고 팔레트와 SF 클릭/임팩트/차임 효과음으로 통일했습니다.
  - 원경 오디오 반응형 원형 스펙트럼(`NCSCircleSpectrumVisualizer`)은 UI 헤더 및 상단 HUD와 겹치지 않는 상단 우주 공간에 배치했습니다.
  - 일시정지 해제(`RESUME`) 시 즉시 노트가 쏟아지지 않도록 **3-2-1 복귀 카운트다운**을 제공합니다.

---

## 🏗️ 시스템 아키텍처 및 최적화

### 2씬 영속 / 애디티브 구조
- **`00_VRCore.unity` (영속 코어):** `XR Origin (XR Rig)`, `XR Interaction Manager`, `EventSystem`, 조명·스카이박스·Global Volume, `GameSessionManager`, 통합 메뉴(`Lobby` / `SongSelect` / `Result`)를 상주시켜 메뉴 전환 시 `0ms` 크로스페이드로 전환합니다.
- **`01_GameStage.unity` (애디티브 스테이지):** 4레일 아치, 타격 크래들, 에너지 세이버 도크, 게임플레이 매니저, HUD, 일시정지 메뉴만 경량 배치하여 게임 진입/복귀 시 카메라·오디오·XR 리소스 중복 없이 부드럽게 로드/언로드됩니다.

### VR 성능 및 GC 0 최적화
- **오브젝트 풀링:** `NotePooler`(노트 200개 사전 풀링), `VfxPooler`(타격 파티클·충격파 링·수직 페이드 빛기둥 풀링)로 플레이 중 `Instantiate`/`Destroy` 및 GC 할당을 0으로 유지합니다.
- **머티리얼 인스턴싱 차단:** 노트 색상, 패드 접근·판정 점등, 아레나 비트 펄스, 스틱 틴팅 모두 `MaterialPropertyBlock`을 사용합니다.
- **물리 레이어 격리:** `Stick(6)` ↔ `HitPad(7)` 충돌만 활성화하고 `Default`/`Stick`/`Note` 간 불필요한 물리 충돌을 전면 차단했습니다.
- **오디오 안정성:** `NCS_Fade.wav`를 `DecompressOnLoad` + `preloadAudioData = true`로 강제 임포트하고, 재생 워치독을 통해 Unity 6 환경에서도 무음 없이 안정적으로 출력됩니다.

### 에디터 자동화 & 전수 검증
- **`VRRhythmSceneBuilder`:** 씬·프리팹·절차적 3D 메시(곡선 레일, V자 쉐브론, 원형 스펙트럼)·URP 머티리얼·채보 에셋을 원클릭 자동 구축합니다.
- **`VRRhythmAutomatedVerifier`:** 빌드 설정, 물리 레이어, 오디오 임포트, 4종 채보 유효성, 누락 스크립트/머티리얼 0건 여부를 자동 검증하고 Windows x64 빌드를 수행합니다.

---

## 🕹️ 조작 방법

### VR 컨트롤러 (OpenXR)
| 입력 | 동작 |
| :--- | :--- |
| **양손 Grip 버튼 (토글)** | 눈앞의 에너지 세이버 잡기 / 놓기 |
| **양손 스윙 (타격)** | 4개 V자 홀로그램 크래들에 맞춰 노트 타격 |
| **왼손 Menu / Y 버튼** | 인게임 일시정지(Pause) 열기 / 닫기 |
| **컨트롤러 레이저 + Trigger** | 로비·곡 선택·일시정지·결과 VR UI 버튼 클릭 |

### PC 에디터 테스트 단축키
| 키 | 동작 |
| :--- | :--- |
| `Space` / `Enter` | 메뉴 확인 / 그랩 인트로 즉시 시작 |
| `1` ~ `4` | 좌→우 4개 레일 타격 테스트 |
| `P` | 인게임 일시정지 토글 |
| `R` / `Esc` | 재시작 / 이전 화면 복귀 |

---

## 📁 주요 프로젝트 구조

```text
Assets/
├── Audio/              # BGM (NCS_Fade.wav) 및 SF UI/타격/판정 효과음 (SFX/)
├── Beatmaps/           # 4종 채보 ScriptableObject (Showcase60s, Easy, Normal, Hard)
├── Editor/             # 씬·에셋 자동 빌더, OpenXR 설정, 자동 검증 및 x64 빌드 러너
├── Materials/          # URP Lit / Transparent / Additive 머티리얼
├── Meshes/             # 절차적 3D 곡선 레일, V자 쉐브론, 스펙트럼 링 메시 에셋
├── Prefabs/            # NoteCube, VRStick(PrecisionEnergySaber), HitVfxPerfect/Good
├── Scenes/             # 00_VRCore.unity (영속 코어), 01_GameStage.unity (애디티브 스테이지)
├── Scripts/
│   ├── Core/           # RhythmConductor, CurvedLaneTrack, NoteController/Pooler, GameSessionManager, HighScoreStore
│   ├── Gameplay/       # JudgmentManager, VfxPooler, StageIntroRevealController
│   ├── Interaction/    # StickController, HitPadButton, CockpitHeightCalibrator, VRStickRigBootstrap
│   ├── UI/             # Lobby/SongSelect/Result/Pause/RhythmHudUI, MenuViewController, VRScreenFader
│   └── Visuals/        # CosmicEnvironmentAnimator, NCSCircleSpectrumVisualizer, ArenaBeatPulse
├── Settings/           # URP Global Volume Profile (저눈부심 Soft Bloom + Vignette)
├── Space Skybox/       # 4K 딥 스페이스 성운 스카이박스 (Skybox7)
└── UI/                 # 보더리스 9-Slice 스프라이트, VFX 텍스처 5종, 한글/영문 SDF 폰트
```

---

## 🚀 실행 방법

1. PC에 VR 헤드셋(OpenXR 런타임: SteamVR, Meta Quest Link 등)을 연결합니다.
2. `x64build/RhythmGame.exe`를 실행합니다.
3. 로비에서 `SONG SELECT`로 난이도·속도·싱크를 고르거나 `QUICK PLAY`를 눌러 바로 플레이를 시작합니다.
