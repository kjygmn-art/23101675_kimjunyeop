using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VRRhythmBeat.Core;
using VRRhythmBeat.Gameplay;
using VRRhythmBeat.Interaction;
using VRRhythmBeat.UI;
using VRRhythmBeat.Visuals;

namespace VRRhythmBeat.EditorTools
{
    /// <summary>
    /// [VR Rhythm Beat - Canon] 4개 정식 씬(로비 / 노래 선택 / 게임 / 결과),
    /// 3개 난이도 채보 에셋, URP 머티리얼, 오브젝트 풀 프리팹, Build Settings를
    /// 자동으로 생성·연결하는 에디터 빌더.
    ///
    /// [InitializeOnLoad]를 통해 스크립트 컴파일 완료 시 4개 씬이 아직 없으면
    /// 별도 메뉴 클릭 없이 자동으로 생성하며, 01_Lobby 씬을 열어 즉시 실행 가능한 상태로 만듭니다.
    /// </summary>
    [InitializeOnLoad]
    public static class VRRhythmSceneBuilder
    {
        private const string ScenesDir = "Assets/Scenes";
        private const string MaterialsDir = "Assets/Materials";
        private const string PrefabsDir = "Assets/Prefabs";
        private const string BeatmapsDir = "Assets/Beatmaps";
        private const string MeshesDir = "Assets/Meshes";
        private const string UiAssetsDir = "Assets/UI";

        private const string CoreScenePath = ScenesDir + "/00_VRCore.unity";
        private const string GameStageScenePath = ScenesDir + "/01_GameStage.unity";

        private static readonly string[] ObsoleteScenePaths =
        {
            ScenesDir + "/01_Lobby.unity",
            ScenesDir + "/02_SongSelect.unity",
            ScenesDir + "/03_Game.unity",
            ScenesDir + "/04_Result.unity"
        };

        private const string XROriginPrefabPath =
            "Assets/Samples/XR Interaction Toolkit/3.6.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        private const string LayoutVersionPrefKey = "VRRhythmBeat_LayoutVersion";
        private const string CurrentLayoutVersion = "v28_qa_pass2_polish";

        // 실제 사용 리소스 경로 (우주 은하수 하이웨이 클린 세트 — 미사용 에셋 패키지 전면 정리)
        private const string SpaceSkyboxMatPath = "Assets/Space Skybox/Skybox/Skybox7.mat";
        private const string SfxUiClickPath = "Assets/Audio/SFX/Click_Mid-High.wav";
        private const string SfxPadTapPath = "Assets/Audio/SFX/Impact_1.wav";
        private const string SfxPerfectChimePath = "Assets/Audio/SFX/Ting_Pitched_Up.wav";
        private const string SfxGoodChimePath = "Assets/Audio/SFX/Ting_Pitched_Down.wav";

        // 고해상도 파티클 텍스처 경로 (필요한 5종만 Assets/UI/VFX/에 보관)
        private const string ParticlePackSparkTexPath = "Assets/UI/VFX/SparkParticle.tif";
        private const string ParticlePackShockwaveTexPath = "Assets/UI/VFX/shockwave.tif";
        private const string ParticlePackSoftOrbTexPath = "Assets/UI/VFX/RoundSoftParticle.tif";
        private const string ParticlePackDustMoteTexPath = "Assets/UI/VFX/DustMote.png";
        private const string ParticlePackTwinkleTexPath = "Assets/UI/VFX/Twinkle.png";
        private const string ParticlePackCloudsTexPath = "Assets/UI/VFX/DustMote.png";
        private const string ParticlePackWaterNormalPath = "Assets/UI/VFX/DustMote.png";

        private const string TwilightSeaTexPath = UiAssetsDir + "/TwilightSeaAlbedo.png";
        private const string LaneHoloTexPath = UiAssetsDir + "/LaneTrackHoloTex.png";
        private const string NoteCoreTexPath = UiAssetsDir + "/NoteCoreBarTex.png";
        private const string HitReceptorTexPath = UiAssetsDir + "/HitReceptorPadTex.png";
        private const string CosmicPlanetTexPath = UiAssetsDir + "/CosmicPlanetAlbedo.png";
        private const string FadeAudioAssetPath = "Assets/Audio/NCS_Fade.wav";
        private const string VolumeProfilePath = "Assets/Settings/VRRhythmVolumeProfile.asset";
        private const string SoftUiSpritePath = UiAssetsDir + "/SoftBorderlessRect.png";
        private const string TwilightSkyTexPath = UiAssetsDir + "/TwilightCoastSky.png";
        private const string KoreanFontTtfPath = UiAssetsDir + "/Fonts/MalgunGothic.ttf";
        private const string KoreanFontSdfPath = UiAssetsDir + "/Fonts/MalgunGothic_SDF.asset";
        private const string KoreanBoldFontTtfPath = UiAssetsDir + "/Fonts/MalgunGothicBold.ttf";
        private const string KoreanBoldFontSdfPath = UiAssetsDir + "/Fonts/MalgunGothic_Bold_SDF.asset";

        // 딥 스페이스 스모크 글래스 & 아이스 시안 통일 UI 팔레트 (황토색/갈색 주황 완전 제거!)
        private static readonly Color UiTextPrimary = new Color(0.95f, 0.97f, 1.00f, 0.98f);
        private static readonly Color UiTextSecondary = new Color(0.76f, 0.84f, 0.94f, 0.84f);
        private static readonly Color UiTextMuted = new Color(0.58f, 0.68f, 0.82f, 0.68f);
        private static readonly Color UiAccentSky = new Color(0.42f, 0.84f, 1.00f, 1f);
        private static readonly Color UiAccentAmber = new Color(0.94f, 0.82f, 0.48f, 1f);
        private static readonly Color UiGlassBackdrop = new Color(0.032f, 0.052f, 0.112f, 0.64f);
        private static readonly Color UiGlassSubtle = new Color(0.045f, 0.075f, 0.155f, 0.50f);
        private static readonly Color UiPillNeutral = new Color(0.16f, 0.24f, 0.38f, 0.36f);
        private static readonly Color UiPillPrimary = new Color(0.18f, 0.56f, 0.86f, 0.74f);
        private static readonly Color UiPillWarm = new Color(0.32f, 0.38f, 0.78f, 0.72f);

        private const float SpawnLocalZ = 15.5f;
        private const float SpawnLocalY = 1.52f;
        private const float HitButtonRadius = 1.08f;
        private const float NoteHeightOffset = 0.068f;
        private const float DefaultNoteSpeed = 8.0f;
        private const float RailWidth = 0.38f;

        private struct CurvedLaneSpec
        {
            public string Name;
            public float YawDeg;   // 넓은 0.38m 레일 기준 여유 간격(28°, 중심 52.8cm / 빈 공간 14.8cm)을 확보한 4레일 각도
            public float HitY;     // 편안한 허리~아래가슴 드럼 타격 높이 (0.81m ~ 0.85m)
            public float RollDeg;  // 외곽 레일 살짝 안쪽 기울기
            public float SpawnX;   // 먼 정면 지평선 X 좌표 (1.4m 간격으로 시원하게 분리)
        }

        // 넓고 시원한 4레일 수평 반원 아치 (좌 -> 우: 0~3)
        // 레일 폭 38cm + 인접 레일 빈 공간 약 15cm, 전방 1.08m 배치로 4개 패드와 넓은 노드가 한눈에 들어옴
        private static readonly CurvedLaneSpec[] LaneSpecs =
        {
            new CurvedLaneSpec { Name = "Lane_0_FarLeft",   YawDeg = -42f, HitY = 0.85f, RollDeg = -9.0f, SpawnX = -2.10f },
            new CurvedLaneSpec { Name = "Lane_1_MidLeft",   YawDeg = -14f, HitY = 0.81f, RollDeg = -3.0f, SpawnX = -0.70f },
            new CurvedLaneSpec { Name = "Lane_2_MidRight",  YawDeg =  14f, HitY = 0.81f, RollDeg =  3.0f, SpawnX =  0.70f },
            new CurvedLaneSpec { Name = "Lane_3_FarRight",  YawDeg =  42f, HitY = 0.85f, RollDeg =  9.0f, SpawnX =  2.10f },
        };

        private static bool _autoBuildScheduled;

        static VRRhythmSceneBuilder()
        {
            // Unity 에디터 Game 뷰의 Mute Audio가 켜져 있으면 리듬 게임 음원이 안 들리므로 자동 해제
            if (EditorUtility.audioMasterMute)
            {
                EditorUtility.audioMasterMute = false;
                Debug.Log("[VR Rhythm Beat] Unity 에디터 'Mute Audio' 설정을 자동으로 해제했습니다.");
            }

            if (_autoBuildScheduled) return;
            _autoBuildScheduled = true;
            EditorApplication.delayCall += AutoBuildOrUpgradeScenes;
        }

        private static void AutoBuildOrUpgradeScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Application.isBatchMode)
            {
                return;
            }

            bool allScenesExist =
                File.Exists(CoreScenePath) &&
                File.Exists(GameStageScenePath);

            if (!allScenesExist)
            {
                BuildAllScenesAndAssets();
                EditorPrefs.SetString(LayoutVersionPrefKey, CurrentLayoutVersion);
                return;
            }

            // 기존에 생성된 씬들이 구버전이면 자동으로 영속 코어 + 애디티브 스테이지 구조로 업그레이드
            if (EditorPrefs.GetString(LayoutVersionPrefKey, "") != CurrentLayoutVersion)
            {
                BuildAllScenesAndAssets();
                EditorPrefs.SetString(LayoutVersionPrefKey, CurrentLayoutVersion);
                Debug.Log("[VR Rhythm Beat] 영속 코어(00_VRCore) + 경량 애디티브 스테이지(01_GameStage) 2씬 최적화 구조로 자동 업그레이드 완료!");
            }
        }

        /// <summary>
        /// 01_GameStage 애디티브 씬과 게임 공용 프리팹만 최신 스펙으로 재생성합니다.
        /// </summary>
        public static void RebuildGameSceneOnly()
        {
            BuildAllScenesAndAssets();
        }

        /// <summary>
        /// 영속 코어(00_VRCore) + 애디티브 게임 스테이지(01_GameStage) 2씬 및 모든 공용 에셋을 일괄 생성합니다.
        /// </summary>
        [MenuItem("VR Rhythm Beat/Rebuild Optimized 2-Scene Architecture (Core + Additive GameStage)", false, 10)]
        public static void BuildAllScenesAndAssets()
        {
            EnsureDirectories();
            EnsurePhysicsLayersAndMatrix();

            // 1. 미니멀 코스믹 딥 스페이스 글래스 & 아이스 시안 통일 팔레트 머티리얼 생성 (레거시 미사용 머티리얼 생성 안 함)
            Material floorMat = null;
            Material trackMat = CreateOrUpdateHoloLaneMaterial($"{MaterialsDir}/Mat_LaneTrack.mat");
            Material edgeMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_LaneEdge.mat", new Color(0.52f, 0.80f, 1.00f), new Color(0.36f, 0.72f, 1.00f) * 0.72f, 0.25f, 0.12f);
            Material hitPadMat = CreateOrUpdateHitReceptorMaterial($"{MaterialsDir}/Mat_HitPadOrange.mat");
            Material hitFrameGoldMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_HitPadFrameGold.mat", new Color(0.68f, 0.90f, 1.00f), new Color(0.42f, 0.80f, 1.00f) * 0.86f, 0.28f, 0.15f);
            Material noteBaseMat = null;
            Material noteBlueMat = CreateOrUpdateNoteCoreMaterial($"{MaterialsDir}/Mat_NoteBlue.mat");
            Material stickHandleMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_StickHandle.mat", new Color(0.075f, 0.095f, 0.145f), Color.black, 0.56f, 0.78f);
            Material stickRodMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_StickRod.mat", new Color(0.92f, 0.97f, 1.00f), new Color(0.42f, 0.82f, 1.00f) * 1.55f, 0.35f, 0.08f);
            Texture2D sparkTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackSparkTexPath);
            Texture2D shockwaveTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackShockwaveTexPath);
            Texture2D softOrbTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackSoftOrbTexPath);
            Texture2D dustMoteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackDustMoteTexPath);
            Texture2D twinkleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackTwinkleTexPath);

            Material vfxPerfectMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxPerfect.mat", new Color(0.34f, 0.84f, 1.00f, 1f), sparkTex);
            Material vfxGoodMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxGood.mat", new Color(0.26f, 0.94f, 0.62f, 1f), sparkTex);
            Material vfxPerfectWaveMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxPerfectWave.mat", new Color(0.38f, 0.86f, 1.00f, 1f), shockwaveTex);
            Material vfxGoodWaveMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxGoodWave.mat", new Color(0.28f, 0.95f, 0.64f, 1f), shockwaveTex);
            Material vfxPerfectCoreMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxPerfectCore.mat", new Color(0.70f, 0.94f, 1.00f, 1f), twinkleTex);
            Material vfxGoodCoreMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxGoodCore.mat", new Color(0.58f, 1.00f, 0.78f, 1f), twinkleTex);
            Material vfxPerfectTwinkleMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxPerfectTwinkle.mat", new Color(0.80f, 0.95f, 1.00f, 1f), dustMoteTex);
            Material vfxGoodMoteMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_VfxGoodMote.mat", new Color(0.60f, 0.98f, 0.80f, 1f), dustMoteTex);
            Material stickTrailMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_StickTrail.mat", new Color(0.48f, 0.86f, 1.00f, 0.68f), softOrbTex);
            CreateOrUpdateFadeMaterial($"{MaterialsDir}/Mat_VRScreenFade.mat");

            // 보더리스 둥근 글래스 UI 스프라이트 & 한글/유니코드 지원 동적 TMP 폰트 생성
            CreateOrUpdateSoftUiSprite();
            CreateOrUpdateKoreanFontAsset();

            // 2. 공용 프리팹 생성 (정밀 가공 슬림 에너지 세이버 스틱 + 모던 샤프 아케이드 타격 VFX)
            NoteController notePrefab = CreateNoteCubePrefab(noteBlueMat, noteBaseMat);
            StickController stickPrefab = CreateStickPrefab(stickHandleMat, stickRodMat, stickTrailMat);
            ParticleSystem perfectVfxPrefab = CreateHitVfxPrefab(
                $"{PrefabsDir}/HitVfxPerfect.prefab",
                isPerfect: true,
                sparkMat: vfxPerfectMat,
                waveMat: vfxPerfectWaveMat,
                coreMat: vfxPerfectCoreMat,
                accentMat: vfxPerfectTwinkleMat,
                primaryColor: new Color(0.28f, 0.82f, 1.00f),
                highlightColor: new Color(0.88f, 0.98f, 1.00f));
            ParticleSystem goodVfxPrefab = CreateHitVfxPrefab(
                $"{PrefabsDir}/HitVfxGood.prefab",
                isPerfect: false,
                sparkMat: vfxGoodMat,
                waveMat: vfxGoodWaveMat,
                coreMat: vfxGoodCoreMat,
                accentMat: vfxGoodMoteMat,
                primaryColor: new Color(0.24f, 0.94f, 0.62f),
                highlightColor: new Color(0.82f, 1.00f, 0.90f));

            // 3. 실제 추가된 NCS_Fade.wav 오디오 로드 및 4개 채보(시연용 60초 + Easy/Normal/Hard) 생성/갱신
            AudioClip fadeClip = LoadFadeAudioClip();
            BeatmapData fadeShowcase = CreateOrUpdateBeatmap($"{BeatmapsDir}/Fade_Showcase60s.asset", b => b.PopulateFadeShowcase60s(fadeClip));
            BeatmapData fadeEasy = CreateOrUpdateBeatmap($"{BeatmapsDir}/Fade_Easy.asset", b => b.PopulateFadeEasy(fadeClip));
            BeatmapData fadeNormal = CreateOrUpdateBeatmap($"{BeatmapsDir}/Fade_Normal.asset", b => b.PopulateFadeNormal(fadeClip));
            BeatmapData fadeHard = CreateOrUpdateBeatmap($"{BeatmapsDir}/Fade_Hard.asset", b => b.PopulateFadeHard(fadeClip));
            BeatmapData[] allCharts = { fadeShowcase, fadeEasy, fadeNormal, fadeHard };

            // URP Soft Bloom + Subtle Vignette 포스트 프로세싱 프로파일 생성
            CreateOrUpdateVolumeProfile();

            AssetDatabase.SaveAssets();

            // 4. 최적화된 2개 씬 생성:
            //    [0] 00_VRCore.unity     : 영속 XR Rig(NearFarInteractor 그랩 최적화) + 파빌리온 환경 + 통합 메뉴
            //    [1] 01_GameStage.unity  : 경량 애디티브 4레일 게임 스테이지 + XRGrabInteractable 드럼스틱 도크
            BuildPersistentCoreScene(floorMat, allCharts, fadeNormal);
            BuildAdditiveGameStageScene(trackMat, edgeMat, hitPadMat, notePrefab, stickPrefab, perfectVfxPrefab, goodVfxPrefab, fadeNormal);

            // 5. 구버전 4개 중복 씬 및 구 6레일 잔여 메시 정리 + Build Settings 2씬 등록
            CleanupObsoleteScenesAndMeshes();
            RegisterBuildSettings();
            EditorPrefs.SetString(LayoutVersionPrefKey, CurrentLayoutVersion);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 6. 영속 코어 씬(00_VRCore)을 열어 즉시 Play 가능하도록 준비
            EditorSceneManager.OpenScene(CoreScenePath, OpenSceneMode.Single);
            Debug.Log("[VR Rhythm Beat] 00_VRCore(영속 코어+통합 메뉴) + 01_GameStage(애디티브 스테이지) 2씬 최적화 구축 완료!");
        }

        private static void CleanupObsoleteScenesAndMeshes()
        {
            foreach (string oldPath in ObsoleteScenePaths)
            {
                if (File.Exists(oldPath))
                {
                    AssetDatabase.DeleteAsset(oldPath);
                }
            }

            // 6레일 -> 4레일 축소로 더 이상 사용하지 않는 4, 5번 레일 메시 자동 정리
            string[] obsoleteMeshes =
            {
                $"{MeshesDir}/CurvedLaneSurface_4.asset",
                $"{MeshesDir}/CurvedLaneSurface_5.asset",
                $"{MeshesDir}/CurvedEdgeL_4.asset",
                $"{MeshesDir}/CurvedEdgeL_5.asset",
                $"{MeshesDir}/CurvedEdgeR_4.asset",
                $"{MeshesDir}/CurvedEdgeR_5.asset"
            };
            foreach (string meshPath in obsoleteMeshes)
            {
                if (File.Exists(meshPath))
                {
                    AssetDatabase.DeleteAsset(meshPath);
                }
            }
        }

        // =========================================================================
        // Scene 0: 00_VRCore.unity (영속 VR 코어 + 파빌리온 환경 + 통합 메뉴)
        // =========================================================================
        private static void BuildPersistentCoreScene(
            Material floorMat,
            BeatmapData[] charts,
            BeatmapData quickPlayBeatmap)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject menuDecorativeArch = SetupCommonArenaEnvironment(floorMat, includeDecorativeArch: true);

            // NewScene 직후 에셋 핸들을 신선하게 재로드해 UnloadUnusedAssets 영향 원천 차단
            quickPlayBeatmap = AssetDatabase.LoadAssetAtPath<BeatmapData>($"{BeatmapsDir}/Fade_Normal.asset") ?? quickPlayBeatmap;
            charts = new[]
            {
                AssetDatabase.LoadAssetAtPath<BeatmapData>($"{BeatmapsDir}/Fade_Showcase60s.asset"),
                AssetDatabase.LoadAssetAtPath<BeatmapData>($"{BeatmapsDir}/Fade_Easy.asset"),
                AssetDatabase.LoadAssetAtPath<BeatmapData>($"{BeatmapsDir}/Fade_Normal.asset"),
                AssetDatabase.LoadAssetAtPath<BeatmapData>($"{BeatmapsDir}/Fade_Hard.asset")
            };

            // 영속 XR Rig (NearFarInteractor 그랩 최적화) + VR 화면 페이더
            Camera xrCam = SetupXRRigAndUIInfra(out VRScreenFader screenFader, out VRStickRigBootstrap stickBootstrap);

            // 통합 메뉴 루트 (로비 / 곡 선택 / 결과 — 씬 재로딩 없이 0ms 즉각 크로스페이드)
            GameObject menuStageRoot = new GameObject("MenuStageRoot");
            MenuViewController menuView = menuStageRoot.AddComponent<MenuViewController>();

            // 1) Lobby Canvas (초기 활성 — 상단 원형 스펙트럼과 겹치지 않는 y=1.34f 깔끔 배치)
            Canvas lobbyCanvas = CreateVRWorldCanvas("LobbyCanvas", new Vector3(0f, 1.34f, 2.65f), new Vector2(1020f, 700f), 0.00205f, xrCam);
            lobbyCanvas.transform.SetParent(menuStageRoot.transform, true);
            CanvasGroup lobbyGroup = EnsureCanvasGroup(lobbyCanvas.gameObject, visible: true);
            CreatePanelBackground(lobbyCanvas.transform, UiGlassBackdrop);

            CreateTmpText(lobbyCanvas.transform, "SubHeader", "4-LANE VR RHYTHM", new Vector2(0, 268), new Vector2(900, 36), 19, UiTextMuted, bold: false);
            CreateTmpText(lobbyCanvas.transform, "MainTitle", "VR RHYTHM BEAT", new Vector2(0, 198), new Vector2(920, 96), 74, UiTextPrimary, bold: true);
            CreateTmpText(lobbyCanvas.transform, "EditionTag", "ALAN WALKER  |  FADE", new Vector2(0, 128), new Vector2(740, 42), 24, UiAccentAmber, bold: false);

            Button songSelectBtn = CreateVRButton(lobbyCanvas.transform, "SongSelectButton", "SONG SELECT", new Vector2(0, 26), new Vector2(440, 80), UiPillPrimary, 32, bold: true);
            Button quickPlayBtn = CreateVRButton(lobbyCanvas.transform, "QuickPlayButton", "QUICK PLAY", new Vector2(0, -70), new Vector2(440, 72), UiPillWarm, 28, bold: true);

            Button volDownBtn = CreateVRButton(lobbyCanvas.transform, "LobbyVolumeDownButton", "-", new Vector2(-162, -162), new Vector2(68, 48), UiPillNeutral, 26, bold: true);
            TMP_Text volValText = CreateTmpText(lobbyCanvas.transform, "LobbyVolumeValueText", "SOUND   100%", new Vector2(0, -162), new Vector2(240, 48), 21, UiTextSecondary, bold: true);
            Button volUpBtn = CreateVRButton(lobbyCanvas.transform, "LobbyVolumeUpButton", "+", new Vector2(162, -162), new Vector2(68, 48), UiPillNeutral, 26, bold: true);

            Button quitBtn = CreateVRButton(lobbyCanvas.transform, "QuitButton", "QUIT", new Vector2(0, -248), new Vector2(240, 52), UiPillNeutral, 21, bold: false);

            AudioClip uiClickSfx = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxUiClickPath);
            LobbyUIController lobbyCtrl = lobbyCanvas.gameObject.AddComponent<LobbyUIController>();
            lobbyCtrl.Configure(songSelectBtn, quickPlayBtn, quitBtn, quickPlayBeatmap, volDownBtn, volUpBtn, volValText, uiClickSfx);

            // 2) SongSelect Canvas (상단 원형 스펙트럼과 겹치지 않는 y=1.34f 배치 + 다크 글래스 상세 카드)
            Canvas selectCanvas = CreateVRWorldCanvas("SongSelectCanvas", new Vector3(0f, 1.34f, 2.65f), new Vector2(1320f, 780f), 0.00188f, xrCam);
            selectCanvas.transform.SetParent(menuStageRoot.transform, true);
            CanvasGroup selectGroup = EnsureCanvasGroup(selectCanvas.gameObject, visible: false);
            CreatePanelBackground(selectCanvas.transform, UiGlassBackdrop);

            CreateTmpText(selectCanvas.transform, "HeaderTitle", "SELECT DIFFICULTY", new Vector2(0, 336), new Vector2(1100, 56), 34, UiTextPrimary, bold: true);

            Button[] cardButtons = new Button[charts.Length];
            Image[] cardBgs = new Image[charts.Length];

            for (int i = 0; i < charts.Length; i++)
            {
                BeatmapData c = charts[i];
                float yPos = 204f - i * 124f;
                Color diffCol = SongSelectUIController.GetDifficultyColor(c.difficultyLabel);
                string hex = ColorUtility.ToHtmlStringRGB(diffCol);
                string label = $"<color=#{hex}><b>{c.songTitle}</b></color>\n<size=18><color=#{hex}>{c.difficultyLabel}</color>   <color=#96A7BA>|   {c.bpm:0} BPM   |   {c.notes.Count} Notes</color></size>";

                Color cardInitialBg = (i == 2) ? new Color(0.11f, 0.34f, 0.60f, 0.76f) : UiPillNeutral;
                Button cardBtn = CreateVRButton(
                    selectCanvas.transform,
                    $"SongCard_{i}_{c.difficultyLabel}",
                    label,
                    new Vector2(-315f, yPos),
                    new Vector2(570f, 106f),
                    cardInitialBg,
                    30,
                    bold: true);

                cardButtons[i] = cardBtn;
                cardBgs[i] = cardBtn.GetComponent<Image>();
            }

            GameObject detailBg = new GameObject("DetailPanelBG");
            detailBg.transform.SetParent(selectCanvas.transform, false);
            Image detailImg = detailBg.AddComponent<Image>();
            ApplySoftSprite(detailImg, UiGlassSubtle);
            RectTransform detailRt = detailBg.GetComponent<RectTransform>();
            detailRt.anchoredPosition = new Vector2(310f, 22f);
            detailRt.sizeDelta = new Vector2(590f, 476f);

            TMP_Text detailTitle = CreateTmpText(selectCanvas.transform, "SelectedTitle", "FADE", new Vector2(310f, 206f), new Vector2(540f, 68f), 48, UiAccentSky, bold: true);
            TMP_Text detailDiff = CreateTmpText(selectCanvas.transform, "SelectedDiff", "NORMAL", new Vector2(310f, 150f), new Vector2(540f, 36f), 22, UiAccentSky, bold: true);
            TMP_Text detailMeta = CreateTmpText(selectCanvas.transform, "SelectedMeta", "Alan Walker   |   4:24   |   90 BPM   |   829 Notes", new Vector2(310f, 104f), new Vector2(540f, 34f), 18, UiTextMuted, bold: false);
            TMP_Text bestText = CreateTmpText(selectCanvas.transform, "BestRecordText", "BEST   --", new Vector2(310f, 56f), new Vector2(540f, 36f), 22, UiAccentAmber, bold: true);
            TMP_Text detailDesc = CreateTmpText(selectCanvas.transform, "SelectedDesc", "Balanced Rhythm  |  Double Hits", new Vector2(310f, 4f), new Vector2(520f, 44f), 19, UiTextSecondary, bold: false);

            Button speedDownBtn = CreateVRButton(selectCanvas.transform, "SpeedDownButton", "-", new Vector2(130f, -86f), new Vector2(64f, 46f), UiPillNeutral, 26, bold: true);
            TMP_Text speedValText = CreateTmpText(selectCanvas.transform, "SpeedValueText", "SPEED   8.0", new Vector2(310f, -86f), new Vector2(260f, 46f), 20, UiTextSecondary, bold: false);
            Button speedUpBtn = CreateVRButton(selectCanvas.transform, "SpeedUpButton", "+", new Vector2(490f, -86f), new Vector2(64f, 46f), UiPillNeutral, 26, bold: true);

            Button offsetDownBtn = CreateVRButton(selectCanvas.transform, "OffsetDownButton", "-10", new Vector2(130f, -150f), new Vector2(68f, 44f), UiPillNeutral, 19, bold: false);
            TMP_Text offsetValText = CreateTmpText(selectCanvas.transform, "OffsetValueText", "SYNC   +0 ms", new Vector2(310f, -150f), new Vector2(260f, 44f), 20, UiTextSecondary, bold: false);
            Button offsetUpBtn = CreateVRButton(selectCanvas.transform, "OffsetUpButton", "+10", new Vector2(490f, -150f), new Vector2(68f, 44f), UiPillNeutral, 19, bold: false);

            Button backBtn = CreateVRButton(selectCanvas.transform, "BackButton", "< BACK", new Vector2(-315f, -310f), new Vector2(240f, 62f), UiPillNeutral, 21, bold: false);
            Button playBtn = CreateVRButton(selectCanvas.transform, "PlayStageButton", "PLAY", new Vector2(310f, -310f), new Vector2(440f, 78f), UiPillWarm, 34, bold: true);

            AudioClip uiStartSfx = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxPerfectChimePath);
            SongSelectUIController selectCtrl = selectCanvas.gameObject.AddComponent<SongSelectUIController>();
            selectCtrl.Configure(
                charts,
                cardButtons,
                cardBgs,
                speedDownBtn,
                speedUpBtn,
                playBtn,
                backBtn,
                detailTitle,
                detailDiff,
                detailMeta,
                detailDesc,
                speedValText,
                bestText,
                offsetDownBtn,
                offsetUpBtn,
                offsetValText,
                uiClickSfx,
                uiStartSfx);

            // 3) Result Canvas (등급 & 점수 최우선 강조, 상단 원형 스펙트럼과 겹치지 않는 y=1.34f 배치)
            Canvas resultCanvas = CreateVRWorldCanvas("ResultCanvas", new Vector3(0f, 1.34f, 2.65f), new Vector2(1100f, 700f), 0.00202f, xrCam);
            resultCanvas.transform.SetParent(menuStageRoot.transform, true);
            CanvasGroup resultGroup = EnsureCanvasGroup(resultCanvas.gameObject, visible: false);
            CreatePanelBackground(resultCanvas.transform, UiGlassBackdrop);

            CreateTmpText(resultCanvas.transform, "StageClearTitle", "STAGE RESULT", new Vector2(0, 286), new Vector2(920, 42), 24, UiTextMuted, bold: false);
            TMP_Text headerText = CreateTmpText(resultCanvas.transform, "SongHeaderText", "FADE   |   NORMAL", new Vector2(0, 232), new Vector2(980, 48), 30, UiAccentSky, bold: true);
            TMP_Text gradeText = CreateTmpText(resultCanvas.transform, "GradeText", "S", new Vector2(0, 102), new Vector2(360, 175), 140, UiAccentAmber, bold: true);
            TMP_Text resScoreText = CreateTmpText(resultCanvas.transform, "FinalScoreText", "FINAL SCORE   0", new Vector2(0, -24), new Vector2(920, 66), 46, UiTextPrimary, bold: true);
            TMP_Text accText = CreateTmpText(resultCanvas.transform, "AccuracyText", "ACCURACY  100.0%   |   MAX COMBO  0", new Vector2(0, -90), new Vector2(920, 38), 22, UiTextSecondary, bold: false);
            TMP_Text breakdownText = CreateTmpText(resultCanvas.transform, "BreakdownText", "PERFECT  0    |    GOOD  0    |    MISS  0", new Vector2(0, -138), new Vector2(920, 36), 20, UiTextMuted, bold: false);

            Button resRetryBtn = CreateVRButton(resultCanvas.transform, "RetryButton", "RETRY", new Vector2(-300f, -244f), new Vector2(260f, 72f), UiPillWarm, 28, bold: true);
            Button resSelectBtn = CreateVRButton(resultCanvas.transform, "SongSelectButton", "SONG SELECT", new Vector2(0f, -244f), new Vector2(280f, 72f), UiPillPrimary, 25, bold: true);
            Button resLobbyBtn = CreateVRButton(resultCanvas.transform, "LobbyButton", "LOBBY", new Vector2(300f, -244f), new Vector2(220f, 64f), UiPillNeutral, 21, bold: false);

            ResultUIController resCtrl = resultCanvas.gameObject.AddComponent<ResultUIController>();
            resCtrl.Configure(headerText, gradeText, resScoreText, accText, breakdownText, resRetryBtn, resSelectBtn, resLobbyBtn, uiStartSfx, uiClickSfx);

            menuView.Configure(menuStageRoot, menuDecorativeArch, lobbyGroup, selectGroup, resultGroup);

            // 영속 세션 매니저 배치 및 코어 컴포넌트 연결
            GameObject sessionObj = new GameObject("GameSessionManager");
            GameSessionManager session = sessionObj.AddComponent<GameSessionManager>();
            session.ConfigureCoreReferences(menuView, screenFader, stickBootstrap);
            session.SelectSong(quickPlayBeatmap);

            EditorSceneManager.SaveScene(scene, CoreScenePath);
        }

        // =========================================================================
        // Scene 1: 01_GameStage.unity (경량 애디티브 4레일 게임 스테이지 + 그랩 스틱 도크)
        // =========================================================================
        private static void BuildAdditiveGameStageScene(
            Material trackMat,
            Material edgeMat,
            Material hitPadMat,
            NoteController notePrefab,
            StickController stickPrefab,
            ParticleSystem perfectVfxPrefab,
            ParticleSystem goodVfxPrefab,
            BeatmapData defaultBeatmap)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 이전 NewScene 호출 시 UnloadUnusedAssets로 해제될 수 있는 머티리얼·프리팹·채보·오디오를 신선하게 재로드
            trackMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_LaneTrack.mat") ?? trackMat;
            edgeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_LaneEdge.mat") ?? edgeMat;
            hitPadMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_HitPadOrange.mat") ?? hitPadMat;

            GameObject notePrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/NoteCube.prefab");
            notePrefab = notePrefabGo != null ? notePrefabGo.GetComponent<NoteController>() : notePrefab;

            GameObject stickPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/VRStick.prefab");
            stickPrefab = stickPrefabGo != null ? stickPrefabGo.GetComponent<StickController>() : stickPrefab;

            GameObject perfVfxGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/HitVfxPerfect.prefab");
            perfectVfxPrefab = perfVfxGo != null ? perfVfxGo.GetComponent<ParticleSystem>() : perfectVfxPrefab;

            GameObject goodVfxGo = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsDir}/HitVfxGood.prefab");
            goodVfxPrefab = goodVfxGo != null ? goodVfxGo.GetComponent<ParticleSystem>() : goodVfxPrefab;

            defaultBeatmap = AssetDatabase.LoadAssetAtPath<BeatmapData>($"{BeatmapsDir}/Fade_Normal.asset") ?? defaultBeatmap;
            AudioClip freshFadeClip = AssetDatabase.LoadAssetAtPath<AudioClip>(FadeAudioAssetPath);
            if (defaultBeatmap != null && defaultBeatmap.audioClip == null && freshFadeClip != null)
            {
                defaultBeatmap.audioClip = freshFadeClip;
                EditorUtility.SetDirty(defaultBeatmap);
            }

            // 핵심 매니저 계층 (01_GameStage 단독 실행 시에도 00_VRCore를 자동 로드하는 부트스트래퍼 포함)
            GameObject managersRoot = new GameObject("RhythmGameManagers");
            managersRoot.AddComponent<AdditiveCoreAutoLoader>();

            GameObject poolerObj = new GameObject("NotePooler");
            poolerObj.transform.SetParent(managersRoot.transform, false);
            NotePooler notePooler = poolerObj.AddComponent<NotePooler>();
            notePooler.ConfigurePrefab(notePrefab, 200);

            GameObject vfxObj = new GameObject("VfxPooler");
            vfxObj.transform.SetParent(managersRoot.transform, false);
            VfxPooler vfxPooler = vfxObj.AddComponent<VfxPooler>();
            vfxPooler.ConfigurePrefabs(perfectVfxPrefab, goodVfxPrefab, 20);

            GameObject judgeObj = new GameObject("JudgmentManager");
            judgeObj.transform.SetParent(managersRoot.transform, false);
            JudgmentManager judgmentManager = judgeObj.AddComponent<JudgmentManager>();

            GameObject conductorObj = new GameObject("RhythmConductor");
            conductorObj.transform.SetParent(managersRoot.transform, false);
            RhythmConductor conductor = conductorObj.AddComponent<RhythmConductor>();

            // 4레일 수평 반원형 아치(전방 1.02m, 허리 높이 0.81~0.84m — 노드와 패드가 한눈에 들어옴)
            int laneCount = LaneSpecs.Length;
            GameObject trackRoot = new GameObject("CurvedCockpitArchRoot");
            CockpitHeightCalibrator heightCalibrator = trackRoot.AddComponent<CockpitHeightCalibrator>();

            // 스틱 그랩 전까지 숨겨두었다가 그랩 완료 시 시야 확장과 함께 드러나는 스테이지 비주얼 루트
            GameObject stageVisualsRoot = new GameObject("StageVisualsRoot");
            stageVisualsRoot.transform.SetParent(trackRoot.transform, false);

            Transform[] laneParents = new Transform[laneCount];
            HitPadButton[] hitPads = new HitPadButton[laneCount];

            // 스모크 글래스 하이웨이 & 정밀 에너지 세이버와 100% 통일되는 순수 발광 이중 V자 홀로그램 레이저 크래들 (검은 핀/덩어리 제로!)
            Material hitFrameGoldMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_HitPadFrameGold.mat") ?? edgeMat;
            Material padWhiteAccentMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_StickRod.mat") ?? hitFrameGoldMat;
            AudioClip sfPadTap = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxPadTapPath);
            AudioClip sfPerfectChime = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxPerfectChimePath);
            AudioClip sfGoodChime = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxGoodChimePath);

            Mesh padChevronFieldMesh = BuildAndSaveChevronWingMesh($"{MeshesDir}/HitPadOrangeCushion.asset", 0.178f, 0.056f, 0.068f, 0.008f, 0.003f);
            Mesh padFrontChevronRail = BuildAndSaveChevronWingMesh($"{MeshesDir}/HitPadGlowRing.asset", 0.184f, 0.058f, 0.012f, 0.009f, 0.003f);
            Mesh padRearChevronRail = BuildAndSaveChevronWingMesh($"{MeshesDir}/HitPadRearChevron.asset", 0.160f, 0.050f, 0.007f, 0.006f, 0.002f);

            for (int i = 0; i < laneCount; i++)
            {
                CurvedLaneSpec spec = LaneSpecs[i];
                GameObject laneObj = new GameObject(spec.Name);
                laneObj.transform.SetParent(stageVisualsRoot.transform, false);
                laneObj.transform.position = Vector3.zero;
                laneObj.transform.rotation = Quaternion.identity;
                laneParents[i] = laneObj.transform;

                float rad = spec.YawDeg * Mathf.Deg2Rad;
                Vector3 radialOut = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));

                Vector3 p0 = new Vector3(radialOut.x * HitButtonRadius, spec.HitY, radialOut.z * HitButtonRadius);
                Vector3 p3 = new Vector3(spec.SpawnX, SpawnLocalY, SpawnLocalZ);
                Vector3 p1 = new Vector3(p0.x * 1.34f, Mathf.Lerp(spec.HitY, SpawnLocalY, 0.25f), p0.z + 2.6f);
                Vector3 p2 = new Vector3(spec.SpawnX, SpawnLocalY, SpawnLocalZ * 0.65f);

                CurvedLaneTrack curvedTrack = laneObj.AddComponent<CurvedLaneTrack>();
                curvedTrack.Configure(p0, p1, p2, p3, spec.RollDeg);

                // 부드러운 오목 둥근 단면 3D 곡선 레일 본체
                Mesh surfaceMesh = BuildAndSaveCurvedRibbonMesh(
                    $"{MeshesDir}/CurvedLaneSurface_{i}.asset",
                    curvedTrack,
                    RailWidth,
                    0f,
                    0f,
                    48);

                GameObject railObj = new GameObject("CurvedRailSurface");
                railObj.transform.SetParent(laneObj.transform, false);
                railObj.AddComponent<MeshFilter>().sharedMesh = surfaceMesh;
                MeshRenderer railMr = railObj.AddComponent<MeshRenderer>();
                railMr.sharedMaterial = trackMat;
                railMr.shadowCastingMode = ShadowCastingMode.Off;
                railMr.receiveShadows = false;

                // 좌·우 둥근 원통형 광섬유 튜브 가이드 라인
                float halfW = RailWidth * 0.5f;
                CreateCurvedEdgeMesh(laneObj.transform, $"CurvedEdgeLeft_{i}", $"{MeshesDir}/CurvedEdgeL_{i}.asset", curvedTrack, -halfW, edgeMat);
                CreateCurvedEdgeMesh(laneObj.transform, $"CurvedEdgeRight_{i}", $"{MeshesDir}/CurvedEdgeR_{i}.asset", curvedTrack, halfW, edgeMat);

                curvedTrack.EvaluateAtDistance(0f, 0.045f, out Vector3 padPos, out Quaternion padRot);

                GameObject padObj = new GameObject($"HitPad_{i}");
                padObj.transform.SetParent(laneObj.transform, false);
                padObj.transform.SetPositionAndRotation(padPos, padRot);

                // 넓어진 패드(직경 37cm)에 맞춘 넉넉한 타격 트리거 판정 영역
                BoxCollider triggerBox = padObj.AddComponent<BoxCollider>();
                triggerBox.isTrigger = true;
                triggerBox.size = new Vector3(0.46f, 0.32f, 0.44f);
                triggerBox.center = new Vector3(0f, 0.055f, 0f);

                // 1) 전면 선명한 아이스 시안 네온 V자 리딩 엣지 레일 (검은 핀/받침판 완전 제거!)
                GameObject padRing = new GameObject("PadOuterRing");
                padRing.transform.SetParent(padObj.transform, false);
                padRing.transform.localPosition = new Vector3(0f, 0.008f, 0.036f);
                padRing.AddComponent<MeshFilter>().sharedMesh = padFrontChevronRail;
                MeshRenderer ringRend = padRing.AddComponent<MeshRenderer>();
                ringRend.sharedMaterial = hitFrameGoldMat;
                ringRend.shadowCastingMode = ShadowCastingMode.Off;
                ringRend.receiveShadows = false;

                // 2) 별빛이 비치는 순수 발광 투명 V자 홀로그램 타격 필드 (타격 시 블루/민트 선명 점등)
                GameObject buttonVisual = new GameObject("ButtonVisual_Orange");
                buttonVisual.transform.SetParent(padObj.transform, false);
                buttonVisual.transform.localPosition = new Vector3(0f, 0.004f, 0.002f);
                buttonVisual.AddComponent<MeshFilter>().sharedMesh = padChevronFieldMesh;
                MeshRenderer padRend = buttonVisual.AddComponent<MeshRenderer>();
                padRend.sharedMaterial = hitPadMat;
                padRend.shadowCastingMode = ShadowCastingMode.Off;
                padRend.receiveShadows = false;

                // 3) 후면 초슬림 순백-시안 이중 V자 홀로그램 가이드 라인
                GameObject rearChevron = new GameObject("PadInnerChevronRail");
                rearChevron.transform.SetParent(padObj.transform, false);
                rearChevron.transform.localPosition = new Vector3(0f, 0.006f, -0.038f);
                rearChevron.AddComponent<MeshFilter>().sharedMesh = padRearChevronRail;
                MeshRenderer rearRend = rearChevron.AddComponent<MeshRenderer>();
                rearRend.sharedMaterial = padWhiteAccentMat;
                rearRend.shadowCastingMode = ShadowCastingMode.Off;
                rearRend.receiveShadows = false;

                HitPadButton hitPad = padObj.AddComponent<HitPadButton>();
                hitPad.ConfigurePad(i, judgmentManager, buttonVisual.transform, sfPadTap);
                hitPads[i] = hitPad;
            }

            // 플레이어 앞 4개 리셉터 판정선을 하나로 이어주는 초슬림 아이스 시안 판정 아치 라인
            GameObject archBarRoot = BuildHorizontalCockpitArchBar(stageVisualsRoot.transform, hitFrameGoldMat);

            // 스테이지 레일 뒤쪽 공간감을 살리는 은은한 보케 흐름 + 콤보 피버 좌우 상승 보케 파티클
            BuildStageFlowParticles(stageVisualsRoot.transform);
            ParticleSystem[] feverParticles = BuildStageFeverParticles(stageVisualsRoot.transform);

            // 시야를 복잡하게 가리던 3중 와이어프레임 아치 제거 -> 깔끔한 판정 아치 라인만 BPM 펄스 연결
            var pulseTargets = new System.Collections.Generic.List<Renderer>();
            pulseTargets.AddRange(archBarRoot.GetComponentsInChildren<Renderer>());

            ArenaBeatPulse beatPulse = managersRoot.AddComponent<ArenaBeatPulse>();
            beatPulse.Configure(conductor, judgmentManager, pulseTargets.ToArray(), feverParticles);

            // 판정·콤보는 중앙 HUD에서 표시하고, 패드 위에서는 Cartoon FX 샤프 폭발 + 수직 빛기둥 + SF 크리스탈 차임음 연동
            judgmentManager.ConfigureReferences(notePooler, vfxPooler, hitPads, sfPerfectChime, sfGoodChime);
            conductor.ConfigureReferences(defaultBeatmap, notePooler, judgmentManager, laneParents, SpawnLocalZ, HitButtonRadius, NoteHeightOffset, DefaultNoteSpeed);
            conductor.SetAutoStart(false);

            AudioSource bgmSource = conductorObj.GetComponent<AudioSource>();
            if (bgmSource != null)
            {
                bgmSource.playOnAwake = false;
                bgmSource.loop = false;
                bgmSource.spatialBlend = 0f;
                bgmSource.volume = 0.35f;
                bgmSource.clip = freshFadeClip != null ? freshFadeClip : (defaultBeatmap != null ? defaultBeatmap.audioClip : null);
                EditorUtility.SetDirty(bgmSource);
            }

            // PC 에디터 보조 키보드 테스터 (1~4 타격, R 재시작, Esc 곡 선택 복귀)
            EditorKeyboardHitTester keyTester = managersRoot.AddComponent<EditorKeyboardHitTester>();
            keyTester.Configure(hitPads, conductor);

            // 눈높이 앞 XRGrabInteractable 양손 스틱 도크 ("무조건 얘를 집어라" 유도)
            GameObject dockStand = BuildGrabStickDock(stickPrefab, edgeMat, out StickController leftStick, out StickController rightStick, out GameObject[] dockMarkers);

            // 스틱 그랩 전 주변 세계를 부드럽게 가리는 암전 집중 베일 (r = 0.84m, renderQueue = 2950)
            Renderer focusVeilRenderer = BuildStageFocusVeil();

            // 눈높이 스틱 바로 위 깔끔한 그랩 유도 프롬프트 (overrideSorting=true로 암전 베일 위에 100% 선명 표시!)
            Canvas grabPromptCanvas = CreateVRWorldCanvas("GrabSticksPromptCanvas", new Vector3(0f, 1.66f, 0.72f), new Vector2(820f, 240f), 0.00084f, null);
            grabPromptCanvas.overrideSorting = true;
            grabPromptCanvas.sortingOrder = 50;
            grabPromptCanvas.gameObject.AddComponent<WorldCanvasCameraBinder>();
            CreateTmpText(grabPromptCanvas.transform, "GrabHeader", "GRAB BOTH STICKS", new Vector2(0, 56), new Vector2(780, 74), 54, UiTextPrimary, bold: true);
            TMP_Text grabStatusText = CreateTmpText(grabPromptCanvas.transform, "GrabStatus", "LEFT  --          RIGHT  --", new Vector2(0, -14), new Vector2(780, 48), 30, UiAccentAmber, bold: true);
            CreateTmpText(grabPromptCanvas.transform, "GrabSubHint", "Grip on both controllers", new Vector2(0, -68), new Vector2(780, 34), 21, UiTextMuted, bold: false);

            // =========================================================================
            // 2단 시선 분리 인게임 HUD (레퍼런스 2번 이미지 스타일)
            // 1) 중앙 투명 플로팅 존: 배경 박스 없이 COMBO + 초대형 콤보 숫자 + 판정만 깔끔하게 표시
            // =========================================================================
            Canvas centerHud = CreateVRWorldCanvas("CenterFocusHUD", new Vector3(0f, 1.64f, 4.2f), new Vector2(760f, 360f), 0.0025f, null);
            centerHud.gameObject.AddComponent<WorldCanvasCameraBinder>();
            CanvasGroup centerHudGroup = centerHud.gameObject.AddComponent<CanvasGroup>();
            centerHudGroup.interactable = false;
            centerHudGroup.blocksRaycasts = false;

            TMP_Text comboLabelText = CreateTmpText(centerHud.transform, "ComboLabelText", "", new Vector2(0, 114), new Vector2(560, 38), 24, UiTextSecondary, bold: false);
            comboLabelText.characterSpacing = 12f;
            TMP_Text comboText = CreateTmpText(centerHud.transform, "ComboText", "", new Vector2(0, 32), new Vector2(680, 124), 104, UiTextPrimary, bold: true);
            TMP_Text judgeText = CreateTmpText(centerHud.transform, "JudgmentText", "", new Vector2(0, -84), new Vector2(680, 112), 48, UiAccentSky, bold: true);

            // 2) 상단 슬림 정보바: 상단 원형 스펙트럼과 여유 간격을 두고 깔끔하게 배치
            Canvas topHud = CreateVRWorldCanvas("TopMinimalBar", new Vector3(0f, 2.38f, 5.2f), new Vector2(1200f, 96f), 0.0026f, null);
            topHud.gameObject.AddComponent<WorldCanvasCameraBinder>();
            CanvasGroup topHudGroup = topHud.gameObject.AddComponent<CanvasGroup>();
            topHudGroup.interactable = false;
            topHudGroup.blocksRaycasts = false;
            CreatePanelBackground(topHud.transform, UiGlassSubtle);

            TMP_Text titleText = CreateTmpText(topHud.transform, "SongTitleText", "FADE  |  NORMAL", new Vector2(-385f, 0f), new Vector2(360f, 46f), 22, UiTextSecondary, bold: false);
            titleText.alignment = TextAlignmentOptions.Left;

            GameObject progBgObj = new GameObject("ProgressBarBG");
            progBgObj.transform.SetParent(topHud.transform, false);
            Image progBgImg = progBgObj.AddComponent<Image>();
            ApplySoftSprite(progBgImg, new Color(1f, 1f, 1f, 0.14f));
            RectTransform progBgRt = progBgObj.GetComponent<RectTransform>();
            progBgRt.anchoredPosition = new Vector2(-18f, 10f);
            progBgRt.sizeDelta = new Vector2(330f, 9f);

            GameObject progFillObj = new GameObject("ProgressBarFill");
            progFillObj.transform.SetParent(progBgObj.transform, false);
            Image progFillImg = progFillObj.AddComponent<Image>();
            ApplySoftSprite(progFillImg, UiAccentSky);
            progFillImg.type = Image.Type.Filled;
            progFillImg.fillMethod = Image.FillMethod.Horizontal;
            progFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            progFillImg.fillAmount = 0f;
            RectTransform progFillRt = progFillObj.GetComponent<RectTransform>();
            progFillRt.anchorMin = Vector2.zero;
            progFillRt.anchorMax = Vector2.one;
            progFillRt.offsetMin = Vector2.zero;
            progFillRt.offsetMax = Vector2.zero;

            TMP_Text timeText = CreateTmpText(topHud.transform, "TimeProgressText", "0:00  /  4:24", new Vector2(-18f, -18f), new Vector2(220f, 28f), 17, UiTextMuted, bold: false);

            TMP_Text scoreText = CreateTmpText(topHud.transform, "ScoreText", "0", new Vector2(315f, 0f), new Vector2(280f, 54f), 34, UiTextPrimary, bold: true);
            scoreText.alignment = TextAlignmentOptions.Right;

            Button hudPauseBtn = CreateVRButton(topHud.transform, "HudPauseButton", "||", new Vector2(525f, 0f), new Vector2(72f, 62f), new Color(1f, 1f, 1f, 0.15f), 28, bold: true);

            RhythmHudUI hud = centerHud.gameObject.AddComponent<RhythmHudUI>();
            hud.Configure(judgmentManager, conductor, titleText, scoreText, comboText, judgeText, null, null, null, progFillImg, timeText, comboLabelText);

            // 스틱 그랩 대기 -> 암전 해제 시야 확장 -> 곡 시작 컨트롤러 연결
            GameObject introCtrlObj = new GameObject("StageIntroRevealController");
            introCtrlObj.transform.SetParent(managersRoot.transform, false);
            StageIntroRevealController introCtrl = introCtrlObj.AddComponent<StageIntroRevealController>();
            introCtrl.Configure(
                conductor,
                leftStick,
                rightStick,
                dockStand != null ? dockStand.transform : null,
                dockMarkers,
                focusVeilRenderer,
                stageVisualsRoot,
                null,
                grabPromptCanvas.gameObject,
                grabStatusText,
                centerHudGroup,
                topHudGroup);

            // VR 일시정지(Pause) 팝업 메뉴 (상단 HUD || 버튼, 왼손 Menu/Y 또는 키보드 P — 열릴 때 HUD 자동 숨김)
            BuildVRPauseMenuCanvas(null, conductor, heightCalibrator, hudPauseBtn, topHudGroup, centerHudGroup);

            EditorSceneManager.SaveScene(scene, GameStageScenePath);
        }

        private static GameObject BuildGrabStickDock(
            StickController stickPrefab,
            Material glowMat,
            out StickController leftStick,
            out StickController rightStick,
            out GameObject[] dockMarkers)
        {
            leftStick = null;
            rightStick = null;
            dockMarkers = new GameObject[2];
            if (stickPrefab == null) return null;

            GameObject dockRoot = new GameObject("StickDockStand");
            dockRoot.transform.position = new Vector3(0f, 1.22f, 0f);

            // 눈높이 바로 앞 좌·우에 0.80m 스틱 2개를 비스듬히 세워 전체 실루엣이 또렷이 보이도록 배치
            leftStick = CreateSingleDockedStick(
                dockRoot.transform,
                "LeftStickDock",
                "LeftVRStick",
                new Vector3(-0.26f, 0f, 0.46f),
                Quaternion.Euler(-52f, -14f, 0f),
                stickPrefab,
                StickController.HandSide.Left,
                new Color(0.30f, 0.84f, 1.00f),
                glowMat,
                out dockMarkers[0]);

            rightStick = CreateSingleDockedStick(
                dockRoot.transform,
                "RightStickDock",
                "RightVRStick",
                new Vector3(0.26f, 0f, 0.46f),
                Quaternion.Euler(-52f, 14f, 0f),
                stickPrefab,
                StickController.HandSide.Right,
                new Color(0.56f, 0.68f, 1.00f),
                glowMat,
                out dockMarkers[1]);

            return dockRoot;
        }

        private static StickController CreateSingleDockedStick(
            Transform parent,
            string dockName,
            string stickName,
            Vector3 dockPos,
            Quaternion dockRot,
            StickController stickPrefab,
            StickController.HandSide side,
            Color glowColor,
            Material glowMat,
            out GameObject markerObj)
        {
            GameObject anchor = new GameObject(dockName);
            anchor.transform.SetParent(parent, false);
            anchor.transform.localPosition = dockPos;
            anchor.transform.localRotation = dockRot;

            // 슬림 홀로그램 도크 링(스틱 손잡이 둘레를 수직으로 깔끔하게 감싸는 마그네틱 칼라 링)
            Mesh dockRingMesh = BuildAndSaveFlatRingMesh($"{MeshesDir}/StickDockHoloRing.asset", 0.030f, 0.036f, 40);
            GameObject ringMarker = new GameObject("DockMarker");
            ringMarker.transform.SetParent(anchor.transform, false);
            ringMarker.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            ringMarker.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ringMarker.AddComponent<MeshFilter>().sharedMesh = dockRingMesh;
            MeshRenderer mr = ringMarker.AddComponent<MeshRenderer>();
            mr.sharedMaterial = glowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // 암전 속에서 스틱을 집고 싶게 만드는 은은한 상승 별빛 오라 (ParticlePack DustMote)
            GameObject auraObj = new GameObject("StickDockAura");
            auraObj.transform.SetParent(ringMarker.transform, false);
            auraObj.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            ParticleSystem auraPs = auraObj.AddComponent<ParticleSystem>();
            var am = auraPs.main;
            am.loop = true;
            am.playOnAwake = true;
            am.prewarm = true;
            am.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.4f);
            am.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            am.startSize = new ParticleSystem.MinMaxCurve(0.028f, 0.058f);
            am.startColor = new Color(glowColor.r, glowColor.g, glowColor.b, 0.65f);
            am.maxParticles = 18;
            var aEmit = auraPs.emission;
            aEmit.rateOverTime = 7.5f;
            var aShape = auraPs.shape;
            aShape.shapeType = ParticleSystemShapeType.Circle;
            aShape.radius = 0.09f;
            aShape.rotation = new Vector3(-90f, 0f, 0f);
            var aCol = auraPs.colorOverLifetime;
            aCol.enabled = true;
            Gradient ag = new Gradient();
            ag.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(glowColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.72f, 0.3f), new GradientAlphaKey(0f, 1f) });
            aCol.color = ag;
            ParticleSystemRenderer aPsr = auraObj.GetComponent<ParticleSystemRenderer>();
            if (aPsr != null)
            {
                Material auraMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_AmbientDust.mat");
                if (auraMat != null) aPsr.sharedMaterial = auraMat;
                aPsr.shadowCastingMode = ShadowCastingMode.Off;
                aPsr.receiveShadows = false;
            }

            markerObj = ringMarker;

            GameObject stickObj = Object.Instantiate(stickPrefab.gameObject, parent);
            stickObj.name = stickName;
            stickObj.transform.position = anchor.transform.position;
            stickObj.transform.rotation = anchor.transform.rotation;

            Transform attachPt = stickObj.transform.Find("GripAttachPoint");
            StickController sc = stickObj.GetComponent<StickController>();
            sc.ConfigureGrabStick(side, attachPt, anchor.transform, glowColor);
            EditorUtility.SetDirty(sc);
            return sc;
        }

        private static Renderer BuildStageFocusVeil()
        {
            // 길어진 0.80m 스틱 전체와 프롬프트가 여유 있게 안쪽에 들어오도록 반지름 1.55m로 설정
            Mesh veilMesh = BuildAndSaveInwardSphereMesh($"{MeshesDir}/StageFocusVeilSphere.asset", 1.55f, 24, 16);
            Material veilMat = CreateOrUpdateFocusVeilMaterial($"{MaterialsDir}/Mat_StageFocusVeil.mat");

            GameObject veilObj = new GameObject("StageFocusVeil");
            veilObj.transform.position = new Vector3(0f, 1.56f, 0f);
            veilObj.AddComponent<MeshFilter>().sharedMesh = veilMesh;
            MeshRenderer mr = veilObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = veilMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        private static CanvasGroup EnsureCanvasGroup(GameObject go, bool visible)
        {
            CanvasGroup cg = go.GetComponent<CanvasGroup>();
            if (cg == null) cg = go.AddComponent<CanvasGroup>();
            cg.alpha = visible ? 1f : 0f;
            cg.interactable = visible;
            cg.blocksRaycasts = visible;
            go.SetActive(visible);
            return cg;
        }

        // =========================================================================
        // Shared Scene & Asset Builders
        // =========================================================================
        private static GameObject SetupCommonArenaEnvironment(Material floorMat, bool includeDecorativeArch)
        {
            // 1. 우주 은하수(Cosmic Galaxy Highway) 고대비 시네마틱 2점 스타라이트 조명
            GameObject keyLightObj = new GameObject("Key Directional Light");
            Light keyLight = keyLightObj.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.intensity = 0.85f;
            keyLight.color = new Color(0.84f, 0.90f, 1.00f);
            keyLight.shadows = LightShadows.None;
            keyLightObj.transform.rotation = Quaternion.Euler(32f, -22f, 0f);

            GameObject rimLightObj = new GameObject("Rim Directional Light");
            Light rimLight = rimLightObj.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.intensity = 0.55f;
            rimLight.color = new Color(0.58f, 0.44f, 0.96f);
            rimLight.shadows = LightShadows.None;
            rimLightObj.transform.rotation = Quaternion.Euler(24f, 152f, 0f);

            // 2. 4K 우주 은하수·성운 스카이박스(Space Skybox/Skybox7.mat) 적용
            Material skyMat = AssetDatabase.LoadAssetAtPath<Material>(SpaceSkyboxMatPath);
            if (skyMat != null)
            {
                if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 0.90f);
                if (skyMat.HasProperty("_Tint")) skyMat.SetColor("_Tint", new Color(0.78f, 0.80f, 0.98f, 1f));
                EditorUtility.SetDirty(skyMat);
                RenderSettings.skybox = skyMat;
            }

            // 딥 스페이스 고대비 앰비언트 (어두운 우주 공간 위 네온 글래스 하이웨이·노트만 영화처럼 선명하게 부각)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.055f, 0.075f, 0.16f);
            RenderSettings.ambientEquatorColor = new Color(0.065f, 0.070f, 0.14f);
            RenderSettings.ambientGroundColor = new Color(0.020f, 0.028f, 0.065f);
            RenderSettings.fog = false;

            // 3. 눈이 편안한 URP Global Volume (Low-Glare Soft Bloom + Subtle Vignette)
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile != null)
            {
                GameObject volObj = new GameObject("Global Volume");
                Volume vol = volObj.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 1f;
                vol.sharedProfile = profile;
            }

            // 미니멀 딥 스페이스 옵시디언 & 아이스 시안 통일 머티리얼
            Material deckOuterMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_PavilionPillar.mat", new Color(0.026f, 0.038f, 0.076f), Color.black, 0.30f, 0.38f);
            Material deckInnerMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_PlayerDeck.mat", new Color(0.036f, 0.054f, 0.108f), new Color(0.03f, 0.06f, 0.12f) * 0.18f, 0.28f, 0.28f);
            Material cosmicCyanGlowMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_CosmicCyanGlow.mat", new Color(0.56f, 0.88f, 1.00f), new Color(0.32f, 0.78f, 1.00f) * 0.90f, 0.28f, 0.10f);
            Material spectrumGoldMat = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_NCSSpectrumGold.mat", new Color(0.74f, 0.90f, 1.00f), new Color(0.48f, 0.80f, 1.00f) * 0.65f, 0.28f, 0.06f);

            GameObject arenaRoot = new GameObject("ArenaEnvironment");

            // 4. 오픈 360° 우주 허공 (발밑 안전 트래킹용 투명 콜라이더만 유지)
            GameObject safetyFloor = new GameObject("CosmicFloorCollider");
            safetyFloor.transform.SetParent(arenaRoot.transform, false);
            safetyFloor.transform.position = new Vector3(0f, -0.05f, 0f);
            BoxCollider safetyCol = safetyFloor.AddComponent<BoxCollider>();
            safetyCol.size = new Vector3(12f, 0.1f, 12f);

            // 5. 미니멀 옵시디언 부유 플랫폼 (단일 초슬림 아이스 시안 링 — 잡다한 랜턴/노란 링 제거)
            GameObject platformRoot = new GameObject("PlayerPlatform");
            platformRoot.transform.SetParent(arenaRoot.transform, false);

            CreateCylinderDisc(platformRoot.transform, "OuterBaseDeck", new Vector3(0f, -0.026f, 0f), 3.46f, 0.038f, deckOuterMat);
            CreateCylinderDisc(platformRoot.transform, "InnerStandingDeck", new Vector3(0f, -0.008f, 0f), 3.22f, 0.022f, deckInnerMat);

            Mesh pedestalRingMesh = BuildAndSaveFlatRingMesh($"{MeshesDir}/PlayerPedestalRing.asset", 1.605f, 1.622f, 72);
            GameObject pedRing = new GameObject("PlatformPerimeterGlow");
            pedRing.transform.SetParent(platformRoot.transform, false);
            pedRing.transform.position = new Vector3(0f, 0.005f, 0f);
            pedRing.AddComponent<MeshFilter>().sharedMesh = pedestalRingMesh;
            MeshRenderer pedMr = pedRing.AddComponent<MeshRenderer>();
            pedMr.sharedMaterial = cosmicCyanGlowMat;
            pedMr.shadowCastingMode = ShadowCastingMode.Off;
            pedMr.receiveShadows = false;

            // 정면 방향 미니멀 아이스 시안 셰브론 가이드
            CreateDecoBar(platformRoot.transform, "ForwardGuideL", new Vector3(-0.065f, 0.006f, 1.24f), new Vector3(0.010f, 0.003f, 0.16f), new Vector3(0f, 38f, 0f), cosmicCyanGlowMat);
            CreateDecoBar(platformRoot.transform, "ForwardGuideR", new Vector3( 0.065f, 0.006f, 1.24f), new Vector3(0.010f, 0.003f, 0.16f), new Vector3(0f, -38f, 0f), cosmicCyanGlowMat);

            // 6. 4K 우주 성운 스카이박스 실시간 회전 애니메이터 (조잡한 로우폴리 보석/구체 행성 제거!)
            GameObject landmarksRoot = new GameObject("CosmicGalaxyLandmarks");
            landmarksRoot.transform.SetParent(arenaRoot.transform, false);
            CosmicEnvironmentAnimator envAnim = landmarksRoot.AddComponent<CosmicEnvironmentAnimator>();
            envAnim.Configure(null, null);

            // 7. 원경 오디오 반응형 스타라이트 원형 스펙트럼 (UI/HUD와 겹치지 않는 깔끔한 상단 우주 배치)
            BuildNCSCircleSpectrumBackdrop(arenaRoot.transform, spectrumGoldMat);

            // 8. 메뉴용 겹치는 와이어프레임 아치 제거 (깔끔한 우주 배경 + 유리 UI만 부각)
            GameObject haloObj = null;

            // 9. 깊은 우주 별빛 보케 & 워프 스타스트림 파티클
            BuildAmbientDustParticles(arenaRoot.transform);
            BuildCosmicWarpParticles(arenaRoot.transform);
            return haloObj;
        }

        /// <summary>
        /// 우주 은하수 하이웨이 3D 랜드마크 생성:
        /// - 우상단 원경 거대 토성 고리 행성 (CosmicRingedPlanet)
        /// - 레일 양옆 우주 허공에 부유·자전하는 Aztech Games 발광 크리스탈 18개 (URP Lit 발광 머티리얼)
        /// - CosmicEnvironmentAnimator로 스카이박스 공전 + 크리스탈 유영 애니메이션 자동 연결
        /// </summary>
        private static void BuildCosmicGalaxyLandmarks(Transform parent, Material cyanGlowMat, Material goldGlowMat)
        {
            GameObject landmarksRoot = new GameObject("CosmicGalaxyLandmarks");
            landmarksRoot.transform.SetParent(parent, false);

            // 1) 거대 토성 고리 행성 (CosmicRingedPlanet) - 우상단 원경에 시네마틱하게 배치
            Material planetMat = CreateOrUpdateCosmicPlanetMaterial($"{MaterialsDir}/Mat_CosmicPlanet.mat");
            GameObject planetRoot = new GameObject("CosmicRingedPlanet");
            planetRoot.transform.SetParent(landmarksRoot.transform, false);
            planetRoot.transform.position = new Vector3(23.5f, 14.2f, 48f);
            planetRoot.transform.rotation = Quaternion.Euler(16f, -20f, -22f);

            GameObject planetSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            planetSphere.name = "PlanetBody";
            planetSphere.transform.SetParent(planetRoot.transform, false);
            planetSphere.transform.localScale = Vector3.one * 10.6f;
            Object.DestroyImmediate(planetSphere.GetComponent<Collider>());
            Renderer pr = planetSphere.GetComponent<Renderer>();
            pr.sharedMaterial = planetMat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;

            // 카시니 간극과 다중 얼음 먼지 띠가 살아있는 반투명 시네마틱 토성 고리
            Mesh saturnRing = BuildAndSaveFlatRingMesh($"{MeshesDir}/PlanetRingOuter.asset", 6.5f, 11.4f, 72);
            GameObject ringOutObj = new GameObject("PlanetRing_Gold");
            ringOutObj.transform.SetParent(planetRoot.transform, false);
            ringOutObj.AddComponent<MeshFilter>().sharedMesh = saturnRing;
            MeshRenderer roMr = ringOutObj.AddComponent<MeshRenderer>();
            roMr.sharedMaterial = CreateOrUpdateSaturnBandRingMaterial($"{MaterialsDir}/Mat_PlanetRingGold.mat");
            roMr.shadowCastingMode = ShadowCastingMode.Off;
            roMr.receiveShadows = false;

            // 2) Aztech Games 뾰족한 성간 크리스탈 첨탑 14개 (실제 3D 각면 입체 음영 + 절제된 딥 쥬얼 발광)
            Material crystalCyan = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_CosmicCrystalCyan.mat", new Color(0.10f, 0.34f, 0.62f), new Color(0.14f, 0.56f, 0.86f) * 0.26f, 0.86f, 0.35f);
            Material crystalViolet = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_CosmicCrystalViolet.mat", new Color(0.24f, 0.12f, 0.48f), new Color(0.46f, 0.24f, 0.88f) * 0.24f, 0.86f, 0.35f);
            Material crystalGold = CreateOrUpdateLitMaterial($"{MaterialsDir}/Mat_CosmicCrystalGold.mat", new Color(0.48f, 0.36f, 0.14f), new Color(0.86f, 0.66f, 0.26f) * 0.22f, 0.84f, 0.38f);
            Material[] crystalMats = { crystalCyan, crystalViolet, crystalGold };

            // 둥근 보석/별(Gem)을 제외하고 길고 날렵한 3D 수정 첨탑(Crystal) 메시만 엄선
            string[] meshNames = { "Crystal.fbx", "Crystal_2.fbx", "Crystal_3.fbx", "Crystal_5.fbx" };
            var loadedMeshes = new System.Collections.Generic.List<Mesh>();
            foreach (string mn in meshNames)
            {
                Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshesDir}/{mn}");
                if (m != null) loadedMeshes.Add(m);
            }

            // 좌·우 하이웨이 외곽 허공에 시야와 행성을 가리지 않고 세련되게 프레이밍하는 14개 크리스탈 첨탑 좌표
            Vector3[] crystalPositions =
            {
                new Vector3(-7.4f,  0.8f,  8.5f), new Vector3( 7.6f,  0.9f,  8.8f),
                new Vector3(-9.6f,  3.8f, 13.5f), new Vector3( 9.8f,  2.4f, 14.2f),
                new Vector3(-8.2f, -2.2f, 12.2f), new Vector3( 8.4f, -2.0f, 12.8f),
                new Vector3(-12.2f, 2.2f, 19.5f), new Vector3(12.4f,  1.6f, 20.0f),
                new Vector3(-14.0f, 6.4f, 24.0f), new Vector3(13.8f, -1.2f, 24.5f),
                new Vector3(-10.8f,-2.8f, 21.8f), new Vector3(11.2f, -3.0f, 22.5f),
                new Vector3(-16.5f, 3.8f, 29.5f), new Vector3(16.8f,  2.2f, 30.0f)
            };

            GameObject crystalsRoot = new GameObject("CosmicCrystalCluster");
            crystalsRoot.transform.SetParent(landmarksRoot.transform, false);
            Transform[] crystalTransforms = new Transform[crystalPositions.Length];
            System.Random rng = new System.Random(20261208);

            for (int i = 0; i < crystalPositions.Length; i++)
            {
                GameObject cObj = new GameObject($"CosmicCrystal_{i:00}");
                cObj.transform.SetParent(crystalsRoot.transform, false);
                cObj.transform.localPosition = crystalPositions[i];
                cObj.transform.localRotation = Quaternion.Euler(
                    (float)(rng.NextDouble() * 30.0 - 15.0),
                    (float)(rng.NextDouble() * 360.0),
                    (float)(rng.NextDouble() * 30.0 - 15.0));

                float baseScale = 0.62f + (float)rng.NextDouble() * 0.56f;
                if (loadedMeshes.Count > 0)
                {
                    Mesh cm = loadedMeshes[i % loadedMeshes.Count];
                    float maxExt = Mathf.Max(0.01f, Mathf.Max(cm.bounds.size.x, Mathf.Max(cm.bounds.size.y, cm.bounds.size.z)));
                    float normScale = (1.10f * baseScale) / maxExt;
                    cObj.transform.localScale = Vector3.one * normScale;
                    cObj.AddComponent<MeshFilter>().sharedMesh = cm;
                }
                else
                {
                    cObj.transform.localScale = new Vector3(0.45f, 1.35f, 0.45f) * baseScale;
                    GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    cObj.AddComponent<MeshFilter>().sharedMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                    Object.DestroyImmediate(tmp);
                }

                MeshRenderer cmr = cObj.AddComponent<MeshRenderer>();
                cmr.sharedMaterial = crystalMats[i % crystalMats.Length];
                cmr.shadowCastingMode = ShadowCastingMode.Off;
                cmr.receiveShadows = false;
                crystalTransforms[i] = cObj.transform;
            }

            CosmicEnvironmentAnimator anim = landmarksRoot.AddComponent<CosmicEnvironmentAnimator>();
            anim.Configure(crystalTransforms, planetSphere.transform);
        }

        private static void BuildCosmicWarpParticles(Transform parent)
        {
            Texture2D softOrbTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackSoftOrbTexPath);
            Material warpMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_CosmicWarpStreak.mat", new Color(0.68f, 0.90f, 1.00f, 0.78f), softOrbTex);

            GameObject warpObj = new GameObject("CosmicWarpStarstream");
            warpObj.transform.SetParent(parent, false);
            warpObj.transform.position = new Vector3(0f, 2.2f, 24f);

            ParticleSystem ps = warpObj.AddComponent<ParticleSystem>();
            var m = ps.main;
            m.loop = true;
            m.playOnAwake = true;
            m.prewarm = true;
            m.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.5f);
            m.startSpeed = 0f;
            m.startSize = new ParticleSystem.MinMaxCurve(0.032f, 0.062f);
            m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.84f, 1.00f, 0.52f), new Color(0.76f, 0.86f, 1.00f, 0.45f));
            m.maxParticles = 36;

            var em = ps.emission;
            em.rateOverTime = 7.5f;

            // XY 수직 링(rotation=0)으로 외곽 반경 10.5m 우주 터널만 유영 -> 플레이어 VR 카메라 관통 0%!
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Donut;
            sh.radius = 10.5f;
            sh.donutRadius = 1.2f;
            sh.rotation = Vector3.zero;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.z = new ParticleSystem.MinMaxCurve(-6.5f, -4.2f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.56f, 0.88f, 1.00f), 0f), new GradientColorKey(new Color(0.84f, 0.92f, 1.00f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.56f, 0.25f), new GradientAlphaKey(0.42f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer psr = warpObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.velocityScale = 0.06f;
                psr.lengthScale = 1.8f;
                psr.sharedMaterial = warpMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private static Material CreateOrUpdateCosmicPlanetMaterial(string assetPath)
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);

            const int w = 256;
            const int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] px = new Color[w * h];

            Color bandDark = new Color(0.08f, 0.12f, 0.28f);
            Color bandMid = new Color(0.18f, 0.30f, 0.62f);
            Color bandGlow = new Color(0.42f, 0.72f, 0.96f);
            Color bandViolet = new Color(0.32f, 0.20f, 0.56f);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float swirl = Mathf.Sin(v * 22f + Mathf.Sin(u * Mathf.PI * 4f) * 1.4f) * 0.5f + 0.5f;
                    float band2 = Mathf.Sin(v * 11f - u * Mathf.PI * 2f) * 0.5f + 0.5f;
                    Color c = Color.Lerp(bandDark, bandMid, swirl);
                    c = Color.Lerp(c, bandViolet, band2 * 0.45f);
                    c = Color.Lerp(c, bandGlow, Mathf.Pow(swirl * band2, 2.2f) * 0.65f);
                    px[y * w + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(CosmicPlanetTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(CosmicPlanetTexPath, ImportAssetOptions.ForceSynchronousImport);
            Texture2D planetTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CosmicPlanetTexPath);
            Material mat = CreateOrUpdateLitMaterial(assetPath, Color.white, new Color(0.24f, 0.44f, 0.78f) * 0.20f, 0.22f, 0.04f);
            if (planetTex != null)
            {
                mat.SetTexture("_BaseMap", planetTex);
                mat.SetTexture("_EmissionMap", planetTex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSaturnBandRingMaterial(string assetPath)
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);
            string ringTexPath = UiAssetsDir + "/CosmicSaturnRingTex.png";

            const int w = 256;
            const int h = 8;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] px = new Color[w * h];

            for (int x = 0; x < w; x++)
            {
                float u = x / (float)(w - 1); // 0=안쪽, 1=바깥쪽
                float edgeFade = Mathf.SmoothStep(0f, 0.12f, u) * (1f - Mathf.SmoothStep(0.86f, 1.0f, u));
                // 카시니 간극(u ~ 0.56..0.64) + 미세 궤도 얼음 띠
                float cassini = 1f - 0.88f * Mathf.Exp(-Mathf.Pow((u - 0.58f) / 0.042f, 2f));
                float fineBands = 0.72f + 0.18f * Mathf.Sin(u * 40f) + 0.10f * Mathf.Cos(u * 88f);
                float alpha = Mathf.Clamp01(edgeFade * cassini * fineBands * 0.84f);

                Color c = Color.Lerp(
                    new Color(0.46f, 0.82f, 1.00f),
                    new Color(1.00f, 0.84f, 0.50f),
                    Mathf.SmoothStep(0.18f, 0.68f, u));

                for (int y = 0; y < h; y++)
                {
                    px[y * w + x] = new Color(c.r, c.g, c.b, alpha);
                }
            }

            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(ringTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(ringTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter ti = AssetImporter.GetAtPath(ringTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.alphaIsTransparency = true;
                ti.wrapModeU = TextureWrapMode.Clamp;
                ti.wrapModeV = TextureWrapMode.Repeat;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }

            Texture2D ringTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ringTexPath);
            Material mat = CreateOrUpdateTransparentRingMaterial(assetPath, new Color(1f, 0.96f, 0.88f, 0.92f));
            if (ringTex != null)
            {
                mat.SetTexture("_BaseMap", ringTex);
                mat.SetTexture("_MainTex", ringTex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateTransparentRingMaterial(string assetPath, Color color)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3050;
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BuildLowObservatoryBollard(Transform parent, string name, Vector3 pos, Material bodyMat, Material glowMat)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;

            CreateCylinderDisc(root.transform, "Post", new Vector3(0f, 0.16f, 0f), 0.10f, 0.32f, bodyMat);
            GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "WarmLanternCap";
            bulb.transform.SetParent(root.transform, false);
            bulb.transform.localPosition = new Vector3(0f, 0.33f, 0f);
            bulb.transform.localScale = new Vector3(0.088f, 0.068f, 0.088f);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            Renderer r = bulb.GetComponent<Renderer>();
            r.sharedMaterial = glowMat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void BuildCoastalTwilightLandscape(Transform parent, Material farMat, Material nearMat, Material cityLightMat)
        {
            GameObject coastRoot = new GameObject("CoastalTwilightLandscape");
            coastRoot.transform.SetParent(parent, false);

            // 원경 해안 산맥 실루엣 (정면 만(Bay)은 낮게 열려 노을과 원형 스펙트럼이 시원하게 보임)
            Mesh farHills = BuildAndSaveCoastalHillsMesh($"{MeshesDir}/CoastalHillsFar.asset", 48f, 5.8f, 1.4f, 72, 1.3f);
            GameObject farObj = new GameObject("CoastalHillsFar");
            farObj.transform.SetParent(coastRoot.transform, false);
            farObj.AddComponent<MeshFilter>().sharedMesh = farHills;
            MeshRenderer farMr = farObj.AddComponent<MeshRenderer>();
            farMr.sharedMaterial = farMat;
            farMr.shadowCastingMode = ShadowCastingMode.Off;
            farMr.receiveShadows = false;

            // 근경 해안 곶(Headland) 실루엣
            Mesh nearHills = BuildAndSaveCoastalHillsMesh($"{MeshesDir}/CoastalHillsNear.asset", 34f, 2.7f, 0.35f, 64, 3.1f);
            GameObject nearObj = new GameObject("CoastalHillsNear");
            nearObj.transform.SetParent(coastRoot.transform, false);
            nearObj.AddComponent<MeshFilter>().sharedMesh = nearHills;
            MeshRenderer nearMr = nearObj.AddComponent<MeshRenderer>();
            nearMr.sharedMaterial = nearMat;
            nearMr.shadowCastingMode = ShadowCastingMode.Off;
            nearMr.receiveShadows = false;

            // 해안선 자락을 따라 반짝이는 은은한 따뜻한 도시 불빛 클러스터 (눈부심 없는 점광원 느낌)
            GameObject lightsRoot = new GameObject("ShorelineCityLights");
            lightsRoot.transform.SetParent(coastRoot.transform, false);

            System.Random rng = new System.Random(20141119); // NCS Fade 릴리즈 감성 고정 시드
            float[] clusterCenterDegs = { -68f, -44f, -26f, 28f, 48f, 74f, 132f, -135f };
            int idx = 0;
            foreach (float centerDeg in clusterCenterDegs)
            {
                int count = 5;
                for (int k = 0; k < count; k++)
                {
                    float deg = centerDeg + (float)(rng.NextDouble() * 14.0 - 7.0);
                    float rad = deg * Mathf.Deg2Rad;
                    float dist = 31.8f + (float)(rng.NextDouble() * 2.2);
                    float y = 0.14f + (float)(rng.NextDouble() * 0.58);
                    float size = 0.11f + (float)(rng.NextDouble() * 0.14);

                    GameObject dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    dot.name = $"CityLight_{idx++}";
                    dot.transform.SetParent(lightsRoot.transform, false);
                    dot.transform.localPosition = new Vector3(Mathf.Sin(rad) * dist, y, Mathf.Cos(rad) * dist);
                    dot.transform.localScale = Vector3.one * size;
                    Object.DestroyImmediate(dot.GetComponent<Collider>());
                    Renderer r = dot.GetComponent<Renderer>();
                    r.sharedMaterial = cityLightMat;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
        }

        private static void BuildNCSCircleSpectrumBackdrop(Transform parent, Material goldMat)
        {
            GameObject specRoot = new GameObject("NCSCircleSpectrum");
            specRoot.transform.SetParent(parent, false);
            specRoot.transform.position = new Vector3(0f, 9.9f, 32.0f);

            const float ringRadius = 2.25f;
            const int barCount = 48;

            // 매끈한 초슬림 아이스 시안 원형 코어 링 (로비·곡선택·결과·인게임 상단바와 모두 여유 간격 확보!)
            Mesh coreRingMesh = BuildAndSaveCircleTubeMesh($"{MeshesDir}/NCSCircleCoreRing.asset", ringRadius, 0.040f, 64, 8);
            GameObject ringObj = new GameObject("SpectrumCoreRing");
            ringObj.transform.SetParent(specRoot.transform, false);
            ringObj.AddComponent<MeshFilter>().sharedMesh = coreRingMesh;
            MeshRenderer ringMr = ringObj.AddComponent<MeshRenderer>();
            ringMr.sharedMaterial = goldMat;
            ringMr.shadowCastingMode = ShadowCastingMode.Off;
            ringMr.receiveShadows = false;

            // 48개 둥근 캡슐형 오디오 반응형 스펙트럼 바 (원형 방사 배열)
            Transform[] bars = new Transform[barCount];
            for (int i = 0; i < barCount; i++)
            {
                float angle = (i / (float)barCount) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);

                GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                bar.name = $"SpectrumBar_{i:00}";
                bar.transform.SetParent(specRoot.transform, false);
                bar.transform.localPosition = dir * (ringRadius + 0.18f);
                bar.transform.localRotation = Quaternion.Euler(0f, 0f, -angle * Mathf.Rad2Deg);
                bar.transform.localScale = new Vector3(0.11f, 0.16f, 0.08f);
                Object.DestroyImmediate(bar.GetComponent<Collider>());
                Renderer r = bar.GetComponent<Renderer>();
                r.sharedMaterial = goldMat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;

                bars[i] = bar.transform;
            }

            NCSCircleSpectrumVisualizer visualizer = specRoot.AddComponent<NCSCircleSpectrumVisualizer>();
            visualizer.Configure(bars, ringObj.transform, ringRadius + 0.08f, 0.14f, 1.35f, 0.11f);

            // 원형 스펙트럼 안쪽에서 은은하게 퍼져나오는 부드러운 보케 빛 입자 (ParticlePack DustMote)
            Texture2D dustMoteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackDustMoteTexPath);
            Texture2D twinkleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackTwinkleTexPath);

            GameObject innerDust = new GameObject("SpectrumInnerDust");
            innerDust.transform.SetParent(specRoot.transform, false);
            ParticleSystem ps = innerDust.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.2f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.65f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.44f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.00f, 0.88f, 0.54f, 0.62f), new Color(0.72f, 0.90f, 1.00f, 0.54f));
            main.maxParticles = 64;

            var emission = ps.emission;
            emission.rateOverTime = 11.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 3.1f;
            shape.radiusThickness = 0.45f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.2f),
                new Keyframe(0.28f, 1.0f),
                new Keyframe(0.75f, 0.88f),
                new Keyframe(1f, 0f)));

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.22f;
            noise.frequency = 0.32f;
            noise.scrollSpeed = 0.22f;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1.00f, 0.90f, 0.58f), 0f), new GradientColorKey(new Color(0.72f, 0.90f, 1.00f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.68f, 0.28f), new GradientAlphaKey(0.52f, 0.72f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = g;

            ParticleSystemRenderer psr = innerDust.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Material innerDustMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_SpectrumDust.mat", new Color(1.00f, 0.92f, 0.68f, 0.78f), dustMoteTex);
                psr.sharedMaterial = innerDustMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }

            // 원형 스펙트럼 내부 은은한 4각 별빛 반짝임 (ParticlePack Twinkle)
            GameObject specStars = new GameObject("SpectrumStarTwinkles");
            specStars.transform.SetParent(specRoot.transform, false);
            ParticleSystem starPs = specStars.AddComponent<ParticleSystem>();
            var sMain = starPs.main;
            sMain.loop = true;
            sMain.playOnAwake = true;
            sMain.prewarm = true;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(2.4f, 4.4f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.30f, 0.58f);
            sMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 0.5f);
            sMain.startColor = new Color(1.00f, 0.95f, 0.80f, 0.62f);
            sMain.maxParticles = 24;

            var sEmit = starPs.emission;
            sEmit.rateOverTime = 5.5f;

            var sShape = starPs.shape;
            sShape.shapeType = ParticleSystemShapeType.Circle;
            sShape.radius = 2.8f;

            var sSize = starPs.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.45f, 1f),
                new Keyframe(1f, 0f)));

            var sCol = starPs.colorOverLifetime;
            sCol.enabled = true;
            Gradient sg = new Gradient();
            sg.SetKeys(
                new[] { new GradientColorKey(new Color(1.00f, 0.94f, 0.74f), 0f), new GradientColorKey(new Color(0.84f, 0.95f, 1.00f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.68f, 0.5f), new GradientAlphaKey(0f, 1f) });
            sCol.color = sg;

            ParticleSystemRenderer sPsr = specStars.GetComponent<ParticleSystemRenderer>();
            if (sPsr != null)
            {
                Material twinkleMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_TwilightTwinkle.mat", new Color(1.00f, 0.96f, 0.84f, 0.78f), twinkleTex);
                sPsr.sharedMaterial = twinkleMat;
                sPsr.shadowCastingMode = ShadowCastingMode.Off;
                sPsr.receiveShadows = false;
            }
        }

        private static void CreateCylinderDisc(Transform parent, string name, Vector3 pos, float diameter, float height, Material mat)
        {
            GameObject cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = name;
            cyl.transform.SetParent(parent, false);
            cyl.transform.localPosition = pos;
            cyl.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            Object.DestroyImmediate(cyl.GetComponent<Collider>());
            Renderer r = cyl.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void BuildAmbientDustParticles(Transform parent)
        {
            Texture2D dustMoteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackDustMoteTexPath);
            Texture2D twinkleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackTwinkleTexPath);

            // 1) 황혼 해안가 밤공기에 부드럽게 떠다니는 보케 반딧불 입자 (ParticlePack DustMote)
            GameObject dustObj = new GameObject("ArenaAmbientDust");
            dustObj.transform.SetParent(parent, false);
            dustObj.transform.position = new Vector3(0f, 2.3f, 6.5f);

            ParticleSystem ps = dustObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6.5f, 11.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.19f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.56f, 0.84f, 1.00f, 0.52f), new Color(1.00f, 0.86f, 0.56f, 0.48f));
            main.maxParticles = 56;

            var emission = ps.emission;
            emission.rateOverTime = 7.5f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(13f, 4.6f, 16f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.24f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.16f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.2f),
                new Keyframe(0.35f, 1f),
                new Keyframe(0.75f, 0.85f),
                new Keyframe(1f, 0f)));

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.76f, 0.90f, 1.00f), 0f), new GradientColorKey(new Color(1.00f, 0.88f, 0.62f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.56f, 0.35f), new GradientAlphaKey(0.46f, 0.72f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = g;

            ParticleSystemRenderer psr = dustObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                Material dustMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_AmbientDust.mat", new Color(0.86f, 0.94f, 1.00f, 0.72f), dustMoteTex);
                psr.sharedMaterial = dustMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }

            // 2) 먼 밤하늘 수평선 상단의 고요한 별빛 반짝임 (눈 피로 없는 저밀도 Starlight)
            GameObject skySparkles = new GameObject("TwilightSkySparkles");
            skySparkles.transform.SetParent(parent, false);
            skySparkles.transform.position = new Vector3(0f, 6.2f, 18.5f);

            ParticleSystem sps = skySparkles.AddComponent<ParticleSystem>();
            var sMain = sps.main;
            sMain.loop = true;
            sMain.playOnAwake = true;
            sMain.prewarm = true;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(3.5f, 6.5f);
            sMain.startSpeed = 0f;
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.34f, 0.64f);
            sMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.84f, 0.94f, 1.00f, 0.56f), new Color(1.00f, 0.92f, 0.72f, 0.52f));
            sMain.maxParticles = 32;

            var sEmit = sps.emission;
            sEmit.rateOverTime = 6.2f;

            var sShape = sps.shape;
            sShape.shapeType = ParticleSystemShapeType.Box;
            sShape.scale = new Vector3(26f, 6.5f, 6f);

            var sSize = sps.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f),
                new Keyframe(0.5f, 1f),
                new Keyframe(1f, 0f)));

            ParticleSystemRenderer sPsr = skySparkles.GetComponent<ParticleSystemRenderer>();
            if (sPsr != null)
            {
                Material twinkleMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_TwilightTwinkle.mat", new Color(1.00f, 0.96f, 0.84f, 0.78f), twinkleTex);
                sPsr.sharedMaterial = twinkleMat;
                sPsr.shadowCastingMode = ShadowCastingMode.Off;
                sPsr.receiveShadows = false;
            }

            // 3) 우주 밤하늘 상단을 가끔씩 가로지르는 실크처럼 가늘고 깔끔한 유성(TwilightShootingStars, RoundSoftParticle)
            Texture2D softOrbTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackSoftOrbTexPath);
            GameObject meteorObj = new GameObject("TwilightShootingStars");
            meteorObj.transform.SetParent(parent, false);
            meteorObj.transform.position = new Vector3(-4f, 10.5f, 34f);
            ParticleSystem meteorPs = meteorObj.AddComponent<ParticleSystem>();
            var mtm = meteorPs.main;
            mtm.loop = true;
            mtm.playOnAwake = true;
            mtm.prewarm = true;
            mtm.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 1.6f);
            mtm.startSpeed = 0f;
            mtm.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.075f);
            mtm.startColor = new Color(1.00f, 0.96f, 0.84f, 0.72f);
            mtm.maxParticles = 3;
            var mtEmit = meteorPs.emission;
            mtEmit.rateOverTime = 0.28f;
            var mtShape = meteorPs.shape;
            mtShape.shapeType = ParticleSystemShapeType.Box;
            mtShape.scale = new Vector3(22f, 3.0f, 2f);
            var mtVel = meteorPs.velocityOverLifetime;
            mtVel.enabled = true;
            mtVel.space = ParticleSystemSimulationSpace.World;
            mtVel.x = new ParticleSystem.MinMaxCurve(10.0f, 14.0f);
            mtVel.y = new ParticleSystem.MinMaxCurve(-3.8f, -2.4f);
            mtVel.z = 0f;
            var mtCol = meteorPs.colorOverLifetime;
            mtCol.enabled = true;
            Gradient mtg = new Gradient();
            mtg.SetKeys(
                new[] { new GradientColorKey(new Color(1.00f, 0.97f, 0.86f), 0f), new GradientColorKey(new Color(0.65f, 0.88f, 1.00f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.85f, 0.25f), new GradientAlphaKey(0f, 1f) });
            mtCol.color = mtg;
            ParticleSystemRenderer mtPsr = meteorObj.GetComponent<ParticleSystemRenderer>();
            if (mtPsr != null)
            {
                Material meteorMat = CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_ShootingStar.mat", new Color(1.00f, 0.97f, 0.88f, 0.88f), softOrbTex);
                mtPsr.renderMode = ParticleSystemRenderMode.Stretch;
                mtPsr.velocityScale = 0.14f;
                mtPsr.lengthScale = 5.5f;
                mtPsr.sharedMaterial = meteorMat;
                mtPsr.shadowCastingMode = ShadowCastingMode.Off;
                mtPsr.receiveShadows = false;
            }

            // 5) 전망대 데크 가장자리에서 은은하게 피어오르는 샴페인 골드 반딧불 (DeckPerimeterFireflies)
            GameObject deckFx = new GameObject("DeckPerimeterFireflies");
            deckFx.transform.SetParent(parent, false);
            deckFx.transform.position = new Vector3(0f, 0.28f, 0f);
            ParticleSystem deckPs = deckFx.AddComponent<ParticleSystem>();
            var dm = deckPs.main;
            dm.loop = true;
            dm.playOnAwake = true;
            dm.prewarm = true;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(3.6f, 6.2f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.045f, 0.095f);
            dm.startColor = new Color(1.00f, 0.86f, 0.52f, 0.52f);
            dm.maxParticles = 24;
            var dEmit = deckPs.emission;
            dEmit.rateOverTime = 4.0f;
            var dShape = deckPs.shape;
            dShape.shapeType = ParticleSystemShapeType.Circle;
            dShape.radius = 1.68f;
            dShape.radiusThickness = 0.08f;
            dShape.rotation = new Vector3(-90f, 0f, 0f);
            var dCol = deckPs.colorOverLifetime;
            dCol.enabled = true;
            Gradient dg = new Gradient();
            dg.SetKeys(
                new[] { new GradientColorKey(new Color(1.00f, 0.88f, 0.56f), 0f), new GradientColorKey(new Color(0.82f, 0.92f, 1.00f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.56f, 0.30f), new GradientAlphaKey(0f, 1f) });
            dCol.color = dg;
            ParticleSystemRenderer dPsr = deckFx.GetComponent<ParticleSystemRenderer>();
            if (dPsr != null)
            {
                Material specDustMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_SpectrumDust.mat")
                    ?? CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_SpectrumDust.mat", new Color(1.00f, 0.92f, 0.68f, 0.78f), dustMoteTex);
                dPsr.sharedMaterial = specDustMat;
                dPsr.shadowCastingMode = ShadowCastingMode.Off;
                dPsr.receiveShadows = false;
            }
        }

        private static ParticleSystem[] BuildStageFeverParticles(Transform parent)
        {
            Texture2D dustMoteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackDustMoteTexPath);
            Material feverMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_SpectrumDust.mat")
                ?? CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_SpectrumDust.mat", new Color(1.00f, 0.92f, 0.68f, 0.78f), dustMoteTex);

            ParticleSystem[] pillars = new ParticleSystem[2];
            float[] xSides = { -3.85f, 3.85f };
            string[] names = { "FeverStageSparks_Left", "FeverStageSparks_Right" };

            for (int i = 0; i < 2; i++)
            {
                GameObject go = new GameObject(names[i]);
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(xSides[i], 0.35f, 6.4f);

                ParticleSystem ps = go.AddComponent<ParticleSystem>();
                var m = ps.main;
                m.loop = true;
                m.playOnAwake = true;
                m.prewarm = false;
                m.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.8f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(0.55f, 1.35f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.21f);
                m.startColor = new Color(0.52f, 0.84f, 1.00f, 0.50f);
                m.maxParticles = 40;

                var em = ps.emission;
                em.rateOverTime = 0f; // 20콤보 / 50콤보 / 드롭 구간에서 ArenaBeatPulse가 자동 점화

                var sh = ps.shape;
                sh.shapeType = ParticleSystemShapeType.Box;
                sh.scale = new Vector3(0.9f, 0.3f, 8.5f);
                sh.rotation = new Vector3(-90f, 0f, 0f);

                var ns = ps.noise;
                ns.enabled = true;
                ns.strength = 0.26f;
                ns.frequency = 0.4f;

                var sz = ps.sizeOverLifetime;
                sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0.25f),
                    new Keyframe(0.30f, 1.0f),
                    new Keyframe(1f, 0f)));

                var col = ps.colorOverLifetime;
                col.enabled = true;
                Gradient g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1.00f, 0.88f, 0.54f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.65f, 0.28f), new GradientAlphaKey(0f, 1f) });
                col.color = g;

                ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.sharedMaterial = feverMat;
                    psr.shadowCastingMode = ShadowCastingMode.Off;
                    psr.receiveShadows = false;
                }

                pillars[i] = ps;
            }

            return pillars;
        }

        private static void BuildStageFlowParticles(Transform parent)
        {
            Texture2D dustMoteTex = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackDustMoteTexPath);
            Material flowMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_AmbientDust.mat")
                ?? CreateOrUpdateParticleMaterial($"{MaterialsDir}/Mat_AmbientDust.mat", new Color(0.86f, 0.94f, 1.00f, 0.72f), dustMoteTex);

            // 4레일 지평선 뒤쪽에서 양옆으로 은은하게 흘러오는 공간감 보케 파티클 (노트 시인성 방해 없음)
            GameObject flowObj = new GameObject("StageHorizonFlowParticles");
            flowObj.transform.SetParent(parent, false);
            flowObj.transform.position = new Vector3(0f, 2.0f, 11.2f);

            ParticleSystem ps = flowObj.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 5.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.28f, 0.68f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.11f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.50f, 0.84f, 1.00f, 0.50f), new Color(1.00f, 0.86f, 0.50f, 0.46f));
            main.maxParticles = 42;

            var emission = ps.emission;
            emission.rateOverTime = 9.0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Donut;
            shape.radius = 4.6f;
            shape.donutRadius = 0.65f;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.z = new ParticleSystem.MinMaxCurve(-1.4f, -0.7f);
            vel.y = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.58f, 0.88f, 1.00f), 0f), new GradientColorKey(new Color(1.00f, 0.88f, 0.56f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.52f, 0.25f), new GradientAlphaKey(0.38f, 0.72f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            ParticleSystemRenderer psr = flowObj.GetComponent<ParticleSystemRenderer>();
            if (psr != null)
            {
                psr.sharedMaterial = flowMat;
                psr.shadowCastingMode = ShadowCastingMode.Off;
                psr.receiveShadows = false;
            }
        }

        private static void CreateDecoBar(Transform parent, string name, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bar.name = name;
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = pos;
            bar.transform.localRotation = Quaternion.Euler(euler);
            bar.transform.localScale = scale;
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            Renderer r = bar.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static Camera SetupXRRigAndUIInfra(
            out VRScreenFader screenFader,
            out VRStickRigBootstrap stickBootstrap)
        {
            screenFader = null;
            stickBootstrap = null;

            // XR Interaction Manager (00_VRCore에 단 1개만 영속 배치)
            GameObject xriManagerObj = new GameObject("XR Interaction Manager");
            xriManagerObj.AddComponent<XRInteractionManager>();

            // EventSystem + XRUIInputModule (VR 레이저 포인터 + 에디터 마우스 모두 지원)
            GameObject eventSysObj = new GameObject("EventSystem");
            eventSysObj.AddComponent<EventSystem>();
            XRUIInputModule uiModule = eventSysObj.AddComponent<XRUIInputModule>();
            uiModule.enableXRInput = true;
            uiModule.enableMouseInput = true;
            uiModule.enableTouchInput = true;
            uiModule.enableBuiltinActionsAsFallback = true;

            // XR Origin (XR Rig) 영속 프리팹 배치
            GameObject xrOriginPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefabPath);
            Camera xrCam = null;

            if (xrOriginPrefab != null)
            {
                GameObject xrOrigin = Object.Instantiate(xrOriginPrefab);
                xrOrigin.name = "XR Origin (XR Rig)";
                xrOrigin.transform.position = Vector3.zero;
                xrOrigin.transform.rotation = Quaternion.identity;

                // XRInputModalityManager가 컨트롤러를 SetActive(false)로 숨기는 문제 차단
                XRInputModalityManager modalityMgr = xrOrigin.GetComponent<XRInputModalityManager>();
                if (modalityMgr != null)
                {
                    modalityMgr.enabled = false;
                }

                Transform leftCtrl = FindDeepChild(xrOrigin.transform, "Left Controller");
                Transform rightCtrl = FindDeepChild(xrOrigin.transform, "Right Controller");
                if (leftCtrl != null) leftCtrl.gameObject.SetActive(true);
                if (rightCtrl != null) rightCtrl.gameObject.SetActive(true);

                // 미사용 Poke/Gaze 레티클(화면 하단 정중앙 흰색 점 유발) 비활성화
                foreach (Transform t in xrOrigin.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Poke Point Affordances" || t.name == "Poke Point" || t.name == "Gaze Interactor")
                    {
                        t.gameObject.SetActive(false);
                    }
                }

                // NearFarInteractor를 XRGrabInteractable 드럼스틱에 최적화하여 씬에 직접 직렬화
                int stickLayer = LayerMask.NameToLayer("Stick");
                int stickBit = stickLayer >= 0 ? (1 << stickLayer) : 0;
                foreach (NearFarInteractor nfi in xrOrigin.GetComponentsInChildren<NearFarInteractor>(true))
                {
                    nfi.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Toggle;
                    nfi.farAttachMode = InteractorFarAttachMode.Near;

                    if (stickBit != 0)
                    {
                        if (nfi.nearInteractionCaster is SphereInteractionCaster sc) sc.physicsLayerMask |= stickBit;
                        if (nfi.farInteractionCaster is CurveInteractionCaster cc) cc.raycastMask |= stickBit;
                    }

                    if (nfi.interactionAttachController is InteractionAttachController attachCtrl)
                    {
                        attachCtrl.useManipulationInput = false;
                        attachCtrl.motionStabilizationMode = MotionStabilizationMode.Never;
                    }
                    EditorUtility.SetDirty(nfi);
                }

                stickBootstrap = xrOrigin.AddComponent<VRStickRigBootstrap>();
                xrCam = xrOrigin.GetComponentInChildren<Camera>(true);
            }
            else
            {
                Debug.LogWarning($"[VR Rhythm Beat] '{XROriginPrefabPath}'를 찾지 못해 임시 Main Camera를 생성합니다.");
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                camObj.transform.position = new Vector3(0f, 1.55f, 0f);
                xrCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            // 황혼 해안가 파노라마 스카이박스 + URP Soft Bloom + VR 카메라 부착형 부드러운 페이더
            if (xrCam != null)
            {
                xrCam.clearFlags = CameraClearFlags.Skybox;
                xrCam.backgroundColor = new Color(0.055f, 0.085f, 0.145f, 1f);

                UniversalAdditionalCameraData urpCam = xrCam.GetComponent<UniversalAdditionalCameraData>();
                if (urpCam == null) urpCam = xrCam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                urpCam.renderPostProcessing = true;

                // 애디티브 스테이지 전환 시 눈부심/깜빡임 없는 부드러운 VR 스크린 페이더
                GameObject fadeQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                fadeQuad.name = "VRScreenFadeQuad";
                fadeQuad.transform.SetParent(xrCam.transform, false);
                fadeQuad.transform.localPosition = new Vector3(0f, 0f, 0.18f);
                fadeQuad.transform.localRotation = Quaternion.identity;
                fadeQuad.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                Object.DestroyImmediate(fadeQuad.GetComponent<Collider>());

                Renderer fadeRenderer = fadeQuad.GetComponent<Renderer>();
                Material fadeMat = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialsDir}/Mat_VRScreenFade.mat");
                if (fadeMat == null) fadeMat = CreateOrUpdateFadeMaterial($"{MaterialsDir}/Mat_VRScreenFade.mat");
                fadeRenderer.sharedMaterial = fadeMat;
                fadeRenderer.shadowCastingMode = ShadowCastingMode.Off;
                fadeRenderer.receiveShadows = false;
                fadeRenderer.enabled = false;

                screenFader = xrCam.gameObject.AddComponent<VRScreenFader>();
                screenFader.Configure(fadeRenderer);
            }

            return xrCam;
        }

        private static Canvas CreateVRWorldCanvas(string name, Vector3 worldPos, Vector2 sizeDelta, float scale, Camera worldCamera)
        {
            GameObject canvasObj = new GameObject(name);
            canvasObj.transform.position = worldPos;
            canvasObj.transform.rotation = Quaternion.identity;
            canvasObj.transform.localScale = Vector3.one * scale;

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = worldCamera;

            RectTransform rt = canvasObj.GetComponent<RectTransform>();
            rt.sizeDelta = sizeDelta;

            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<TrackedDeviceGraphicRaycaster>();
            return canvas;
        }

        private static void ApplySoftSprite(Image img, Color color)
        {
            Sprite softSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SoftUiSpritePath);
            if (softSprite != null)
            {
                img.sprite = softSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1f;
            }
            img.color = color;
        }

        private static void CreatePanelBackground(Transform parent, Color color)
        {
            GameObject bgObj = new GameObject("PanelBG");
            bgObj.transform.SetParent(parent, false);
            Image bg = bgObj.AddComponent<Image>();
            ApplySoftSprite(bg, color);
            RectTransform rt = bgObj.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static TMP_Text CreateTmpText(Transform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, Color color, bool bold = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(bold ? KoreanBoldFontSdfPath : KoreanFontSdfPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(KoreanFontSdfPath);
            if (font != null)
            {
                tmp.font = font;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Normal;
            tmp.textWrappingMode = TextWrappingModes.Normal;

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return tmp;
        }

        private static Button CreateVRButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, Color bgColor, float fontSize, bool bold = false)
        {
            GameObject btnObj = new GameObject(name);
            btnObj.transform.SetParent(parent, false);

            Image img = btnObj.AddComponent<Image>();
            ApplySoftSprite(img, bgColor);

            Button btn = btnObj.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.22f, 1.24f, 1.28f, 1f);
            cb.pressedColor = new Color(0.84f, 0.86f, 0.90f, 1f);
            cb.selectedColor = new Color(1.12f, 1.14f, 1.18f, 1f);
            cb.fadeDuration = 0.12f;
            btn.colors = cb;

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            CreateTmpText(btnObj.transform, "Label", label, Vector2.zero, size - new Vector2(28f, 14f), fontSize, bold ? UiTextPrimary : UiTextSecondary, bold: bold);
            return btn;
        }

        private static void EnsureDirectories()
        {
            if (!Directory.Exists(ScenesDir)) Directory.CreateDirectory(ScenesDir);
            if (!Directory.Exists(MaterialsDir)) Directory.CreateDirectory(MaterialsDir);
            if (!Directory.Exists(PrefabsDir)) Directory.CreateDirectory(PrefabsDir);
            if (!Directory.Exists(BeatmapsDir)) Directory.CreateDirectory(BeatmapsDir);
            if (!Directory.Exists(MeshesDir)) Directory.CreateDirectory(MeshesDir);
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);
        }

        /// <summary>
        /// 테두리 선이 도드라지지 않는 부드러운 안티앨리어싱 9-Slice 둥근 글래스 UI 스프라이트를 생성합니다.
        /// </summary>
        private static Sprite CreateOrUpdateSoftUiSprite()
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);

            const int size = 128;
            const float radius = 30f;
            const float halfBox = 58f;
            const float center = (size - 1) * 0.5f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - center) - (halfBox - radius);
                    float dy = Mathf.Abs(y - center) - (halfBox - radius);
                    float outside = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude;
                    float inside = Mathf.Min(Mathf.Max(dx, dy), 0f);
                    float sdf = outside + inside - radius;

                    // 가장자리를 4px 폭으로 부드럽게 페더링해 날카로운 테두리 느낌 제거
                    float alpha = 1f - Mathf.SmoothStep(-3.5f, 1.5f, sdf);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(SoftUiSpritePath, png);

            AssetDatabase.ImportAsset(SoftUiSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter ti = AssetImporter.GetAtPath(SoftUiSpritePath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spriteBorder = new Vector4(42f, 42f, 42f, 42f);
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(SoftUiSpritePath);
        }

        /// <summary>
        /// Alan Walker - Fade (NCS) 영상 특유의 깊은 별빛 인디고 밤하늘 + 수평선 부드러운 노을 띠를
        /// 눈이 피로하지 않은 저눈부심 파노라마 스카이박스 텍스처 및 머티리얼로 자동 생성합니다.
        /// </summary>
        private static Material CreateOrUpdateTwilightSkyboxMaterial()
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);

            const int width = 512;
            const int height = 256;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[width * height];

            // 저자극 트와일라잇 해안가 팔레트
            Color seaDark = new Color(0.035f, 0.058f, 0.105f);
            Color horizonWater = new Color(0.068f, 0.102f, 0.175f);
            Color sunsetAmber = new Color(0.54f, 0.36f, 0.24f);     // 눈부시지 않은 차분한 허니 노을
            Color duskPeriwinkle = new Color(0.18f, 0.27f, 0.40f);
            Color midIndigo = new Color(0.082f, 0.135f, 0.245f);
            Color zenithNight = new Color(0.035f, 0.058f, 0.125f);

            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1); // 0=아래, 0.5=수평선, 1=천정
                for (int x = 0; x < width; x++)
                {
                    float u = x / (float)width;
                    // 정면(+Z) 방향을 중심으로 수평선 노을이 은은하게 퍼지도록 방위각 가중치 부여
                    float sunAzimuthGlow = Mathf.Pow(0.5f + 0.5f * Mathf.Cos((u - 0.5f) * Mathf.PI * 2f), 2.2f);

                    Color c;
                    if (v < 0.485f)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, v / 0.485f);
                        c = Color.Lerp(seaDark, horizonWater, t);
                        float waterReflect = Mathf.Exp(-Mathf.Pow((0.485f - v) / 0.055f, 2f)) * (0.28f + 0.32f * sunAzimuthGlow);
                        c = Color.Lerp(c, sunsetAmber * 0.72f, waterReflect);
                    }
                    else if (v < 0.545f)
                    {
                        float t = (v - 0.485f) / 0.060f;
                        Color bandPeak = Color.Lerp(duskPeriwinkle, sunsetAmber, 0.38f + 0.62f * sunAzimuthGlow);
                        c = Color.Lerp(bandPeak, duskPeriwinkle, Mathf.SmoothStep(0f, 1f, t));
                    }
                    else if (v < 0.70f)
                    {
                        float t = (v - 0.545f) / 0.155f;
                        c = Color.Lerp(duskPeriwinkle, midIndigo, Mathf.SmoothStep(0f, 1f, t));
                    }
                    else
                    {
                        float t = (v - 0.70f) / 0.30f;
                        c = Color.Lerp(midIndigo, zenithNight, Mathf.SmoothStep(0f, 1f, t));
                    }

                    pixels[y * width + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            // 상단 밤하늘에 잔잔하고 부드러운 미세 별빛(저대비, 눈 피로 없음) 배치
            System.Random rng = new System.Random(20141119);
            for (int s = 0; s < 160; s++)
            {
                int sx = rng.Next(2, width - 2);
                int sy = rng.Next((int)(height * 0.62f), height - 3);
                float bright = 0.22f + (float)rng.NextDouble() * 0.36f;
                Color starCol = (s % 4 == 0)
                    ? new Color(0.95f, 0.86f, 0.66f) * bright
                    : new Color(0.76f, 0.86f, 0.98f) * bright;

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        float falloff = (dx == 0 && dy == 0) ? 1f : 0.28f;
                        int idx = (sy + dy) * width + (sx + dx);
                        pixels[idx] = new Color(
                            Mathf.Clamp01(pixels[idx].r + starCol.r * falloff),
                            Mathf.Clamp01(pixels[idx].g + starCol.g * falloff),
                            Mathf.Clamp01(pixels[idx].b + starCol.b * falloff),
                            1f);
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(TwilightSkyTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(TwilightSkyTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter ti = AssetImporter.GetAtPath(TwilightSkyTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapModeU = TextureWrapMode.Repeat;
                ti.wrapModeV = TextureWrapMode.Clamp;
                ti.mipmapEnabled = false;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            Texture2D skyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(TwilightSkyTexPath);
            string matPath = $"{MaterialsDir}/Mat_TwilightCoastSkybox.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader skyShader = Shader.Find("Skybox/Panoramic");
            if (skyShader == null) skyShader = Shader.Find("Universal Render Pipeline/Unlit");

            if (mat == null)
            {
                mat = new Material(skyShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = skyShader;
            }

            mat.SetTexture("_MainTex", skyTex);
            mat.SetColor("_Tint", new Color(0.52f, 0.52f, 0.54f, 1f));
            mat.SetFloat("_Exposure", 0.95f);
            mat.SetFloat("_Rotation", 90f);
            mat.SetFloat("_Mapping", 1f);
            mat.SetFloat("_ImageType", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Regular(보조용) + Bold(강조용) 2종 동적 한글 SDF TMP 폰트 에셋을 생성하고
        /// TMP_Settings 전역 폴백 테이블에도 자동 등록합니다.
        /// </summary>
        private static TMP_FontAsset CreateOrUpdateKoreanFontAsset()
        {
            TMP_FontAsset regularFont = BuildSingleDynamicFontAsset(KoreanFontTtfPath, @"C:\Windows\Fonts\malgun.ttf", KoreanFontSdfPath, "MalgunGothic_SDF");
            BuildSingleDynamicFontAsset(KoreanBoldFontTtfPath, @"C:\Windows\Fonts\malgunbd.ttf", KoreanBoldFontSdfPath, "MalgunGothic_Bold_SDF");

            if (regularFont != null)
            {
                if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(regularFont))
                {
                    TMP_Settings.fallbackFontAssets.Add(regularFont);
                    EditorUtility.SetDirty(TMP_Settings.instance);
                }

                TMP_FontAsset defFont = TMP_Settings.defaultFontAsset;
                if (defFont != null)
                {
                    if (defFont.fallbackFontAssetTable == null)
                    {
                        defFont.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
                    }
                    if (!defFont.fallbackFontAssetTable.Contains(regularFont))
                    {
                        defFont.fallbackFontAssetTable.Add(regularFont);
                        EditorUtility.SetDirty(defFont);
                    }
                }
            }

            return regularFont;
        }

        private static TMP_FontAsset BuildSingleDynamicFontAsset(string ttfAssetPath, string winFallbackPath, string sdfAssetPath, string assetName)
        {
            string fontsDir = Path.GetDirectoryName(sdfAssetPath);
            if (!Directory.Exists(fontsDir)) Directory.CreateDirectory(fontsDir);

            if (!File.Exists(ttfAssetPath) && File.Exists(winFallbackPath))
            {
                File.Copy(winFallbackPath, ttfAssetPath, true);
            }
            if (!File.Exists(ttfAssetPath)) return null;

            AssetDatabase.ImportAsset(ttfAssetPath, ImportAssetOptions.ForceSynchronousImport);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfAssetPath);
            if (sourceFont == null) return null;

            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfAssetPath);
            if (fontAsset == null)
            {
                fontAsset = TMP_FontAsset.CreateFontAsset(
                    sourceFont,
                    64,
                    6,
                    GlyphRenderMode.SDFAA,
                    1024,
                    1024,
                    AtlasPopulationMode.Dynamic,
                    true);

                if (fontAsset != null)
                {
                    fontAsset.name = assetName;
                    AssetDatabase.CreateAsset(fontAsset, sdfAssetPath);

                    if (fontAsset.atlasTexture != null)
                    {
                        fontAsset.atlasTexture.name = $"{assetName} Atlas";
                        AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);
                    }
                    if (fontAsset.material != null)
                    {
                        fontAsset.material.name = $"{assetName} Material";
                        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
                    }
                    EditorUtility.SetDirty(fontAsset);
                    AssetDatabase.SaveAssets();
                }
            }

            return fontAsset;
        }

        private static void EnsurePhysicsLayersAndMatrix()
        {
            SerializedObject tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");

            SetLayerIfEmpty(layersProp, 6, "Stick");
            SetLayerIfEmpty(layersProp, 7, "HitPad");
            SetLayerIfEmpty(layersProp, 8, "Note");
            tagManager.ApplyModifiedProperties();

            int stickLayer = LayerMask.NameToLayer("Stick");
            int hitPadLayer = LayerMask.NameToLayer("HitPad");
            int noteLayer = LayerMask.NameToLayer("Note");

            if (stickLayer >= 0 && hitPadLayer >= 0)
            {
                for (int l = 0; l < 32; l++)
                {
                    Physics.IgnoreLayerCollision(stickLayer, l, l != hitPadLayer);
                }
            }

            if (noteLayer >= 0)
            {
                for (int l = 0; l < 32; l++)
                {
                    Physics.IgnoreLayerCollision(noteLayer, l, true);
                }
            }
        }

        private static void SetLayerIfEmpty(SerializedProperty layersProp, int index, string layerName)
        {
            SerializedProperty sp = layersProp.GetArrayElementAtIndex(index);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = layerName;
            }
        }

        /// <summary>
        /// Alan Walker - Fade 황혼 해안가 수면 반사 머티리얼:
        /// 깊은 남색 밤바다 위에 정면(+Z) 노을 수평선으로 이어지는 부드러운 금빛 물결 반사 + ParticlePack WaterNormal 노멀맵 적용.
        /// </summary>
        private static Material CreateOrUpdateTwilightOceanMaterial(string assetPath)
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);

            const int size = 512;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            Color deepSea = new Color(0.015f, 0.030f, 0.068f);
            Color midSea = new Color(0.026f, 0.050f, 0.105f);
            Color sunsetReflect = new Color(0.46f, 0.31f, 0.20f);
            Color cyanRipple = new Color(0.07f, 0.14f, 0.26f);

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0.5 = center, 1.0 = +Z horizon
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1);
                    float dx = (u - 0.5f) * 2f;
                    float dz = (v - 0.5f) * 2f;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);

                    // 기본 깊은 밤바다 그라데이션 + 잔잔한 동심원 수면 물결
                    float wave = 0.5f + 0.5f * Mathf.Sin(dist * 56f + Mathf.Sin(dx * 16f) * 1.6f) * Mathf.Cos(dz * 30f);
                    Color c = Color.Lerp(midSea, deepSea, Mathf.Clamp01(dist * 0.92f));
                    c = Color.Lerp(c, cyanRipple, wave * 0.22f * (1f - Mathf.Clamp01(dist * 0.65f)));

                    // 정면(+Z) 수평선 방향으로 퍼지는 은은한 노을빛 바다 반사 경로 (눈부심 없는 저채도 앰버)
                    if (dz > 0.02f)
                    {
                        float forwardT = Mathf.Clamp01(dz);
                        float widthScale = Mathf.Lerp(0.14f, 0.36f, forwardT);
                        float corridor = Mathf.Exp(-(dx * dx) / (widthScale * widthScale));
                        float shimmer = 0.64f + 0.36f * Mathf.Sin(dz * 84f + Mathf.Sin(dx * 26f) * 2.2f);
                        float reflectStrength = corridor * Mathf.SmoothStep(0.04f, 0.85f, forwardT) * shimmer * 0.72f;
                        c = Color.Lerp(c, sunsetReflect, reflectStrength);
                    }

                    pixels[y * size + x] = new Color(c.r, c.g, c.b, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(TwilightSeaTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(TwilightSeaTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter ti = AssetImporter.GetAtPath(TwilightSeaTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            Texture2D seaAlbedo = AssetDatabase.LoadAssetAtPath<Texture2D>(TwilightSeaTexPath);
            Texture2D waterNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(ParticlePackWaterNormalPath);

            Material mat = CreateOrUpdateLitMaterial(assetPath, new Color(0.82f, 0.86f, 0.94f), new Color(0.75f, 0.60f, 0.48f) * 0.30f, 0.22f, 0.04f);
            if (seaAlbedo != null)
            {
                mat.SetTexture("_BaseMap", seaAlbedo);
                mat.SetTexture("_EmissionMap", seaAlbedo);
            }
            if (waterNormal != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", waterNormal);
                mat.SetTextureScale("_BumpMap", new Vector2(22f, 22f));
                mat.SetFloat("_BumpScale", 0.22f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// 4레일 전용 홀로그램 리듬 트랙 머티리얼:
        /// 깊은 미드나잇 유리 바탕 + 중앙 슬림 가이드 라인 + 은은한 박자 가로 눈금으로 원근감과 판정 시인성을 극대화합니다.
        /// </summary>
        private static Material CreateOrUpdateHoloLaneMaterial(string assetPath)
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);

            const int w = 256;
            const int h = 512;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];

            Color laneCenterDark = new Color(0.018f, 0.030f, 0.068f);
            Color laneEdgeDark = new Color(0.032f, 0.056f, 0.118f);
            Color guideCyan = new Color(0.32f, 0.68f, 0.96f);
            Color gridSoft = new Color(0.24f, 0.48f, 0.76f);

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)h;
                // 4등분 가로 박자 눈금선 (부드러운 페더링)
                float gridPhase = (v * 4f) % 1f;
                float gridDist = Mathf.Min(gridPhase, 1f - gridPhase);
                float gridLine = 1f - Mathf.SmoothStep(0.005f, 0.016f, gridDist);

                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float edgeFactor = Mathf.Abs(u - 0.5f) * 2f; // 0=center, 1=edge

                    Color c = Color.Lerp(laneCenterDark, laneEdgeDark, edgeFactor * edgeFactor);

                    // 중앙 초슬림 홀로그램 가이드 라인
                    float centerLine = 1f - Mathf.SmoothStep(0.003f, 0.011f, Mathf.Abs(u - 0.5f));
                    c = Color.Lerp(c, guideCyan, centerLine * 0.24f);

                    // 가장자리 부드러운 림 하이라이트
                    float rimLine = Mathf.SmoothStep(0.90f, 0.99f, edgeFactor);
                    c = Color.Lerp(c, guideCyan, rimLine * 0.22f);

                    // 가로 박자 눈금선 (양끝 페이드)
                    float horizFade = 1f - Mathf.SmoothStep(0.70f, 0.94f, edgeFactor);
                    c = Color.Lerp(c, gridSoft, gridLine * horizFade * 0.22f);

                    // 딥 스모크 글래스 알파 (4K 은하수가 유리 너머로 고급스럽게 투과)
                    float glassAlpha = Mathf.Lerp(0.24f, 0.52f, edgeFactor * edgeFactor);
                    glassAlpha = Mathf.Clamp01(glassAlpha + centerLine * 0.22f + gridLine * horizFade * 0.14f);

                    pixels[y * w + x] = new Color(c.r, c.g, c.b, glassAlpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(LaneHoloTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(LaneHoloTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter ti = AssetImporter.GetAtPath(LaneHoloTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.wrapModeU = TextureWrapMode.Clamp;
                ti.wrapModeV = TextureWrapMode.Repeat;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            Texture2D laneTex = AssetDatabase.LoadAssetAtPath<Texture2D>(LaneHoloTexPath);
            Material mat = CreateOrUpdateLitMaterial(assetPath, Color.white, new Color(0.38f, 0.68f, 0.94f) * 0.24f, 0.20f, 0.08f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 2960;
            if (laneTex != null)
            {
                mat.SetTexture("_BaseMap", laneTex);
                mat.SetTextureScale("_BaseMap", new Vector2(1f, 3.5f));
                mat.SetTexture("_EmissionMap", laneTex);
                mat.SetTextureScale("_EmissionMap", new Vector2(1f, 3.5f));
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// 별빛이 그대로 투과되는 투명 스모크 글래스 홀로그램 판정 게이트 머티리얼:
        /// 중앙 레이저 조준선(──◆──)과 4각 코너 브래킷만 선명하게 각인되고 바탕은 반투명 유리로 유지됩니다.
        /// </summary>
        private static Material CreateOrUpdateHitReceptorMaterial(string assetPath)
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);

            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];

            Color glassDark = new Color(0.055f, 0.140f, 0.260f);
            Color glassEdge = new Color(0.24f, 0.68f, 0.96f);
            Color laserCyan = new Color(0.54f, 0.92f, 1.00f);
            Color coreWhite = new Color(0.92f, 0.98f, 1.00f);

            for (int y = 0; y < size; y++)
            {
                float v = y / (float)(size - 1); // 0=앞쪽 리딩 엣지, 1=뒤쪽 트레일링 엣지
                float dy = Mathf.Abs(v - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)(size - 1); // 0=좌측 윙팁, 0.5=V 중앙 꼭짓점, 1=우측 윙팁
                    float dx = Mathf.Abs(u - 0.5f) * 2f;

                    // V자 윙을 따라 매끈하게 발광하는 반투명 홀로그램 유리 그라데이션
                    Color c = Color.Lerp(glassEdge, glassDark, dy * 0.65f);
                    float alpha = Mathf.Lerp(0.42f, 0.24f, dy);

                    // 중앙 에너지 필라멘트 라인 (V자 날개 전체를 관통)
                    float centerStripe = 1f - Mathf.SmoothStep(0.06f, 0.22f, dy);
                    c = Color.Lerp(c, laserCyan, centerStripe * 0.72f);
                    alpha = Mathf.Clamp01(alpha + centerStripe * 0.36f);

                    // 중앙 V 꼭짓점 순백 포커스 글로우
                    float apexGlow = (1f - Mathf.SmoothStep(0.02f, 0.14f, dx)) * (1f - Mathf.SmoothStep(0.10f, 0.45f, dy));
                    c = Color.Lerp(c, coreWhite, apexGlow * 0.78f);
                    alpha = Mathf.Clamp01(alpha + apexGlow * 0.42f);

                    pixels[y * size + x] = new Color(c.r, c.g, c.b, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(HitReceptorTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(HitReceptorTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter ti = AssetImporter.GetAtPath(HitReceptorTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            Texture2D recTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HitReceptorTexPath);
            Material mat = CreateOrUpdateLitMaterial(assetPath, new Color(0.88f, 0.95f, 1.00f, 0.82f), new Color(0.42f, 0.82f, 1.00f) * 0.58f, 0.32f, 0.12f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 2985;
            if (recTex != null)
            {
                mat.SetTexture("_BaseMap", recTex);
                mat.SetTexture("_EmissionMap", recTex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// 이중 플라즈마 에너지 프리즘 노트 코어 머티리얼:
        /// 에너지 세이버 블레이드와 동일한 순백 고휘도 중앙 필라멘트 + 크리스탈 각면 림 하이라이트.
        /// </summary>
        private static Material CreateOrUpdateNoteCoreMaterial(string assetPath)
        {
            if (!Directory.Exists(UiAssetsDir)) Directory.CreateDirectory(UiAssetsDir);

            const int w = 256;
            const int h = 128;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                float dy = Mathf.Abs(v - 0.5f) * 2f;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float dx = Mathf.Abs(u - 0.5f) * 2f;

                    // 크리스탈 각면 명암 + 중앙 순백 에너지 필라멘트 코어 + 샤프한 테두리 림 발광
                    float facetShade = Mathf.Lerp(0.84f, 0.52f, Mathf.Clamp01(dy * 0.82f + dx * 0.18f));
                    float coreFilament = (1f - Mathf.SmoothStep(0.06f, 0.22f, dy)) * (1f - Mathf.SmoothStep(0.72f, 0.94f, dx));
                    float rimHighlight = Mathf.SmoothStep(0.78f, 0.96f, Mathf.Max(dy, dx)) * 0.28f;
                    float lum = Mathf.Clamp01(facetShade + coreFilament * 0.52f + rimHighlight);
                    pixels[y * w + x] = new Color(lum, lum, lum, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(NoteCoreTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(NoteCoreTexPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter ti = AssetImporter.GetAtPath(NoteCoreTexPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
            }

            Texture2D coreTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NoteCoreTexPath);
            Material mat = CreateOrUpdateLitMaterial(assetPath, new Color(0.42f, 0.88f, 1.00f), new Color(0.32f, 0.82f, 1.00f) * 1.45f, 0.52f, 0.20f);
            if (coreTex != null)
            {
                mat.SetTexture("_BaseMap", coreTex);
                mat.SetTexture("_EmissionMap", coreTex);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateLitMaterial(string assetPath, Color baseColor, Color emissionColor, float smoothness, float metallic)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);

            if (emissionColor.maxColorComponent > 0.001f)
            {
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            else
            {
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
                mat.DisableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", Color.black);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateFadeMaterial(string assetPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", new Color(0.03f, 0.045f, 0.08f, 0f));
            mat.renderQueue = 4000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateFocusVeilMaterial(string assetPath)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 2f); // InwardSphereMesh 안쪽 면만 렌더
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetColor("_BaseColor", new Color(0.018f, 0.028f, 0.060f, 0.996f));
            // renderQueue 2600: Skybox(2500)는 덮고, TMP 그랩 프롬프트(3000)보다는 확실히 먼저 그려 가림 버그 완전 차단!
            mat.renderQueue = 2600;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateParticleMaterial(string assetPath, Color color, Texture2D mainTex = null, bool additive = true)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            // URP Particles/Unlit 투명 + Additive(또는 Alpha) 정식 설정:
            // 사각 테두리 없이 검정 배경/알파 채널 텍스처가 실크처럼 부드럽게 발광합니다.
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", additive ? 2f : 0f);
            mat.SetFloat("_ColorMode", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetFloat("_AlphaClip", 0f);

            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive)
            {
                mat.EnableKeyword("_BLENDMODE_ADD");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else
            {
                mat.DisableKeyword("_BLENDMODE_ADD");
            }
            mat.renderQueue = 3100;

            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
                mat.SetTexture("_MainTex", mainTex);
            }

            mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static NoteController CreateNoteCubePrefab(Material noteMat, Material noteBaseMat)
        {
            string prefabPath = $"{PrefabsDir}/NoteCube.prefab";

            // 순수 발광 3D V자 쉐브론 에어로-윙 에너지 노트 (검은 덩어리 제로! 정밀 에너지 세이버와 완벽 통일):
            // 1) NoteCoreBar   : 이음새 없는 단일 3D 베벨 V자 쉐브론 프리즘 코어 (단일=아이스 사파이어 / 동시타=스타라이트 골드)
            // 2) NoteAuraShell : 외곽 반투명 가산(Additive) 플라즈마 광채 셸
            Mesh chevronCoreMesh = BuildAndSaveChevronWingMesh($"{MeshesDir}/NoteRoundedPill.asset", 0.168f, 0.052f, 0.046f, 0.024f, 0.007f);

            Material noteAuraMat = CreateOrUpdateParticleMaterial(
                $"{MaterialsDir}/Mat_NoteAuraShell.mat",
                new Color(0.24f, 0.78f, 1.00f, 0.32f),
                null,
                additive: true);
            noteAuraMat.SetFloat("_Cull", 2f);
            noteAuraMat.renderQueue = 3040;
            EditorUtility.SetDirty(noteAuraMat);

            GameObject temp = new GameObject("NoteCube");
            int noteLayer = LayerMask.NameToLayer("Note");
            if (noteLayer >= 0) temp.layer = noteLayer;

            GameObject coreObj = new GameObject("NoteCoreBar");
            coreObj.transform.SetParent(temp.transform, false);
            coreObj.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            if (noteLayer >= 0) coreObj.layer = noteLayer;
            coreObj.AddComponent<MeshFilter>().sharedMesh = chevronCoreMesh;
            MeshRenderer coreR = coreObj.AddComponent<MeshRenderer>();
            coreR.sharedMaterial = noteMat;
            coreR.shadowCastingMode = ShadowCastingMode.Off;
            coreR.receiveShadows = false;

            GameObject auraObj = new GameObject("NoteAuraShell");
            auraObj.transform.SetParent(temp.transform, false);
            auraObj.transform.localPosition = new Vector3(0f, 0.008f, 0f);
            auraObj.transform.localScale = new Vector3(1.07f, 1.48f, 1.24f);
            if (noteLayer >= 0) auraObj.layer = noteLayer;
            auraObj.AddComponent<MeshFilter>().sharedMesh = chevronCoreMesh;
            MeshRenderer auraR = auraObj.AddComponent<MeshRenderer>();
            auraR.sharedMaterial = noteAuraMat;
            auraR.shadowCastingMode = ShadowCastingMode.Off;
            auraR.receiveShadows = false;

            temp.AddComponent<NoteController>();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            Object.DestroyImmediate(temp);
            return saved.GetComponent<NoteController>();
        }

        private static StickController CreateStickPrefab(Material handleMat, Material rodMat, Material trailMat = null)
        {
            string prefabPath = $"{PrefabsDir}/VRStick.prefab";
            GameObject root = new GameObject("VRStick");

            int stickLayer = LayerMask.NameToLayer("Stick");
            if (stickLayer >= 0) root.layer = stickLayer;

            CapsuleCollider cap = root.AddComponent<CapsuleCollider>();
            cap.isTrigger = false;
            cap.direction = 2;
            cap.radius = 0.044f;
            cap.height = 0.84f;
            cap.center = new Vector3(0f, 0f, 0.35f);

            Rigidbody rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            // 손잡이 중심 고정 그랩 기준점 (잡을 때 손목 각도가 자연스러운 드럼스틱 방향으로 1:1 고정)
            GameObject gripAttach = new GameObject("GripAttachPoint");
            gripAttach.transform.SetParent(root.transform, false);
            gripAttach.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            gripAttach.transform.localRotation = Quaternion.Euler(-15f, 0f, 0f);

            // XRGrabInteractable (그랩 컴포넌트) 부착 및 드리프트 방지 고정 설정
            XRGrabInteractable grab = root.AddComponent<XRGrabInteractable>();
            grab.attachTransform = gripAttach.transform;
            grab.useDynamicAttach = false;
            grab.matchAttachPosition = true;
            grab.matchAttachRotation = true;
            grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            grab.trackPosition = true;
            grab.trackRotation = true;
            grab.smoothPosition = false;
            grab.smoothRotation = false;
            grab.throwOnDetach = false;
            grab.forceGravityOnDetach = false;
            grab.retainTransformParent = false;

            root.AddComponent<StickController>();

            // 정밀 가공 Beat-Saber 스타일 슬림 에너지 세이버/리듬 바통 (0.80m)
            // 투박한 판타지 지팡이 대신 우주 글래스 하이웨이와 100% 일체화되는 미니멀 하이엔드 디자인
            Material titaniumMat = CreateOrUpdateLitMaterial(
                $"{MaterialsDir}/Mat_StickTitanium.mat",
                new Color(0.46f, 0.54f, 0.68f),
                Color.black,
                0.86f,
                0.90f);
            Material emitterLedMat = CreateOrUpdateLitMaterial(
                $"{MaterialsDir}/Mat_StickEmitterLed.mat",
                new Color(0.84f, 0.96f, 1.00f),
                new Color(0.36f, 0.84f, 1.00f) * 1.65f,
                0.30f,
                0.10f);
            Material bladeAuraMat = CreateOrUpdateParticleMaterial(
                $"{MaterialsDir}/Mat_StickBladeAura.mat",
                new Color(0.24f, 0.78f, 1.00f, 0.28f),
                null,
                additive: true);
            bladeAuraMat.SetFloat("_Cull", 2f); // Back-face culling for clean smooth plasma tube sheath
            EditorUtility.SetDirty(bladeAuraMat);

            GameObject saberVisual = new GameObject("PrecisionEnergySaber");
            saberVisual.transform.SetParent(root.transform, false);
            if (stickLayer >= 0) saberVisual.layer = stickLayer;

            void AddSaberPart(string partName, PrimitiveType prim, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
            {
                GameObject go = GameObject.CreatePrimitive(prim);
                go.name = partName;
                go.transform.SetParent(saberVisual.transform, false);
                go.transform.localPosition = pos;
                go.transform.localRotation = Quaternion.Euler(euler);
                go.transform.localScale = scale;
                if (stickLayer >= 0) go.layer = stickLayer;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                Renderer r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            // 1) 매트 아노다이징 카본 그립 (-0.055m ~ +0.115m) + 슬림 폼멜 캡
            AddSaberPart("HandleGripBody", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.030f), new Vector3(90f, 0f, 0f), new Vector3(0.030f, 0.085f, 0.030f), handleMat);
            AddSaberPart("PommelCap", PrimitiveType.Sphere, new Vector3(0f, 0f, -0.055f), Vector3.zero, new Vector3(0.030f, 0.030f, 0.026f), titaniumMat);

            // 2) 브러시드 티타늄 정밀 메탈 그립 링 3줄
            float[] ringZs = { -0.025f, 0.028f, 0.080f };
            for (int rIdx = 0; rIdx < ringZs.Length; rIdx++)
            {
                AddSaberPart($"GripRing_{rIdx}", PrimitiveType.Cylinder, new Vector3(0f, 0f, ringZs[rIdx]), new Vector3(90f, 0f, 0f), new Vector3(0.0332f, 0.0045f, 0.0332f), titaniumMat);
            }

            // 3) 슬림 이미터 칼라 & 아이스 시안 발광 코어 링 (+0.115m ~ +0.155m)
            AddSaberPart("EmitterCollarBase", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.130f), new Vector3(90f, 0f, 0f), new Vector3(0.039f, 0.014f, 0.039f), handleMat);
            AddSaberPart("EmitterCollarRim", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.146f), new Vector3(90f, 0f, 0f), new Vector3(0.041f, 0.0035f, 0.041f), titaniumMat);
            AddSaberPart("EmitterLedRing", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.151f), new Vector3(90f, 0f, 0f), new Vector3(0.034f, 0.004f, 0.034f), emitterLedMat);

            // 4) 이중 레이어 발광 에너지 블레이드 (+0.155m ~ +0.750m):
            //    - 내부 순백-아이스 시안 코어 (0.015m 지름)
            //    - 외부 반투명 가산(Additive) 플라즈마 오라 튜브 (0.028m 지름) -> 실제 광선검/에너지 바통 질감!
            AddSaberPart("BladeInnerCore", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.452f), new Vector3(90f, 0f, 0f), new Vector3(0.0155f, 0.298f, 0.0155f), rodMat);
            AddSaberPart("BladeInnerTip", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.750f), Vector3.zero, new Vector3(0.0155f, 0.0155f, 0.020f), rodMat);
            AddSaberPart("BladeOuterAura", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.452f), new Vector3(90f, 0f, 0f), new Vector3(0.0285f, 0.300f, 0.0285f), bladeAuraMat);
            AddSaberPart("BladeOuterTipAura", PrimitiveType.Sphere, new Vector3(0f, 0f, 0.750f), Vector3.zero, new Vector3(0.0285f, 0.0285f, 0.032f), bladeAuraMat);

            GameObject tipTrailHost = new GameObject("RodTipCap");
            tipTrailHost.transform.SetParent(root.transform, false);
            tipTrailHost.transform.localPosition = new Vector3(0f, 0f, 0.750f);

            // 스윙 시 선명하고 매끄럽게 남는 스타라이트 잔상 트레일
            if (trailMat != null && tipTrailHost != null)
            {
                TrailRenderer trail = tipTrailHost.AddComponent<TrailRenderer>();
                trail.time = 0.14f;
                trail.minVertexDistance = 0.010f;
                trail.widthCurve = new AnimationCurve(
                    new Keyframe(0f, 0.034f),
                    new Keyframe(0.35f, 0.020f),
                    new Keyframe(1f, 0.0f));
                Gradient tg = new Gradient();
                tg.SetKeys(
                    new[] { new GradientColorKey(new Color(0.92f, 0.98f, 1.00f), 0f), new GradientColorKey(new Color(0.32f, 0.80f, 1.00f), 1f) },
                    new[] { new GradientAlphaKey(0.68f, 0f), new GradientAlphaKey(0.30f, 0.45f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = tg;
                trail.sharedMaterial = trailMat;
                trail.shadowCastingMode = ShadowCastingMode.Off;
                trail.receiveShadows = false;
                trail.numCornerVertices = 3;
                trail.numCapVertices = 3;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<StickController>();
        }

        /// <summary>
        /// Cartoon FX Remaster Free(CFXR)의 샤프한 HDR 타격 임팩트 프리팹을 VR 오브젝트 풀링 안전 형태로 래핑합니다.
        /// - CFXR_Effect(자동 Destroy 및 VR 카메라 쉐이크 유발) 및 실시간 Light 컴포넌트 완전 제거
        /// - 모든 자식 ParticleSystem을 playOnAwake=false, loop=false로 통일
        /// - 패드 표면에 샤프하게 퍼지는 2중 에너지 링(shockwave.tif) 결합
        /// </summary>
        private static ParticleSystem CreateCosmicCfxrHitVfxPrefab(
            string prefabPath,
            string cfxrSourcePath,
            bool isPerfect,
            Material waveMat,
            Color primaryColor,
            Color highlightColor,
            Material fallbackSparkMat,
            Material fallbackCoreMat,
            Material fallbackAccentMat)
        {
            GameObject cfxrSource = AssetDatabase.LoadAssetAtPath<GameObject>(cfxrSourcePath);
            if (cfxrSource == null)
            {
                Debug.LogWarning($"[VR Rhythm Beat] CFXR 프리팹('{cfxrSourcePath}')을 찾지 못해 기본 4계층 VFX로 폴백합니다.");
                return CreateHitVfxPrefab(prefabPath, isPerfect, fallbackSparkMat, waveMat, fallbackCoreMat, fallbackAccentMat, primaryColor, highlightColor);
            }

            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));

            // 1) Root Layer: 패드 표면에 밀착해 선명하게 퍼지는 2중 에너지 충격파 링 (shockwave.tif)
            ParticleSystem wavePs = root.AddComponent<ParticleSystem>();
            var wm = wavePs.main;
            wm.playOnAwake = false;
            wm.loop = false;
            wm.duration = 0.48f;
            wm.startLifetime = isPerfect ? 0.40f : 0.34f;
            wm.startSpeed = 0f;
            wm.startSize = isPerfect ? 1.05f : 0.88f;
            wm.startColor = new Color(primaryColor.r, primaryColor.g, primaryColor.b, isPerfect ? 0.94f : 0.86f);
            wm.simulationSpace = ParticleSystemSimulationSpace.Local;
            wm.maxParticles = 4;

            var wEmit = wavePs.emission;
            wEmit.enabled = true;
            wEmit.rateOverTime = 0f;
            wEmit.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.00f, 1),
                new ParticleSystem.Burst(0.05f, 1)
            });

            var wShape = wavePs.shape;
            wShape.enabled = false;

            var wSize = wavePs.sizeOverLifetime;
            wSize.enabled = true;
            wSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.22f, 0f, 2.8f),
                new Keyframe(0.50f, 0.88f, 0.7f, 0.7f),
                new Keyframe(1f, 1.15f, 0.2f, 0f)));

            var wCol = wavePs.colorOverLifetime;
            wCol.enabled = true;
            Gradient wg = new Gradient();
            wg.SetKeys(
                new[] { new GradientColorKey(highlightColor, 0f), new GradientColorKey(primaryColor, 0.45f), new GradientColorKey(primaryColor * 0.45f, 1f) },
                new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.65f, 0.45f), new GradientAlphaKey(0f, 1f) });
            wCol.color = wg;

            ParticleSystemRenderer wRend = root.GetComponent<ParticleSystemRenderer>();
            if (wRend != null)
            {
                wRend.renderMode = ParticleSystemRenderMode.Mesh;
                // 수평 링 렌더링을 위해 Local 정렬 빌보드 사용
                wRend.renderMode = ParticleSystemRenderMode.Billboard;
                wRend.alignment = ParticleSystemRenderSpace.Local;
                wRend.sharedMaterial = waveMat;
                wRend.shadowCastingMode = ShadowCastingMode.Off;
                wRend.receiveShadows = false;
            }
            // 루트 링을 패드 평면(수평)으로 눕히기 위해 별도 회전 대신 자식 Shockwave를 두고 루트는 빈 컨테이너 역할로 유지
            // -> 루트 ParticleSystem 자체는 90도 회전하면 자식 CFXR도 같이 눕게 되므로, 루트는 투명 1프레임 트리거로 두고 Shockwave 자식을 90도 회전!
            wEmit.SetBursts(new ParticleSystem.Burst[0]);
            if (wRend != null) wRend.enabled = false;

            GameObject waveChild = new GameObject("HitShockwaveRing");
            waveChild.transform.SetParent(root.transform, false);
            waveChild.transform.localPosition = new Vector3(0f, 0.015f, 0f);
            waveChild.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem cWavePs = waveChild.AddComponent<ParticleSystem>();
            var cwm = cWavePs.main;
            cwm.playOnAwake = false;
            cwm.loop = false;
            cwm.duration = 0.48f;
            cwm.startLifetime = isPerfect ? 0.36f : 0.30f;
            cwm.startSpeed = 0f;
            cwm.startSize = isPerfect ? 0.78f : 0.64f;
            cwm.startColor = new Color(primaryColor.r, primaryColor.g, primaryColor.b, isPerfect ? 0.90f : 0.82f);
            cwm.simulationSpace = ParticleSystemSimulationSpace.Local;
            cwm.maxParticles = 4;
            var cwEmit = cWavePs.emission;
            cwEmit.enabled = true;
            cwEmit.rateOverTime = 0f;
            cwEmit.SetBursts(new[] { new ParticleSystem.Burst(0.00f, 1), new ParticleSystem.Burst(0.05f, 1) });
            var cwShape = cWavePs.shape;
            cwShape.enabled = false;
            var cwSize = cWavePs.sizeOverLifetime;
            cwSize.enabled = true;
            cwSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.22f, 0f, 2.8f),
                new Keyframe(0.50f, 0.88f, 0.7f, 0.7f),
                new Keyframe(1f, 1.15f, 0.2f, 0f)));
            var cwCol = cWavePs.colorOverLifetime;
            cwCol.enabled = true;
            cwCol.color = wg;
            ParticleSystemRenderer cwRend = waveChild.GetComponent<ParticleSystemRenderer>();
            if (cwRend != null)
            {
                cwRend.renderMode = ParticleSystemRenderMode.Billboard;
                cwRend.alignment = ParticleSystemRenderSpace.Local;
                cwRend.sharedMaterial = waveMat;
                cwRend.shadowCastingMode = ShadowCastingMode.Off;
                cwRend.receiveShadows = false;
            }

            // 2) Cartoon FX Remaster 프리팹 인스턴스 장착 (VR 1m 거리 최적화 컴팩트 스케일 — 노트 시인성 100% 보존)
            GameObject cfxrInst = Object.Instantiate(cfxrSource);
            cfxrInst.name = isPerfect ? "CFXR_PerfectBurst" : "CFXR_GoodBurst";
            cfxrInst.transform.SetParent(root.transform, false);
            cfxrInst.transform.localPosition = new Vector3(0f, 0.045f, 0f);
            cfxrInst.transform.localRotation = Quaternion.identity;
            cfxrInst.transform.localScale = Vector3.one * (isPerfect ? 0.31f : 0.25f);

            // VR 풀링 안전화: CFXR_Effect (자동 Destroy & 카메라 쉐이크) + 동적 Light 완전 제거
            foreach (Component comp in cfxrInst.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                string typeName = comp.GetType().Name;
                if (typeName.Contains("CFXR_Effect") || typeName.Contains("CameraShake") || comp is Light)
                {
                    Object.DestroyImmediate(comp);
                }
            }

            foreach (ParticleSystem ps in cfxrInst.GetComponentsInChildren<ParticleSystem>(true))
            {
                var pm = ps.main;
                pm.playOnAwake = false;
                pm.loop = false;
                pm.stopAction = ParticleSystemStopAction.None;
                pm.scalingMode = ParticleSystemScalingMode.Hierarchy;

                // Perfect = 일렉트릭 사파이어 시안 블루 / Good = 에메랄드 민트 그린으로 선명한 별빛 틴팅 통일
                pm.startColor = new ParticleSystem.MinMaxGradient(highlightColor, primaryColor);
                var pCol = ps.colorOverLifetime;
                if (pCol.enabled)
                {
                    Gradient g = new Gradient();
                    GradientAlphaKey[] alphaKeys = pCol.color.gradient != null && pCol.color.gradient.alphaKeys.Length > 0
                        ? pCol.color.gradient.alphaKeys
                        : new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.60f, 0.55f), new GradientAlphaKey(0f, 1f) };
                    g.SetKeys(
                        new[] { new GradientColorKey(highlightColor, 0f), new GradientColorKey(primaryColor, 0.50f), new GradientColorKey(primaryColor * 0.45f, 1f) },
                        alphaKeys);
                    pCol.color = g;
                }

                ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.shadowCastingMode = ShadowCastingMode.Off;
                    psr.receiveShadows = false;
                }
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<ParticleSystem>();
        }

        /// <summary>
        /// Unity ParticlePack 고해상도 텍스처 기반 풍성한 4계층 복합 타격 VFX 프리팹 생성:
        /// 1) HitSparks (RoundSoftParticle.tif)   : 도톰하고 선명한 글로우 빛방울 스트림 (가늘지 않음)
        /// 2) HitShockwaveRing (shockwave.tif)    : 패드 표면 위로 2중 펄스로 풍성하게 퍼지는 에너지 파장 링
        /// 3) HitCoreFlash (RoundSoftParticle)    : 타격 순간 꽉 차게 퍼지는 소프트 코어 발광 헤일로
        /// 4) HitGlowOrbs (DustMote.png)          : 풍성하고 부드럽게 떠오르는 크리스탈 보케 오브
        /// </summary>
        private static ParticleSystem CreateHitVfxPrefab(
            string prefabPath,
            bool isPerfect,
            Material sparkMat,
            Material waveMat,
            Material coreMat,
            Material accentMat,
            Color primaryColor,
            Color highlightColor)
        {
            GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));

            // 1) Root Layer: 날렵하고 샤프하게 튀어 오르는 미세 빛줄기 스파크 (SparkParticle.tif — 카툰 뭉개짐 0%)
            ParticleSystem sparkPs = root.AddComponent<ParticleSystem>();
            var sm = sparkPs.main;
            sm.playOnAwake = false;
            sm.loop = false;
            sm.duration = 0.42f;
            sm.startLifetime = isPerfect ? new ParticleSystem.MinMaxCurve(0.22f, 0.38f) : new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
            sm.startSpeed = isPerfect ? new ParticleSystem.MinMaxCurve(2.4f, 4.8f) : new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
            sm.startSize = isPerfect ? new ParticleSystem.MinMaxCurve(0.036f, 0.068f) : new ParticleSystem.MinMaxCurve(0.030f, 0.056f);
            sm.startColor = new ParticleSystem.MinMaxGradient(highlightColor, primaryColor);
            sm.gravityModifier = 0.35f;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 40;

            var sEmit = sparkPs.emission;
            sEmit.enabled = true;
            sEmit.rateOverTime = 0f;
            sEmit.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(isPerfect ? 26 : 18)) });

            var sShape = sparkPs.shape;
            sShape.enabled = true;
            sShape.shapeType = ParticleSystemShapeType.Hemisphere;
            sShape.radius = 0.08f;
            sShape.rotation = new Vector3(-90f, 0f, 0f);

            var sLimit = sparkPs.limitVelocityOverLifetime;
            sLimit.enabled = true;
            sLimit.limit = 0.85f;
            sLimit.dampen = 0.22f;

            var sSize = sparkPs.sizeOverLifetime;
            sSize.enabled = true;
            sSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1.0f),
                new Keyframe(0.55f, 0.65f),
                new Keyframe(1f, 0f)));

            var sCol = sparkPs.colorOverLifetime;
            sCol.enabled = true;
            Gradient sg = new Gradient();
            sg.SetKeys(
                new[] { new GradientColorKey(highlightColor, 0f), new GradientColorKey(primaryColor, 0.45f), new GradientColorKey(primaryColor * 0.45f, 1f) },
                new[] { new GradientAlphaKey(0.96f, 0f), new GradientAlphaKey(0.76f, 0.48f), new GradientAlphaKey(0f, 1f) });
            sCol.color = sg;

            ParticleSystemRenderer sRend = root.GetComponent<ParticleSystemRenderer>();
            if (sRend != null)
            {
                sRend.renderMode = ParticleSystemRenderMode.Stretch;
                sRend.velocityScale = 0.045f;
                sRend.lengthScale = 2.60f;
                sRend.sharedMaterial = sparkMat;
                sRend.shadowCastingMode = ShadowCastingMode.Off;
                sRend.receiveShadows = false;
            }

            // 2) Child Layer: 패드 표면에 밀착해 깔끔하게 퍼지는 슬림 충격파 링 (shockwave.tif)
            GameObject waveObj = new GameObject("HitShockwaveRing");
            waveObj.transform.SetParent(root.transform, false);
            waveObj.transform.localPosition = new Vector3(0f, 0.010f, 0f);
            waveObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ParticleSystem wavePs = waveObj.AddComponent<ParticleSystem>();
            var wm = wavePs.main;
            wm.playOnAwake = false;
            wm.loop = false;
            wm.duration = 0.38f;
            wm.startLifetime = isPerfect ? 0.30f : 0.26f;
            wm.startSpeed = 0f;
            wm.startSize = isPerfect ? 0.66f : 0.54f;
            wm.startColor = new Color(primaryColor.r, primaryColor.g, primaryColor.b, isPerfect ? 0.88f : 0.78f);
            wm.simulationSpace = ParticleSystemSimulationSpace.Local;
            wm.maxParticles = 4;

            var wEmit = wavePs.emission;
            wEmit.enabled = true;
            wEmit.rateOverTime = 0f;
            wEmit.SetBursts(new[]
            {
                new ParticleSystem.Burst(0.00f, 1),
                new ParticleSystem.Burst(0.045f, 1)
            });

            var wShape = wavePs.shape;
            wShape.enabled = false;

            var wSize = wavePs.sizeOverLifetime;
            wSize.enabled = true;
            wSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.26f, 0f, 2.8f),
                new Keyframe(0.55f, 0.88f, 0.7f, 0.7f),
                new Keyframe(1f, 1.15f, 0.2f, 0f)));

            var wCol = wavePs.colorOverLifetime;
            wCol.enabled = true;
            Gradient wg = new Gradient();
            wg.SetKeys(
                new[] { new GradientColorKey(highlightColor, 0f), new GradientColorKey(primaryColor, 0.45f), new GradientColorKey(primaryColor * 0.5f, 1f) },
                new[] { new GradientAlphaKey(0.90f, 0f), new GradientAlphaKey(0.55f, 0.45f), new GradientAlphaKey(0f, 1f) });
            wCol.color = wg;

            ParticleSystemRenderer wRend = waveObj.GetComponent<ParticleSystemRenderer>();
            if (wRend != null)
            {
                wRend.renderMode = ParticleSystemRenderMode.Billboard;
                wRend.alignment = ParticleSystemRenderSpace.Local;
                wRend.sharedMaterial = waveMat;
                wRend.shadowCastingMode = ShadowCastingMode.Off;
                wRend.receiveShadows = false;
            }

            // 3) Child Layer: 중심부 깔끔한 4각 스타라이트 글린트 플래시 (Twinkle.png — 노트 시야 방해 없음)
            GameObject coreObj = new GameObject("HitCoreFlash");
            coreObj.transform.SetParent(root.transform, false);
            coreObj.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            ParticleSystem corePs = coreObj.AddComponent<ParticleSystem>();
            var cm = corePs.main;
            cm.playOnAwake = false;
            cm.loop = false;
            cm.duration = 0.24f;
            cm.startLifetime = isPerfect ? 0.20f : 0.17f;
            cm.startSpeed = 0f;
            cm.startSize = isPerfect ? 0.42f : 0.34f;
            cm.startColor = new Color(highlightColor.r, highlightColor.g, highlightColor.b, isPerfect ? 0.90f : 0.78f);
            cm.simulationSpace = ParticleSystemSimulationSpace.Local;
            cm.maxParticles = 2;

            var cEmit = corePs.emission;
            cEmit.enabled = true;
            cEmit.rateOverTime = 0f;
            cEmit.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var cShape = corePs.shape;
            cShape.enabled = false;

            var cSize = corePs.sizeOverLifetime;
            cSize.enabled = true;
            cSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.45f),
                new Keyframe(0.30f, 1.0f),
                new Keyframe(1f, 0.15f)));

            var cCol = corePs.colorOverLifetime;
            cCol.enabled = true;
            Gradient cg = new Gradient();
            cg.SetKeys(
                new[] { new GradientColorKey(highlightColor, 0f), new GradientColorKey(primaryColor, 1f) },
                new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.45f, 0.45f), new GradientAlphaKey(0f, 1f) });
            cCol.color = cg;

            ParticleSystemRenderer cRend = coreObj.GetComponent<ParticleSystemRenderer>();
            if (cRend != null)
            {
                cRend.sharedMaterial = coreMat;
                cRend.shadowCastingMode = ShadowCastingMode.Off;
                cRend.receiveShadows = false;
            }

            // 4) Child Layer: 타격 후 은은하게 피어오르는 미세 핀포인트 별가루 (DustMote.png)
            GameObject accentObj = new GameObject(isPerfect ? "HitCrystalOrbs" : "HitSoftOrbs");
            accentObj.transform.SetParent(root.transform, false);
            accentObj.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            ParticleSystem accPs = accentObj.AddComponent<ParticleSystem>();
            var am = accPs.main;
            am.playOnAwake = false;
            am.loop = false;
            am.duration = 0.55f;
            am.startLifetime = isPerfect ? new ParticleSystem.MinMaxCurve(0.28f, 0.48f) : new ParticleSystem.MinMaxCurve(0.24f, 0.40f);
            am.startSpeed = isPerfect ? new ParticleSystem.MinMaxCurve(0.65f, 1.45f) : new ParticleSystem.MinMaxCurve(0.50f, 1.15f);
            am.startSize = isPerfect ? new ParticleSystem.MinMaxCurve(0.035f, 0.068f) : new ParticleSystem.MinMaxCurve(0.030f, 0.056f);
            am.startColor = new ParticleSystem.MinMaxGradient(highlightColor, primaryColor);
            am.simulationSpace = ParticleSystemSimulationSpace.World;
            am.maxParticles = 20;

            var aEmit = accPs.emission;
            aEmit.enabled = true;
            aEmit.rateOverTime = 0f;
            aEmit.SetBursts(new[] { new ParticleSystem.Burst(0.01f, (short)(isPerfect ? 12 : 8)) });

            var aShape = accPs.shape;
            aShape.enabled = true;
            aShape.shapeType = ParticleSystemShapeType.Cone;
            aShape.angle = 52f;
            aShape.radius = 0.16f;
            aShape.rotation = new Vector3(-90f, 0f, 0f);

            var aNoise = accPs.noise;
            aNoise.enabled = true;
            aNoise.strength = 0.35f;
            aNoise.frequency = 1.2f;

            var aSize = accPs.sizeOverLifetime;
            aSize.enabled = true;
            aSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.35f),
                new Keyframe(0.28f, 1.0f),
                new Keyframe(1f, 0f)));

            var aCol = accPs.colorOverLifetime;
            aCol.enabled = true;
            Gradient ag = new Gradient();
            ag.SetKeys(
                new[] { new GradientColorKey(highlightColor, 0f), new GradientColorKey(primaryColor, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(isPerfect ? 0.94f : 0.84f, 0.20f), new GradientAlphaKey(0f, 1f) });
            aCol.color = ag;

            ParticleSystemRenderer aRend = accentObj.GetComponent<ParticleSystemRenderer>();
            if (aRend != null)
            {
                aRend.sharedMaterial = accentMat;
                aRend.shadowCastingMode = ShadowCastingMode.Off;
                aRend.receiveShadows = false;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved.GetComponent<ParticleSystem>();
        }

        private static AudioClip LoadFadeAudioClip()
        {
            if (File.Exists(FadeAudioAssetPath))
            {
                // PlayScheduled 무음 버그의 원인이 되는 preloadAudioData=false를 true로 강제 보정
                AudioImporter importer = AssetImporter.GetAtPath(FadeAudioAssetPath) as AudioImporter;
                if (importer != null)
                {
                    AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                    bool changed = false;
                    if (!settings.preloadAudioData)
                    {
                        settings.preloadAudioData = true;
                        changed = true;
                    }
                    // DecompressOnLoad + ADPCM: Vorbis 스트리밍/시크 무음 버그를 원천 차단하고 100% 즉시 출력 보장
                    if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
                    {
                        settings.loadType = AudioClipLoadType.DecompressOnLoad;
                        changed = true;
                    }
                    if (settings.compressionFormat != AudioCompressionFormat.ADPCM)
                    {
                        settings.compressionFormat = AudioCompressionFormat.ADPCM;
                        changed = true;
                    }
                    if (importer.loadInBackground)
                    {
                        importer.loadInBackground = false;
                        changed = true;
                    }
                    if (changed)
                    {
                        importer.defaultSampleSettings = settings;
                        importer.SaveAndReimport();
                    }
                }
                else
                {
                    AssetDatabase.ImportAsset(FadeAudioAssetPath, ImportAssetOptions.ForceSynchronousImport);
                }

                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(FadeAudioAssetPath);
                if (clip != null) return clip;
            }
            Debug.LogWarning($"[VR Rhythm Beat] '{FadeAudioAssetPath}' 오디오 클립을 찾지 못했습니다.");
            return null;
        }

        private static void CreateCurvedEdgeMesh(Transform laneParent, string objName, string meshPath, CurvedLaneTrack track, float lateralOffset, Material edgeMat)
        {
            // 미니멀 초슬림 광섬유 헤어라인 가이드 (0.0045m)
            Mesh edgeMesh = BuildAndSaveCurvedTubeMesh(meshPath, track, 0.0045f, lateralOffset, 0.006f, 44, 8);
            GameObject edgeObj = new GameObject(objName);
            edgeObj.transform.SetParent(laneParent, false);
            edgeObj.AddComponent<MeshFilter>().sharedMesh = edgeMesh;
            MeshRenderer mr = edgeObj.AddComponent<MeshRenderer>();
            mr.sharedMaterial = edgeMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        /// <summary>
        /// CurvedLaneTrack의 3차 베지어 곡선을 따라 부드러운 둥근 오목 단면(7점 크로스섹션) 3D 레일 메시를 생성합니다.
        /// </summary>
        private static Mesh BuildAndSaveCurvedRibbonMesh(
            string assetPath,
            CurvedLaneTrack track,
            float width,
            float lateralOffset,
            float heightOffset,
            int segments)
        {
            const int profilePts = 7;
            int vertCount = (segments + 1) * profilePts;
            Vector3[] vertices = new Vector3[vertCount];
            Vector2[] uvs = new Vector2[vertCount];
            int[] triangles = new int[segments * (profilePts - 1) * 6];

            float halfW = width * 0.5f;
            float startDist = -0.35f;
            float endDist = track.TrackLength;

            for (int i = 0; i <= segments; i++)
            {
                float frac = i / (float)segments;
                float dist = Mathf.Lerp(startDist, endDist, frac);
                track.EvaluateAtDistance(dist, heightOffset, out Vector3 center, out Quaternion rot);

                Vector3 right = rot * Vector3.right;
                Vector3 up = rot * Vector3.up;

                for (int k = 0; k < profilePts; k++)
                {
                    float u = k / (float)(profilePts - 1); // 0..1
                    float s = (u - 0.5f) * 2f;             // -1..+1
                    // 부드러운 U자 둥근 오목 단면 + 가장자리 둥근 숄더
                    float localX = lateralOffset + s * halfW;
                    float localY = -0.014f * (1f - s * s);
                    if (k == 0 || k == profilePts - 1) localY -= 0.008f;

                    int vi = i * profilePts + k;
                    vertices[vi] = center + right * localX + up * localY;
                    uvs[vi] = new Vector2(u, frac);
                }

                if (i < segments)
                {
                    for (int k = 0; k < profilePts - 1; k++)
                    {
                        int cur = i * profilePts + k;
                        int nextI = (i + 1) * profilePts + k;
                        int ti = (i * (profilePts - 1) + k) * 6;
                        triangles[ti]     = cur;
                        triangles[ti + 1] = nextI;
                        triangles[ti + 2] = cur + 1;
                        triangles[ti + 3] = cur + 1;
                        triangles[ti + 4] = nextI;
                        triangles[ti + 5] = nextI + 1;
                    }
                }
            }

            Mesh mesh = SaveOrUpdateMeshAsset(assetPath, vertices, null, triangles, uvs);
            return mesh;
        }

        private static Mesh BuildAndSaveCurvedTubeMesh(
            string assetPath,
            CurvedLaneTrack track,
            float tubeRadius,
            float lateralOffset,
            float heightOffset,
            int lengthSegments,
            int radialSegments)
        {
            int ringVerts = radialSegments + 1;
            Vector3[] verts = new Vector3[(lengthSegments + 1) * ringVerts];
            int[] tris = new int[lengthSegments * radialSegments * 6];

            float startDist = -0.35f;
            float endDist = track.TrackLength;

            for (int i = 0; i <= lengthSegments; i++)
            {
                float frac = i / (float)lengthSegments;
                float dist = Mathf.Lerp(startDist, endDist, frac);
                track.EvaluateAtDistance(dist, heightOffset, out Vector3 center, out Quaternion rot);

                Vector3 right = rot * Vector3.right;
                Vector3 up = rot * Vector3.up;
                Vector3 ringCenter = center + right * lateralOffset;

                for (int k = 0; k <= radialSegments; k++)
                {
                    float a = (k / (float)radialSegments) * Mathf.PI * 2f;
                    Vector3 radial = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    verts[i * ringVerts + k] = ringCenter + radial * tubeRadius;
                }

                if (i < lengthSegments)
                {
                    for (int k = 0; k < radialSegments; k++)
                    {
                        int cur = i * ringVerts + k;
                        int nextI = (i + 1) * ringVerts + k;
                        int ti = (i * radialSegments + k) * 6;
                        tris[ti]     = cur;
                        tris[ti + 1] = cur + 1;
                        tris[ti + 2] = nextI;
                        tris[ti + 3] = cur + 1;
                        tris[ti + 4] = nextI + 1;
                        tris[ti + 5] = nextI;
                    }
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris);
        }

        /// <summary>
        /// 이음새 없이 중앙 꼭짓점이 깔끔하게 꺾이는 단일 3D 베벨 V자 쉐브론 윙 메시를 생성합니다.
        /// (검은 이음새·중복 박스 겹침 없이 순수 발광 V자 노트 및 V자 홀로그램 타격 크래들에 사용)
        /// </summary>
        private static Mesh BuildAndSaveChevronWingMesh(
            string assetPath,
            float halfSpan,
            float sweepZ,
            float bandDepth,
            float height,
            float bevel)
        {
            const int halfSegs = 8;
            const int stations = halfSegs * 2; // 16 segments -> 17 stations (idx 8 = exact center apex)
            const int profilePts = 6;          // 6-edge beveled hexagonal chord cross-section
            int cols = profilePts + 1;

            float halfD = bandDepth * 0.5f;
            float halfH = height * 0.5f;
            float b = Mathf.Min(bevel, halfD * 0.42f, halfH * 0.85f);

            // 반시계 방향 6점 베벨 단면 (zOffset, yOffset, vCoord)
            (float dz, float dy, float v)[] prof =
            {
                ( halfD,      0f,     0.00f),
                ( halfD - b,  halfH,  0.22f),
                (-halfD + b,  halfH,  0.78f),
                (-halfD,      0f,     1.00f),
                (-halfD + b, -halfH,  0.78f),
                ( halfD - b, -halfH,  0.22f),
                ( halfD,      0f,     0.00f)
            };

            int tubeVertCount = (stations + 1) * cols;
            int capVertCount = (profilePts + 1) * 2; // left cap + right cap
            Vector3[] verts = new Vector3[tubeVertCount + capVertCount];
            Vector2[] uvs = new Vector2[tubeVertCount + capVertCount];

            int tubeTriCount = stations * profilePts * 6;
            int capTriCount = profilePts * 3 * 2;
            int[] tris = new int[tubeTriCount + capTriCount];

            for (int i = 0; i <= stations; i++)
            {
                float s = -1f + (2f * i) / stations; // -1 (left) .. 0 (apex) .. +1 (right)
                float u = (s + 1f) * 0.5f;
                float x = s * halfSpan;
                float zMid = sweepZ * (1f - 2f * Mathf.Abs(s));
                // 끝단으로 갈수록 5%만 살짝 날렵하게 테이퍼
                float tipScale = Mathf.Lerp(1.0f, 0.90f, Mathf.Abs(s));

                for (int k = 0; k < cols; k++)
                {
                    int vi = i * cols + k;
                    verts[vi] = new Vector3(x, prof[k].dy * tipScale, zMid + prof[k].dz * tipScale);
                    uvs[vi] = new Vector2(u, prof[k].v);
                }
            }

            int ti = 0;
            for (int i = 0; i < stations; i++)
            {
                for (int k = 0; k < profilePts; k++)
                {
                    int cur = i * cols + k;
                    int nextI = (i + 1) * cols + k;
                    tris[ti++] = cur;
                    tris[ti++] = nextI;
                    tris[ti++] = cur + 1;
                    tris[ti++] = cur + 1;
                    tris[ti++] = nextI;
                    tris[ti++] = nextI + 1;
                }
            }

            // 좌측 윙팁 캡 (i = 0, normal -X)
            int leftCapStart = tubeVertCount;
            verts[leftCapStart] = new Vector3(-halfSpan, 0f, -sweepZ);
            uvs[leftCapStart] = new Vector2(0f, 0.5f);
            for (int k = 0; k < profilePts; k++)
            {
                verts[leftCapStart + 1 + k] = verts[k];
                uvs[leftCapStart + 1 + k] = uvs[k];
            }
            for (int k = 0; k < profilePts; k++)
            {
                int nextK = (k + 1) % profilePts;
                tris[ti++] = leftCapStart;
                tris[ti++] = leftCapStart + 1 + k;
                tris[ti++] = leftCapStart + 1 + nextK;
            }

            // 우측 윙팁 캡 (i = stations, normal +X)
            int rightCapStart = leftCapStart + profilePts + 1;
            int lastStationBase = stations * cols;
            verts[rightCapStart] = new Vector3(halfSpan, 0f, -sweepZ);
            uvs[rightCapStart] = new Vector2(1f, 0.5f);
            for (int k = 0; k < profilePts; k++)
            {
                verts[rightCapStart + 1 + k] = verts[lastStationBase + k];
                uvs[rightCapStart + 1 + k] = uvs[lastStationBase + k];
            }
            for (int k = 0; k < profilePts; k++)
            {
                int nextK = (k + 1) % profilePts;
                tris[ti++] = rightCapStart;
                tris[ti++] = rightCapStart + 1 + nextK;
                tris[ti++] = rightCapStart + 1 + k;
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris, uvs);
        }

        /// <summary>
        /// 양끝이 45°로 날렵하게 커팅된 8각 사이버 프리즘 바 메시를 생성합니다.
        /// (둥글거나 투박한 사각 블록이 아닌, SF 에너지 프리즘 노트 & 투명 홀로그램 게이트 전용 형상)
        /// </summary>
        private static Mesh BuildAndSaveCyberOctagonBarMesh(
            string assetPath,
            float halfW,
            float halfD,
            float height,
            float chamfer,
            float topBevel)
        {
            float halfH = height * 0.5f;
            float b = Mathf.Min(topBevel, halfW * 0.28f, halfD * 0.35f, halfH * 0.85f);

            // 8각 모서리 각 변을 3분할(총 24세그먼트)하여 각면 베벨 반사와 UV가 깔끔하게 떨어지도록 구성
            const int subdivPerSide = 3;
            const int perimCount = 8 * subdivPerSide;
            int cols = perimCount + 1;

            (float inset, float y, bool collapseCenter)[] profile =
            {
                (0f,        -halfH,             true),
                (b * 0.95f, -halfH,             false),
                (0f,        -halfH + b * 0.65f, false),
                (0f,         halfH - b,         false),
                (b * 0.45f,  halfH - b * 0.35f, false),
                (b * 1.15f,  halfH,             false),
                (0f,         halfH + 0.002f,    true)
            };

            int rows = profile.Length;
            Vector3[] verts = new Vector3[rows * cols];
            Vector2[] uvs = new Vector2[rows * cols];
            int[] tris = new int[(rows - 1) * perimCount * 6];

            for (int j = 0; j < rows; j++)
            {
                var p = profile[j];
                float hw = Mathf.Max(0.004f, halfW - p.inset);
                float hd = Mathf.Max(0.004f, halfD - p.inset);
                float ch = Mathf.Clamp(chamfer - p.inset * 0.45f, 0.003f, Mathf.Min(hw, hd) * 0.88f);

                Vector2[] oct =
                {
                    new Vector2( hw - ch,  hd),
                    new Vector2( hw,       hd - ch),
                    new Vector2( hw,      -hd + ch),
                    new Vector2( hw - ch, -hd),
                    new Vector2(-hw + ch, -hd),
                    new Vector2(-hw,      -hd + ch),
                    new Vector2(-hw,       hd - ch),
                    new Vector2(-hw + ch,  hd)
                };

                for (int i = 0; i <= perimCount; i++)
                {
                    if (p.collapseCenter)
                    {
                        verts[j * cols + i] = new Vector3(0f, p.y, 0f);
                        uvs[j * cols + i] = new Vector2(0.5f, 0.5f);
                        continue;
                    }

                    int idx = i % perimCount;
                    int side = idx / subdivPerSide;
                    float frac = (idx % subdivPerSide) / (float)subdivPerSide;
                    Vector2 pt = Vector2.Lerp(oct[side], oct[(side + 1) % 8], frac);

                    verts[j * cols + i] = new Vector3(pt.x, p.y, pt.y);
                    uvs[j * cols + i] = new Vector2(
                        Mathf.Clamp01(0.5f + pt.x / Mathf.Max(0.001f, halfW * 2f)),
                        Mathf.Clamp01(0.5f + pt.y / Mathf.Max(0.001f, halfD * 2f)));
                }
            }

            int ti = 0;
            for (int j = 0; j < rows - 1; j++)
            {
                for (int i = 0; i < perimCount; i++)
                {
                    int cur = j * cols + i;
                    int up = (j + 1) * cols + i;
                    tris[ti++] = cur;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up + 1;
                    tris[ti++] = up;
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris, uvs);
        }

        /// <summary>
        /// 투명 홀로그램 유리 판정 게이트 외곽을 정밀하게 감싸는 45° 모따기 8각 네온 헤어라인 링 메시를 생성합니다.
        /// </summary>
        private static Mesh BuildAndSaveCyberOctagonRingMesh(
            string assetPath,
            float innerHalfW,
            float innerHalfD,
            float outerHalfW,
            float outerHalfD,
            float chamfer)
        {
            float ich = Mathf.Clamp(chamfer, 0.004f, Mathf.Min(innerHalfW, innerHalfD) * 0.88f);
            float och = Mathf.Clamp(chamfer + (outerHalfW - innerHalfW) * 0.42f, 0.005f, Mathf.Min(outerHalfW, outerHalfD) * 0.88f);

            Vector2[] innerOct =
            {
                new Vector2( innerHalfW - ich,  innerHalfD),
                new Vector2( innerHalfW,        innerHalfD - ich),
                new Vector2( innerHalfW,       -innerHalfD + ich),
                new Vector2( innerHalfW - ich, -innerHalfD),
                new Vector2(-innerHalfW + ich, -innerHalfD),
                new Vector2(-innerHalfW,       -innerHalfD + ich),
                new Vector2(-innerHalfW,        innerHalfD - ich),
                new Vector2(-innerHalfW + ich,  innerHalfD)
            };

            Vector2[] outerOct =
            {
                new Vector2( outerHalfW - och,  outerHalfD),
                new Vector2( outerHalfW,        outerHalfD - och),
                new Vector2( outerHalfW,       -outerHalfD + och),
                new Vector2( outerHalfW - och, -outerHalfD),
                new Vector2(-outerHalfW + och, -outerHalfD),
                new Vector2(-outerHalfW,       -outerHalfD + och),
                new Vector2(-outerHalfW,        outerHalfD - och),
                new Vector2(-outerHalfW + och,  outerHalfD)
            };

            const int perimCount = 8;
            Vector3[] verts = new Vector3[perimCount * 2];
            Vector3[] norms = new Vector3[perimCount * 2];
            int[] tris = new int[perimCount * 6];

            for (int i = 0; i < perimCount; i++)
            {
                verts[i * 2] = new Vector3(innerOct[i].x, 0f, innerOct[i].y);
                verts[i * 2 + 1] = new Vector3(outerOct[i].x, 0f, outerOct[i].y);
                norms[i * 2] = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;

                int next = (i + 1) % perimCount;
                int ti = i * 6;
                tris[ti] = i * 2;
                tris[ti + 1] = i * 2 + 1;
                tris[ti + 2] = next * 2;
                tris[ti + 3] = i * 2 + 1;
                tris[ti + 4] = next * 2 + 1;
                tris[ti + 5] = next * 2;
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, norms, tris);
        }

        /// <summary>
        /// 세련된 모따기 라운드-스퀘어/와이드 리듬 바(Chamfered Rounded-Rectangle Bar) 3D 메시를 생성합니다.
        /// 둥글둥글한 원형/알약 형태가 아닌, 직선 변과 깔끔한 코너 라운드 + 상단 45도 광택 베벨이 살아있는 아케이드 리듬 바/패드 형태입니다.
        /// </summary>
        private static Mesh BuildAndSaveRoundedRectBarMesh(
            string assetPath,
            float halfW,
            float halfD,
            float height,
            float cornerRadius,
            float bevel,
            int cornerSegs)
        {
            float halfH = height * 0.5f;
            float b = Mathf.Min(bevel, halfW * 0.35f, halfD * 0.35f, halfH * 0.75f);

            // 수직 모따기 단면 7단: (inset, y)
            // inset < 0이면 중심점(0, y, 0)으로 수렴
            (float inset, float y, bool collapseCenter)[] profile =
            {
                (0f,       -halfH,             true),
                (b,        -halfH,             false),
                (0f,       -halfH + b * 0.60f, false),
                (0f,        halfH - b,         false),
                (b * 0.36f, halfH - b * 0.32f, false),
                (b * 1.05f, halfH,             false),
                (0f,        halfH + 0.003f,    true)
            };

            int perimCount = cornerSegs * 4;
            int cols = perimCount + 1;
            int rows = profile.Length;

            Vector3[] verts = new Vector3[rows * cols];
            Vector2[] uvs = new Vector2[rows * cols];
            int[] tris = new int[(rows - 1) * perimCount * 6];

            for (int j = 0; j < rows; j++)
            {
                var p = profile[j];
                float hw = Mathf.Max(0.004f, halfW - p.inset);
                float hd = Mathf.Max(0.004f, halfD - p.inset);
                float cr = Mathf.Clamp(cornerRadius - p.inset * 0.65f, 0.004f, Mathf.Min(hw, hd) * 0.92f);
                float cx = Mathf.Max(0f, hw - cr);
                float cz = Mathf.Max(0f, hd - cr);

                for (int i = 0; i <= perimCount; i++)
                {
                    if (p.collapseCenter)
                    {
                        verts[j * cols + i] = new Vector3(0f, p.y, 0f);
                        uvs[j * cols + i] = new Vector2(0.5f, 0.5f);
                        continue;
                    }

                    int idx = i % perimCount;
                    int corner = idx / cornerSegs; // 0:(+X,+Z), 1:(+X,-Z), 2:(-X,-Z), 3:(-X,+Z)
                    int stepInCorner = idx % cornerSegs;
                    float frac = stepInCorner / (float)Mathf.Max(1, cornerSegs - 1);
                    float angle = (corner * 0.5f + frac * 0.5f) * Mathf.PI;

                    float ox = (corner == 0 || corner == 1) ? cx : -cx;
                    float oz = (corner == 0 || corner == 3) ? cz : -cz;

                    float x = ox + Mathf.Sin(angle) * cr;
                    float z = oz + Mathf.Cos(angle) * cr;
                    verts[j * cols + i] = new Vector3(x, p.y, z);
                    uvs[j * cols + i] = new Vector2(
                        Mathf.Clamp01(0.5f + x / Mathf.Max(0.001f, halfW * 2f)),
                        Mathf.Clamp01(0.5f + z / Mathf.Max(0.001f, halfD * 2f)));
                }
            }

            int ti = 0;
            for (int j = 0; j < rows - 1; j++)
            {
                for (int i = 0; i < perimCount; i++)
                {
                    int cur = j * cols + i;
                    int up = (j + 1) * cols + i;
                    tris[ti++] = cur;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up + 1;
                    tris[ti++] = up;
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris, uvs);
        }

        /// <summary>
        /// 타격 패드 외곽을 감싸는 세련된 라운드-스퀘어 네온 글로우 프레임 링 메시를 생성합니다.
        /// </summary>
        private static Mesh BuildAndSaveRoundedRectRingMesh(
            string assetPath,
            float innerHalfW,
            float innerHalfD,
            float outerHalfW,
            float outerHalfD,
            float cornerRadius,
            int cornerSegs)
        {
            int perimCount = cornerSegs * 4;
            Vector3[] verts = new Vector3[perimCount * 2];
            Vector3[] norms = new Vector3[perimCount * 2];
            int[] tris = new int[perimCount * 6];

            float icr = Mathf.Clamp(cornerRadius, 0.005f, Mathf.Min(innerHalfW, innerHalfD) * 0.92f);
            float ocr = Mathf.Clamp(cornerRadius + (outerHalfW - innerHalfW) * 0.8f, 0.006f, Mathf.Min(outerHalfW, outerHalfD) * 0.92f);
            float icx = Mathf.Max(0f, innerHalfW - icr);
            float icz = Mathf.Max(0f, innerHalfD - icr);
            float ocx = Mathf.Max(0f, outerHalfW - ocr);
            float ocz = Mathf.Max(0f, outerHalfD - ocr);

            for (int i = 0; i < perimCount; i++)
            {
                int corner = i / cornerSegs;
                int stepInCorner = i % cornerSegs;
                float frac = stepInCorner / (float)Mathf.Max(1, cornerSegs - 1);
                float angle = (corner * 0.5f + frac * 0.5f) * Mathf.PI;
                float s = Mathf.Sin(angle);
                float c = Mathf.Cos(angle);

                float sx = (corner == 0 || corner == 1) ? 1f : -1f;
                float sz = (corner == 0 || corner == 3) ? 1f : -1f;

                verts[i * 2]     = new Vector3(sx * icx + s * icr, 0f, sz * icz + c * icr);
                verts[i * 2 + 1] = new Vector3(sx * ocx + s * ocr, 0f, sz * ocz + c * ocr);
                norms[i * 2]     = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;

                int next = (i + 1) % perimCount;
                int ti = i * 6;
                tris[ti]     = i * 2;
                tris[ti + 1] = i * 2 + 1;
                tris[ti + 2] = next * 2;
                tris[ti + 3] = i * 2 + 1;
                tris[ti + 4] = next * 2 + 1;
                tris[ti + 5] = next * 2;
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, norms, tris);
        }

        /// <summary>
        /// 모서리가 부드럽게 둥근 슈퍼엘립소이드(Rounded Cushion Pill) 노트 3D 메시를 생성합니다.
        /// </summary>
        private static Mesh BuildAndSaveRoundedPillMesh(string assetPath, float rx, float ry, float rz, int segU, int segV)
        {
            int cols = segU + 1;
            int rows = segV + 1;
            Vector3[] verts = new Vector3[rows * cols];
            int[] tris = new int[segV * segU * 6];

            const float pHoriz = 0.64f;
            const float pVert = 0.72f;

            for (int j = 0; j <= segV; j++)
            {
                float phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, j / (float)segV);
                float cPhi = Mathf.Cos(phi);
                float sPhi = Mathf.Sin(phi);
                float y = ry * Mathf.Sign(sPhi) * Mathf.Pow(Mathf.Abs(sPhi), pVert);
                float rScale = Mathf.Pow(Mathf.Abs(cPhi), pVert);

                for (int i = 0; i <= segU; i++)
                {
                    float theta = (i / (float)segU) * Mathf.PI * 2f;
                    float sT = Mathf.Sin(theta);
                    float cT = Mathf.Cos(theta);
                    float x = rx * rScale * Mathf.Sign(sT) * Mathf.Pow(Mathf.Abs(sT), pHoriz);
                    float z = rz * rScale * Mathf.Sign(cT) * Mathf.Pow(Mathf.Abs(cT), pHoriz);
                    verts[j * cols + i] = new Vector3(x, y, z);
                }
            }

            int ti = 0;
            for (int j = 0; j < segV; j++)
            {
                for (int i = 0; i < segU; i++)
                {
                    int cur = j * cols + i;
                    int up = (j + 1) * cols + i;
                    tris[ti++] = cur;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up + 1;
                    tris[ti++] = up;
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris);
        }

        /// <summary>
        /// 둥글게 모따기된 원형 전자 드럼 패드/베젤(Beveled Rounded Disc) 메시를 생성합니다.
        /// </summary>
        private static Mesh BuildAndSaveBeveledDiscMesh(string assetPath, float radius, float height, float bevel, int segments)
        {
            float halfH = height * 0.5f;
            float b = Mathf.Min(bevel, radius * 0.4f, halfH * 0.85f);
            Vector2[] profile =
            {
                new Vector2(0f, -halfH),
                new Vector2(radius - b, -halfH),
                new Vector2(radius, -halfH + b * 0.65f),
                new Vector2(radius, halfH - b),
                new Vector2(radius - b * 0.35f, halfH - b * 0.35f),
                new Vector2(radius - b * 1.15f, halfH),
                new Vector2(0f, halfH + 0.008f)
            };

            int rows = profile.Length;
            int cols = segments + 1;
            Vector3[] verts = new Vector3[rows * cols];
            int[] tris = new int[(rows - 1) * segments * 6];

            for (int j = 0; j < rows; j++)
            {
                float r = profile[j].x;
                float y = profile[j].y;
                for (int i = 0; i <= segments; i++)
                {
                    float a = (i / (float)segments) * Mathf.PI * 2f;
                    verts[j * cols + i] = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                }
            }

            int ti = 0;
            for (int j = 0; j < rows - 1; j++)
            {
                for (int i = 0; i < segments; i++)
                {
                    int cur = j * cols + i;
                    int up = (j + 1) * cols + i;
                    tris[ti++] = cur;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up + 1;
                    tris[ti++] = up;
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris);
        }

        /// <summary>
        /// 플레이어 몸 앞을 수평 반원형(-62° ~ +62°)으로 감싸며 6개 타격 버튼을 하나로 연결하는 네온 아치 바.
        /// </summary>
        private static void RegisterBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CoreScenePath, true),
                new EditorBuildSettingsScene(GameStageScenePath, true)
            };
        }

        private static GameObject BuildHorizontalCockpitArchBar(Transform parent, Material glowMat)
        {
            GameObject ringRoot = new GameObject("CockpitArchBar");
            ringRoot.transform.SetParent(parent, false);

            // 4개 리셉터 앞쪽을 우아하게 이어주는 초슬림 아이스 시안 판정 아치 라인 (-52° ~ +52°, 0.0048m)
            Mesh barMesh = BuildAndSaveCockpitArcBarMesh($"{MeshesDir}/CockpitSmoothBar.asset", HitButtonRadius - 0.11f, -52f, 52f, 0.0048f, 40);
            ringRoot.AddComponent<MeshFilter>().sharedMesh = barMesh;
            MeshRenderer mr = ringRoot.AddComponent<MeshRenderer>();
            mr.sharedMaterial = glowMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return ringRoot;
        }

        private static Mesh BuildAndSaveInwardSphereMesh(string assetPath, float radius, int segU, int segV)
        {
            int cols = segU + 1;
            int rows = segV + 1;
            Vector3[] verts = new Vector3[rows * cols];
            int[] tris = new int[segV * segU * 6];

            for (int j = 0; j <= segV; j++)
            {
                float phi = Mathf.Lerp(-Mathf.PI * 0.5f, Mathf.PI * 0.5f, j / (float)segV);
                float cPhi = Mathf.Cos(phi);
                float y = Mathf.Sin(phi) * radius;
                for (int i = 0; i <= segU; i++)
                {
                    float theta = (i / (float)segU) * Mathf.PI * 2f;
                    verts[j * cols + i] = new Vector3(Mathf.Sin(theta) * cPhi * radius, y, Mathf.Cos(theta) * cPhi * radius);
                }
            }

            int ti = 0;
            for (int j = 0; j < segV; j++)
            {
                for (int i = 0; i < segU; i++)
                {
                    int cur = j * cols + i;
                    int up = (j + 1) * cols + i;
                    // 내부 원점(플레이어)을 향하는 안쪽 면 와인딩
                    tris[ti++] = cur;
                    tris[ti++] = up;
                    tris[ti++] = cur + 1;
                    tris[ti++] = cur + 1;
                    tris[ti++] = up;
                    tris[ti++] = up + 1;
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris);
        }

        private static GameObject BuildAtmosphericHorizonRings(Material glowMat)
        {
            GameObject ringsRoot = new GameObject("ArenaHorizonRings");
            float[] zPositions = { 8.0f, 13.5f, 19.0f };
            float[] radii = { 3.5f, 4.7f, 5.9f };

            for (int rIdx = 0; rIdx < zPositions.Length; rIdx++)
            {
                Mesh archMesh = BuildAndSaveSmoothArchMesh($"{MeshesDir}/SmoothHaloArch_{rIdx}.asset", radii[rIdx], 0.042f, -80f, 80f, 36);
                GameObject singleRing = new GameObject($"HorizonRing_{rIdx}");
                singleRing.transform.SetParent(ringsRoot.transform, false);
                singleRing.transform.position = new Vector3(0f, 0.35f, zPositions[rIdx]);
                singleRing.AddComponent<MeshFilter>().sharedMesh = archMesh;
                MeshRenderer mr = singleRing.AddComponent<MeshRenderer>();
                mr.sharedMaterial = glowMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            return ringsRoot;
        }

        private static Mesh BuildAndSaveCoastalHillsMesh(string assetPath, float radius, float maxHeight, float minHeight, int segments, float seedPhase)
        {
            int cols = segments + 1;
            Vector3[] verts = new Vector3[cols * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float frac = i / (float)segments;
                float angle = frac * Mathf.PI * 2f;
                float s = Mathf.Sin(angle);
                float c = Mathf.Cos(angle);

                // 정면(+Z, c~1) 바다 만(Bay)은 낮게 열어 수평선 노을과 원형 스펙트럼이 시원하게 드러나도록 설계
                float bayOpen = 1f - 0.72f * Mathf.Pow(Mathf.Max(0f, c), 3.2f);
                float wave =
                    0.50f +
                    0.28f * Mathf.Sin(angle * 3f + seedPhase) +
                    0.16f * Mathf.Sin(angle * 7f - seedPhase * 1.4f) +
                    0.10f * Mathf.Cos(angle * 11f + seedPhase * 0.7f);
                float ridgeY = Mathf.Lerp(minHeight, maxHeight, Mathf.Clamp01(wave)) * bayOpen;

                verts[i] = new Vector3(s * radius, -0.35f, c * radius);
                verts[cols + i] = new Vector3(s * radius, ridgeY, c * radius);
            }

            int ti = 0;
            for (int i = 0; i < segments; i++)
            {
                int cur = i;
                int up = cols + i;
                // 플레이어(내부 원점)를 향하는 안쪽 면 와인딩
                tris[ti++] = cur;
                tris[ti++] = up;
                tris[ti++] = cur + 1;
                tris[ti++] = cur + 1;
                tris[ti++] = up;
                tris[ti++] = up + 1;
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris);
        }

        private static Mesh BuildAndSaveCircleTubeMesh(string assetPath, float radius, float tubeRadius, int ringSegments, int radialSegments)
        {
            int ringCols = radialSegments + 1;
            Vector3[] verts = new Vector3[(ringSegments + 1) * ringCols];
            int[] tris = new int[ringSegments * radialSegments * 6];

            for (int i = 0; i <= ringSegments; i++)
            {
                float a = (i / (float)ringSegments) * Mathf.PI * 2f;
                Vector3 radialOut = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f);
                Vector3 center = radialOut * radius;

                for (int k = 0; k <= radialSegments; k++)
                {
                    float ra = (k / (float)radialSegments) * Mathf.PI * 2f;
                    Vector3 offset = (radialOut * Mathf.Cos(ra) + Vector3.forward * Mathf.Sin(ra)) * tubeRadius;
                    verts[i * ringCols + k] = center + offset;
                }

                if (i < ringSegments)
                {
                    for (int k = 0; k < radialSegments; k++)
                    {
                        int cur = i * ringCols + k;
                        int nextI = (i + 1) * ringCols + k;
                        int ti = (i * radialSegments + k) * 6;
                        tris[ti]     = cur;
                        tris[ti + 1] = cur + 1;
                        tris[ti + 2] = nextI;
                        tris[ti + 3] = cur + 1;
                        tris[ti + 4] = nextI + 1;
                        tris[ti + 5] = nextI;
                    }
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris);
        }

        private static Mesh BuildAndSaveDiscMesh(string assetPath, float radius, int segments)
        {
            Vector3[] verts = new Vector3[segments + 1];
            Vector3[] norms = new Vector3[segments + 1];
            Vector2[] uvs = new Vector2[segments + 1];
            int[] tris = new int[segments * 3];
            verts[0] = Vector3.zero;
            norms[0] = Vector3.up;
            uvs[0] = new Vector2(0.5f, 0.5f);

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float s = Mathf.Sin(a);
                float c = Mathf.Cos(a);
                verts[i + 1] = new Vector3(s * radius, 0f, c * radius);
                norms[i + 1] = Vector3.up;
                uvs[i + 1] = new Vector2(0.5f + s * 0.5f, 0.5f + c * 0.5f);

                int next = (i + 1) % segments;
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = next + 1;
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, norms, tris, uvs);
        }

        private static Mesh BuildAndSaveFlatRingMesh(string assetPath, float innerR, float outerR, int segments)
        {
            Vector3[] verts = new Vector3[segments * 2];
            Vector3[] norms = new Vector3[segments * 2];
            Vector2[] uvs = new Vector2[segments * 2];
            int[] tris = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float frac = i / (float)segments;
                float a = frac * Mathf.PI * 2f;
                float s = Mathf.Sin(a);
                float c = Mathf.Cos(a);
                verts[i * 2] = new Vector3(s * innerR, 0f, c * innerR);
                verts[i * 2 + 1] = new Vector3(s * outerR, 0f, c * outerR);
                norms[i * 2] = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;
                uvs[i * 2] = new Vector2(0f, frac);
                uvs[i * 2 + 1] = new Vector2(1f, frac);

                int next = (i + 1) % segments;
                int ti = i * 6;
                tris[ti] = i * 2;
                tris[ti + 1] = i * 2 + 1;
                tris[ti + 2] = next * 2;
                tris[ti + 3] = i * 2 + 1;
                tris[ti + 4] = next * 2 + 1;
                tris[ti + 5] = next * 2;
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, norms, tris, uvs);
        }

        private static Mesh BuildAndSaveSmoothArchMesh(string assetPath, float radius, float thickness, float startDeg, float endDeg, int segments)
        {
            int vCount = (segments + 1) * 2;
            Vector3[] verts = new Vector3[vCount];
            Vector3[] norms = new Vector3[vCount];
            int[] tris = new int[segments * 6];
            float halfT = thickness * 0.5f;

            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(startDeg, endDeg, i / (float)segments) * Mathf.Deg2Rad;
                float s = Mathf.Sin(a);
                float c = Mathf.Cos(a);
                verts[i * 2] = new Vector3(s * (radius - halfT), c * (radius - halfT), 0f);
                verts[i * 2 + 1] = new Vector3(s * (radius + halfT), c * (radius + halfT), 0f);
                norms[i * 2] = Vector3.back;
                norms[i * 2 + 1] = Vector3.back;

                if (i < segments)
                {
                    int ti = i * 6;
                    int vi = i * 2;
                    tris[ti] = vi;
                    tris[ti + 1] = vi + 1;
                    tris[ti + 2] = vi + 2;
                    tris[ti + 3] = vi + 1;
                    tris[ti + 4] = vi + 3;
                    tris[ti + 5] = vi + 2;
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, norms, tris);
        }

        private static Mesh BuildAndSaveCockpitArcBarMesh(string assetPath, float radius, float startDeg, float endDeg, float tubeRadius, int segments)
        {
            const int radialSegs = 8;
            int ringVerts = radialSegs + 1;
            Vector3[] verts = new Vector3[(segments + 1) * ringVerts];
            int[] tris = new int[segments * radialSegs * 6];

            for (int i = 0; i <= segments; i++)
            {
                float deg = Mathf.Lerp(startDeg, endDeg, i / (float)segments);
                float a = deg * Mathf.Deg2Rad;
                float y = 0.74f + 0.045f * Mathf.Abs(deg / Mathf.Max(1f, Mathf.Abs(endDeg)));
                float s = Mathf.Sin(a);
                float c = Mathf.Cos(a);

                Vector3 center = new Vector3(s * radius, y, c * radius);
                Vector3 radialOut = new Vector3(s, 0f, c);
                Vector3 up = Vector3.up;

                for (int k = 0; k <= radialSegs; k++)
                {
                    float ra = (k / (float)radialSegs) * Mathf.PI * 2f;
                    Vector3 offset = (radialOut * Mathf.Cos(ra) + up * Mathf.Sin(ra)) * tubeRadius;
                    verts[i * ringVerts + k] = center + offset;
                }

                if (i < segments)
                {
                    for (int k = 0; k < radialSegs; k++)
                    {
                        int cur = i * ringVerts + k;
                        int nextI = (i + 1) * ringVerts + k;
                        int ti = (i * radialSegs + k) * 6;
                        tris[ti]     = cur;
                        tris[ti + 1] = cur + 1;
                        tris[ti + 2] = nextI;
                        tris[ti + 3] = cur + 1;
                        tris[ti + 4] = nextI + 1;
                        tris[ti + 5] = nextI;
                    }
                }
            }

            return SaveOrUpdateMeshAsset(assetPath, verts, null, tris);
        }

        private static Mesh SaveOrUpdateMeshAsset(string assetPath, Vector3[] verts, Vector3[] norms, int[] tris, Vector2[] uvs = null)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(assetPath) };
                mesh.vertices = verts;
                if (uvs != null) mesh.uv = uvs;
                mesh.triangles = tris;
                if (norms != null) mesh.normals = norms;
                else mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else
            {
                mesh.Clear();
                mesh.vertices = verts;
                if (uvs != null) mesh.uv = uvs;
                mesh.triangles = tris;
                if (norms != null) mesh.normals = norms;
                else mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
            }
            return mesh;
        }

        private static void BuildVRPauseMenuCanvas(Camera xrCam, RhythmConductor conductor, CockpitHeightCalibrator calibrator, Button hudPauseBtn, CanvasGroup topHudGroup = null, CanvasGroup centerHudGroup = null)
        {
            Canvas pauseCanvas = CreateVRWorldCanvas("VRPauseMenuCanvas", new Vector3(0f, 1.32f, 1.95f), new Vector2(760f, 740f), 0.00168f, xrCam);
            pauseCanvas.overrideSorting = true;
            pauseCanvas.sortingOrder = 40;
            pauseCanvas.gameObject.AddComponent<WorldCanvasCameraBinder>();

            GameObject panelRoot = new GameObject("PausePanelRoot");
            panelRoot.transform.SetParent(pauseCanvas.transform, false);
            RectTransform prt = panelRoot.AddComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;

            CreatePanelBackground(panelRoot.transform, new Color(0.032f, 0.052f, 0.112f, 0.86f));
            CreateTmpText(panelRoot.transform, "PauseTitle", "PAUSED", new Vector2(0, 294), new Vector2(600, 62), 46, UiAccentSky, bold: true);

            Button resumeBtn = CreateVRButton(panelRoot.transform, "ResumeButton", "RESUME", new Vector2(0, 196), new Vector2(440, 70), UiPillPrimary, 30, bold: true);
            Button retryBtn = CreateVRButton(panelRoot.transform, "PauseRetryButton", "RETRY", new Vector2(0, 108), new Vector2(440, 64), UiPillWarm, 26, bold: true);
            Button lobbyBtn = CreateVRButton(panelRoot.transform, "PauseLobbyButton", "LOBBY", new Vector2(0, 24), new Vector2(440, 62), UiPillNeutral, 25, bold: true);
            Button selectBtn = CreateVRButton(panelRoot.transform, "PauseSongSelectButton", "SONG SELECT", new Vector2(0, -56), new Vector2(440, 56), UiPillNeutral, 22, bold: false);
            Button heightBtn = CreateVRButton(panelRoot.transform, "RecalibrateHeightButton", "RECALIBRATE HEIGHT", new Vector2(0, -132), new Vector2(440, 52), UiPillNeutral, 20, bold: false);

            Button offMinus = CreateVRButton(panelRoot.transform, "PauseOffsetMinus", "-10ms", new Vector2(-205, -210), new Vector2(106, 48), UiPillNeutral, 19, bold: false);
            TMP_Text offLabel = CreateTmpText(panelRoot.transform, "PauseOffsetLabel", "SYNC   +0 ms", new Vector2(0, -210), new Vector2(260, 48), 21, UiAccentSky, bold: false);
            Button offPlus = CreateVRButton(panelRoot.transform, "PauseOffsetPlus", "+10ms", new Vector2(205, -210), new Vector2(106, 48), UiPillNeutral, 19, bold: false);

            CreateTmpText(panelRoot.transform, "PauseHint", "|| BUTTON   |   MENU / Y   |   P KEY", new Vector2(0, -296), new Vector2(640, 32), 17, UiTextMuted, bold: false);

            panelRoot.SetActive(false);

            AudioClip pauseClickSfx = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxUiClickPath);
            VRPauseMenuController pauseCtrl = pauseCanvas.gameObject.AddComponent<VRPauseMenuController>();
            pauseCtrl.Configure(conductor, calibrator, panelRoot, resumeBtn, retryBtn, heightBtn, offMinus, offPlus, selectBtn, offLabel, lobbyBtn, hudPauseBtn, pauseClickSfx, topHudGroup, centerHudGroup);
        }

        private static VolumeProfile CreateOrUpdateVolumeProfile()
        {
            if (!Directory.Exists("Assets/Settings")) Directory.CreateDirectory("Assets/Settings");

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.active = true;
            // 눈 피로 최소화를 위한 초저눈부심(Ultra-Gentle) 황혼 보케 Bloom
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(0.36f);
            bloom.scatter.Override(0.56f);
            bloom.highQualityFiltering.Override(false);

            if (!profile.TryGet(out Vignette vignette))
            {
                vignette = profile.Add<Vignette>(true);
            }
            vignette.active = true;
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.58f);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static BeatmapData CreateOrUpdateBeatmap(string assetPath, System.Action<BeatmapData> populator)
        {
            BeatmapData data = AssetDatabase.LoadAssetAtPath<BeatmapData>(assetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<BeatmapData>();
                populator?.Invoke(data);
                AssetDatabase.CreateAsset(data, assetPath);
            }
            else
            {
                populator?.Invoke(data);
                EditorUtility.SetDirty(data);
            }
            return data;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == targetName) return child;
                Transform found = FindDeepChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
