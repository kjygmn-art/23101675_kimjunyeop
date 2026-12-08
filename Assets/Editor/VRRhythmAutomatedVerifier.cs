using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using VRRhythmBeat.Core;
using VRRhythmBeat.Gameplay;
using VRRhythmBeat.Interaction;
using VRRhythmBeat.UI;
using VRRhythmBeat.Visuals;

namespace VRRhythmBeat.EditorTools
{
    /// <summary>
    /// 4레일 인체공학적 아치 + XRGrabInteractable 드럼스틱 + DecompressOnLoad 오디오 +
    /// 2씬 영속/애디티브 구조를 자동 재구축 및 전수 검증하는 테스트 러너.
    /// </summary>
    public static class VRRhythmAutomatedVerifier
    {
        private static readonly string[] RequiredScenes =
        {
            "Assets/Scenes/00_VRCore.unity",
            "Assets/Scenes/01_GameStage.unity"
        };

        private static readonly string[] ObsoleteScenes =
        {
            "Assets/Scenes/01_Lobby.unity",
            "Assets/Scenes/02_SongSelect.unity",
            "Assets/Scenes/03_Game.unity",
            "Assets/Scenes/04_Result.unity"
        };

        public static void RebuildVerifyAndBuildWindowsX64()
        {
            RebuildAndVerifyAll();
            BuildWindowsX64();
        }

        /// <summary>
        /// 씬 재구축 + 자동 검증 후, 실제 00_VRCore + 01_GameStage 애디티브 인게임 장면을
        /// 업그레이드된 타격/배경 파티클 시뮬레이션 상태로 1920x1080 PNG 캡처합니다.
        /// (주의: GPU 렌더링이 필요하므로 -nographics 없이 실행해야 합니다.)
        /// </summary>
        public static void RebuildVerifyAndRenderPreview()
        {
            RebuildAndVerifyAll();
            RenderLobbyVfxPreview();
            RenderGameSceneVfxPreview();
        }

        [MenuItem("VR Rhythm Beat/Capture Lobby Scene VFX Preview (1920x1080)", false, 64)]
        public static void RenderLobbyVfxPreview()
        {
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);

            GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");
            if (xrOrigin != null)
            {
                foreach (MeshRenderer mr in xrOrigin.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.enabled = false;
                }
            }

            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            {
                if (ps.main.loop)
                {
                    ps.Simulate(5.0f, false, true);
                }
            }

            CapturePreviewCamera(
                new Vector3(0f, 1.54f, -0.35f),
                Quaternion.Euler(4.5f, 0f, 0f),
                66f,
                Path.Combine(Directory.GetCurrentDirectory(), "Logs", "Lobby_VFX_Preview.png"));

            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
        }

        [MenuItem("VR Rhythm Beat/Capture Game Scene VFX Preview (1920x1080)", false, 65)]
        public static void RenderGameSceneVfxPreview()
        {
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
            EditorSceneManager.OpenScene(RequiredScenes[1], OpenSceneMode.Additive);

            // 1) 메뉴 및 그랩 전 암전 베일, 미추적 기본 컨트롤러 모델 숨김 -> 깔끔한 플레이 중 1인칭 뷰 구성
            GameObject menuRoot = GameObject.Find("MenuStageRoot");
            if (menuRoot != null) menuRoot.SetActive(false);
            GameObject veil = GameObject.Find("StageFocusVeil");
            if (veil != null) veil.SetActive(false);
            GameObject grabPrompt = GameObject.Find("GrabSticksPromptCanvas");
            if (grabPrompt != null) grabPrompt.SetActive(false);
            GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");
            if (xrOrigin != null)
            {
                foreach (MeshRenderer mr in xrOrigin.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mr.enabled = false;
                }
            }

            // HUD 텍스트를 실제 플레이 중 상태(COMBO 128 / PERFECT / 48,250)로 미리 채움
            SetTmpByName("ComboLabelText", "COMBO");
            SetTmpByName("ComboText", "128");
            TMPro.TMP_Text judgeTxt = FindTmpByName("JudgmentText");
            if (judgeTxt != null)
            {
                judgeTxt.text = "PERFECT";
                judgeTxt.color = new Color(0.32f, 0.74f, 1.00f, 1f);
            }
            SetTmpByName("ScoreText", "48,250");
            SetTmpByName("TimeProgressText", "1:52  /  4:24");
            GameObject progFill = GameObject.Find("ProgressBarFill");
            if (progFill != null)
            {
                Image img = progFill.GetComponent<Image>();
                if (img != null) img.fillAmount = 0.42f;
            }

            // 2) 4레일 위 파란색 단일 노트 & 노란색 동시타 노트 배치
            CurvedLaneTrack[] tracks = UnityEngine.Object.FindObjectsByType<CurvedLaneTrack>(FindObjectsInactive.Include);
            Array.Sort(tracks, (a, b) => string.CompareOrdinal(a.name, b.name));
            GameObject notePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NoteCube.prefab");

            Color singleBlueBase = new Color(0.42f, 0.88f, 1.00f);
            Color singleBlueEmi = new Color(0.32f, 0.82f, 1.00f) * 1.45f;
            Color singleBlueAura = new Color(0.24f, 0.78f, 1.00f, 0.30f);
            Color doubleYellowBase = new Color(1.00f, 0.88f, 0.44f);
            Color doubleYellowEmi = new Color(1.00f, 0.82f, 0.32f) * 1.50f;
            Color doubleYellowAura = new Color(1.00f, 0.80f, 0.32f, 0.32f);

            void PlaceDemoNote(int lane, float dist, bool isDouble)
            {
                if (notePrefab == null || lane < 0 || lane >= tracks.Length) return;
                GameObject n = (GameObject)PrefabUtility.InstantiatePrefab(notePrefab);
                tracks[lane].EvaluateAtDistance(dist, 0.068f, out Vector3 pos, out Quaternion rot);
                n.transform.SetPositionAndRotation(pos, rot);
                Transform core = n.transform.Find("NoteCoreBar");
                Renderer r = core != null ? core.GetComponent<Renderer>() : n.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    var mpb = new MaterialPropertyBlock();
                    mpb.SetColor("_BaseColor", isDouble ? doubleYellowBase : singleBlueBase);
                    mpb.SetColor("_EmissionColor", isDouble ? doubleYellowEmi : singleBlueEmi);
                    r.SetPropertyBlock(mpb);
                }
                Transform aura = n.transform.Find("NoteAuraShell");
                Renderer ar = aura != null ? aura.GetComponent<Renderer>() : null;
                if (ar != null)
                {
                    var ampb = new MaterialPropertyBlock();
                    ampb.SetColor("_BaseColor", isDouble ? doubleYellowAura : singleBlueAura);
                    ar.SetPropertyBlock(ampb);
                }
            }

            PlaceDemoNote(0, 1.55f, false);
            PlaceDemoNote(3, 2.45f, false);
            PlaceDemoNote(1, 3.60f, true);
            PlaceDemoNote(2, 3.60f, true);
            PlaceDemoNote(0, 6.20f, true);
            PlaceDemoNote(3, 6.20f, true);
            PlaceDemoNote(1, 9.20f, false);

            // 3) 드럼스틱 2개를 타격 직후 자연스러운 포즈로 배치
            GameObject leftStick = GameObject.Find("LeftVRStick");
            GameObject rightStick = GameObject.Find("RightVRStick");
            GameObject dockM0 = GameObject.Find("LeftStickDock");
            GameObject dockM1 = GameObject.Find("RightStickDock");
            if (dockM0 != null) dockM0.SetActive(false);
            if (dockM1 != null) dockM1.SetActive(false);

            if (leftStick != null)
            {
                leftStick.transform.position = new Vector3(-0.34f, 1.05f, 0.24f);
                leftStick.transform.rotation = Quaternion.Euler(14f, 5f, 0f);
            }
            if (rightStick != null)
            {
                rightStick.transform.position = new Vector3(0.34f, 1.05f, 0.24f);
                rightStick.transform.rotation = Quaternion.Euler(14f, -5f, 0f);
            }

            // 4) 4개 타격 패드 발광 상태 동기화 (외곽 0,3 = 따뜻한 오렌지, 중앙 1 = Perfect 파랑, 중앙 2 = Good 초록)
            GameObject pad0 = GameObject.Find("HitPad_0");
            GameObject pad1 = GameObject.Find("HitPad_1");
            GameObject pad2 = GameObject.Find("HitPad_2");
            GameObject pad3 = GameObject.Find("HitPad_3");

            void SetPadPreviewColor(GameObject padObj, Color baseCol, Color emiCol)
            {
                if (padObj == null) return;
                Renderer pr = padObj.transform.Find("ButtonVisual_Orange")?.GetComponent<Renderer>();
                if (pr == null) return;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", baseCol);
                mpb.SetColor("_EmissionColor", emiCol);
                pr.SetPropertyBlock(mpb);
            }

            // 외곽 0,3 = 투명 스모크 글래스 홀로그램 게이트(기본 상태), 중앙 1 = Perfect 파랑 점등, 중앙 2 = Good 민트 점등
            SetPadPreviewColor(pad0, new Color(0.88f, 0.95f, 1.00f, 0.82f), new Color(0.42f, 0.82f, 1.00f) * 0.58f);
            SetPadPreviewColor(pad3, new Color(0.88f, 0.95f, 1.00f, 0.82f), new Color(0.42f, 0.82f, 1.00f) * 0.58f);
            SetPadPreviewColor(pad1, new Color(0.36f, 0.82f, 1.00f, 0.92f), new Color(0.28f, 0.82f, 1.00f) * 1.55f);
            SetPadPreviewColor(pad2, new Color(0.28f, 0.94f, 0.64f, 0.88f), new Color(0.24f, 0.94f, 0.60f) * 1.40f);

            // 업그레이드된 Cartoon FX Remaster + 충격파 링 타격 VFX (파란 Perfect + 초록 Good) + 수직 빛기둥 시뮬레이션
            GameObject perfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HitVfxPerfect.prefab");
            GameObject goodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HitVfxGood.prefab");

            void SpawnPreviewLightPillar(GameObject padObj, Color pillarColor, float height)
            {
                if (padObj == null) return;
                // 런타임 VfxPooler와 동일한 상단 투명 페이드 수직 빛기둥 메시 & 그라데이션 텍스처
                const int segs = 20;
                const float bottomR = 0.115f;
                const float topR = 0.065f;
                Vector3[] verts = new Vector3[(segs + 1) * 2];
                Vector2[] uvs = new Vector2[(segs + 1) * 2];
                int[] tris = new int[segs * 6];
                for (int i = 0; i <= segs; i++)
                {
                    float frac = i / (float)segs;
                    float a = frac * Mathf.PI * 2f;
                    float s = Mathf.Sin(a);
                    float c = Mathf.Cos(a);
                    verts[i * 2] = new Vector3(s * bottomR, 0f, c * bottomR);
                    verts[i * 2 + 1] = new Vector3(s * topR, height, c * topR);
                    uvs[i * 2] = new Vector2(frac, 0f);
                    uvs[i * 2 + 1] = new Vector2(frac, 1f);
                    if (i < segs)
                    {
                        int ti = i * 6;
                        int b0 = i * 2, t0 = i * 2 + 1, b1 = (i + 1) * 2, t1 = (i + 1) * 2 + 1;
                        tris[ti] = b0; tris[ti + 1] = t0; tris[ti + 2] = b1;
                        tris[ti + 3] = t0; tris[ti + 4] = t1; tris[ti + 5] = b1;
                    }
                }
                Mesh beamMesh = new Mesh();
                beamMesh.vertices = verts;
                beamMesh.uv = uvs;
                beamMesh.triangles = tris;
                beamMesh.RecalculateNormals();

                Texture2D gradTex = new Texture2D(4, 128, TextureFormat.RGBA32, false);
                gradTex.wrapMode = TextureWrapMode.Clamp;
                Color[] px = new Color[4 * 128];
                for (int y = 0; y < 128; y++)
                {
                    float v = y / 127f;
                    float bottomIn = Mathf.SmoothStep(0f, 0.08f, v);
                    float topOut = Mathf.Pow(1f - v, 2.4f);
                    float aVal = bottomIn * topOut;
                    for (int x = 0; x < 4; x++) px[y * 4 + x] = new Color(1f, 1f, 1f, aVal);
                }
                gradTex.SetPixels(px);
                gradTex.Apply();

                GameObject pillar = new GameObject("PreviewHitLightPillar");
                pillar.transform.position = padObj.transform.position + Vector3.up * 0.01f;
                pillar.transform.rotation = Quaternion.identity;
                pillar.AddComponent<MeshFilter>().sharedMesh = beamMesh;

                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Unlit/Transparent");
                Material pMat = new Material(shader);
                pMat.SetFloat("_Surface", 1f);
                pMat.SetFloat("_Blend", 2f);
                pMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                pMat.SetFloat("_DstBlend", (float)BlendMode.One);
                pMat.SetFloat("_ZWrite", 0f);
                pMat.SetFloat("_Cull", 0f);
                pMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                pMat.EnableKeyword("_BLENDMODE_ADD");
                pMat.SetTexture("_BaseMap", gradTex);
                pMat.SetTexture("_MainTex", gradTex);
                pMat.renderQueue = 3080;
                pMat.SetColor("_BaseColor", pillarColor);

                MeshRenderer mr = pillar.AddComponent<MeshRenderer>();
                mr.sharedMaterial = pMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            if (perfPrefab != null && pad1 != null)
            {
                GameObject fx1 = (GameObject)PrefabUtility.InstantiatePrefab(perfPrefab);
                fx1.transform.SetPositionAndRotation(pad1.transform.position + Vector3.up * 0.02f, pad1.transform.rotation);
                foreach (ParticleSystem ps in fx1.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Simulate(0.10f, false, true);
                }
                SpawnPreviewLightPillar(pad1, new Color(0.28f, 0.84f, 1.00f, 0.34f), 1.35f);
            }

            if (goodPrefab != null && pad2 != null)
            {
                GameObject fx2 = (GameObject)PrefabUtility.InstantiatePrefab(goodPrefab);
                fx2.transform.SetPositionAndRotation(pad2.transform.position + Vector3.up * 0.02f, pad2.transform.rotation);
                foreach (ParticleSystem ps in fx2.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Simulate(0.11f, false, true);
                }
                SpawnPreviewLightPillar(pad2, new Color(0.24f, 0.94f, 0.64f, 0.28f), 1.05f);
            }

            // 5) 콤보 128 피버 상태의 좌우 상승 보케 파티클도 함께 시뮬레이션
            foreach (string feverName in new[] { "FeverStageSparks_Left", "FeverStageSparks_Right" })
            {
                GameObject fgo = GameObject.Find(feverName);
                ParticleSystem fps = fgo != null ? fgo.GetComponent<ParticleSystem>() : null;
                if (fps != null)
                {
                    var em = fps.emission;
                    em.rateOverTime = 11f;
                    var fm = fps.main;
                    fm.startColor = new Color(1.00f, 0.88f, 0.52f, 0.62f);
                    fps.Simulate(3.2f, false, true);
                }
            }

            // 6) 배경 보케·별빛·스펙트럼·해무·유성·스테이지 흐름 파티클 전부 시뮬레이션
            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            {
                if (ps.main.loop && !ps.name.StartsWith("FeverStageSparks"))
                {
                    ps.Simulate(4.8f, false, true);
                }
            }

            CapturePreviewCamera(
                new Vector3(0f, 1.56f, -0.32f),
                Quaternion.Euler(14.5f, 0f, 0f),
                68f,
                Path.Combine(Directory.GetCurrentDirectory(), "Logs", "GameScene_VFX_Preview.png"));

            // 원본 씬은 저장하지 않고 깨끗하게 복원
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
        }

        [MenuItem("VR Rhythm Beat/Capture Full 6-Screen QA Audit (1920x1080)", false, 67)]
        public static void RenderFullQAAuditScreens()
        {
            string logsDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");

            // --- 1) 00_VRCore 씬 기반 메뉴 3종 (Lobby / SongSelect / Result) + 하단 정체불명 흰 점 원인 탐지 ---
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
            HideXRRigControllers();
            SimulateLoopingParticles(5.0f);

            // 중앙 하단(x~0, z>0)에 있는 소형 구체/메시 전부 로깅 (흰 점 정체 확인)
            var strayReport = new StringBuilder();
            strayReport.AppendLine("=== Stray Center Object Diagnostic (00_VRCore) ===");
            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
            {
                if (!r.enabled) continue;
                Vector3 p = r.bounds.center;
                Vector3 sz = r.bounds.size;
                if (Mathf.Abs(p.x) < 0.45f && p.z > 0.1f && p.z < 10f && sz.magnitude < 0.6f)
                {
                    strayReport.AppendLine($"  {r.gameObject.name} (parent={r.transform.parent?.name}) pos={p} size={sz} mat={r.sharedMaterial?.name}");
                }
            }
            File.WriteAllText(Path.Combine(logsDir, "QA_StrayObjects.txt"), strayReport.ToString(), Encoding.UTF8);

            // Screen 1: Lobby
            SetMenuCanvasActive("LobbyCanvas", true);
            SetMenuCanvasActive("SongSelectCanvas", false);
            SetMenuCanvasActive("ResultCanvas", false);
            CapturePreviewCamera(new Vector3(0f, 1.54f, -0.35f), Quaternion.Euler(4.5f, 0f, 0f), 66f, Path.Combine(logsDir, "QA_01_Lobby.png"));

            // Screen 2: Song Select
            SetMenuCanvasActive("LobbyCanvas", false);
            SetMenuCanvasActive("SongSelectCanvas", true);
            SetMenuCanvasActive("ResultCanvas", false);
            CapturePreviewCamera(new Vector3(0f, 1.54f, -0.35f), Quaternion.Euler(4.5f, 0f, 0f), 66f, Path.Combine(logsDir, "QA_02_SongSelect.png"));

            // Screen 6: Result
            SetMenuCanvasActive("LobbyCanvas", false);
            SetMenuCanvasActive("SongSelectCanvas", false);
            SetMenuCanvasActive("ResultCanvas", true);
            SetTmpByName("GradeText", "S+");
            SetTmpByName("FinalScoreText", "FINAL SCORE   84,650   <color=#F2D479>NEW RECORD!</color>");
            SetTmpByName("AccuracyText", "ACCURACY  98.4%     |     MAX COMBO  312");
            SetTmpByName("BreakdownText", "PERFECT  794      |      GOOD  28      |      MISS  7");
            CapturePreviewCamera(new Vector3(0f, 1.54f, -0.35f), Quaternion.Euler(4.5f, 0f, 0f), 66f, Path.Combine(logsDir, "QA_06_Result.png"));

            // --- 2) 00_VRCore + 01_GameStage 애디티브 기반 (Grab Intro / Pause Menu) ---
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
            EditorSceneManager.OpenScene(RequiredScenes[1], OpenSceneMode.Additive);
            HideXRRigControllers();
            GameObject menuRoot = GameObject.Find("MenuStageRoot");
            if (menuRoot != null) menuRoot.SetActive(false);

            // Screen 3: Grab Intro (암전 베일 + 눈높이 에너지 세이버 도크 + GRAB BOTH STICKS 프롬프트)
            GameObject stageVis = GameObject.Find("StageVisualsRoot");
            if (stageVis != null) stageVis.SetActive(false);
            GameObject centerHud = GameObject.Find("CenterFocusHUD");
            if (centerHud != null) centerHud.SetActive(false);
            GameObject topBar = GameObject.Find("TopMinimalBar");
            if (topBar != null) topBar.SetActive(false);
            GameObject veil = GameObject.Find("StageFocusVeil");
            if (veil != null) veil.SetActive(true);
            GameObject grabPrompt = GameObject.Find("GrabSticksPromptCanvas");
            if (grabPrompt != null) grabPrompt.SetActive(true);
            CapturePreviewCamera(new Vector3(0f, 1.56f, 0.0f), Quaternion.Euler(4.0f, 0f, 0f), 68f, Path.Combine(logsDir, "QA_03_GrabIntro.png"));

            // Screen 5: Pause Menu Overlay (인게임 중 일시정지 팝업 — 런타임 Pause()와 동일하게 상단/중앙 HUD 자동 숨김)
            if (stageVis != null) stageVis.SetActive(true);
            if (centerHud != null) centerHud.SetActive(false);
            if (topBar != null) topBar.SetActive(false);
            if (veil != null) veil.SetActive(false);
            if (grabPrompt != null) grabPrompt.SetActive(false);
            VRPauseMenuController pauseCtrl = UnityEngine.Object.FindAnyObjectByType<VRPauseMenuController>(FindObjectsInactive.Include);
            if (pauseCtrl != null)
            {
                Transform pr = pauseCtrl.transform.Find("PausePanelRoot");
                if (pr != null) pr.gameObject.SetActive(true);
            }
            SimulateLoopingParticles(4.8f);
            CapturePreviewCamera(new Vector3(0f, 1.56f, -0.32f), Quaternion.Euler(10.0f, 0f, 0f), 68f, Path.Combine(logsDir, "QA_05_PauseMenu.png"));

            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
        }

        private static void HideXRRigControllers()
        {
            GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");
            if (xrOrigin == null) return;
            foreach (MeshRenderer mr in xrOrigin.GetComponentsInChildren<MeshRenderer>(true)) mr.enabled = false;
        }

        private static void SimulateLoopingParticles(float seconds)
        {
            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            {
                if (ps.main.loop) ps.Simulate(seconds, false, true);
            }
        }

        private static void SetMenuCanvasActive(string canvasName, bool active)
        {
            foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (c.gameObject.name == canvasName)
                {
                    c.gameObject.SetActive(active);
                    CanvasGroup cg = c.GetComponent<CanvasGroup>();
                    if (cg != null) cg.alpha = active ? 1f : 0f;
                }
            }
        }

        [MenuItem("VR Rhythm Beat/Capture 3 Note+Gate Style Concept Previews (1920x1080)", false, 66)]
        public static void RenderThreeNoteAndGateStylePreviews()
        {
            string logsDir = Path.Combine(Directory.GetCurrentDirectory(), "Logs");
            RenderStyleConceptVariant(1, Path.Combine(logsDir, "StylePreview_1_BlocksPortals.png"));
            RenderStyleConceptVariant(2, Path.Combine(logsDir, "StylePreview_2_CrystalsRings.png"));
            RenderStyleConceptVariant(3, Path.Combine(logsDir, "StylePreview_3_ChevronsCradles.png"));
        }

        private static void RenderStyleConceptVariant(int styleIndex, string outPath)
        {
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
            EditorSceneManager.OpenScene(RequiredScenes[1], OpenSceneMode.Additive);

            GameObject menuRoot = GameObject.Find("MenuStageRoot");
            if (menuRoot != null) menuRoot.SetActive(false);
            GameObject veil = GameObject.Find("StageFocusVeil");
            if (veil != null) veil.SetActive(false);
            GameObject grabPrompt = GameObject.Find("GrabSticksPromptCanvas");
            if (grabPrompt != null) grabPrompt.SetActive(false);
            GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");
            if (xrOrigin != null)
            {
                foreach (MeshRenderer mr in xrOrigin.GetComponentsInChildren<MeshRenderer>(true)) mr.enabled = false;
            }

            SetTmpByName("ComboLabelText", "COMBO");
            SetTmpByName("ComboText", "128");
            TMPro.TMP_Text judgeTxt = FindTmpByName("JudgmentText");
            if (judgeTxt != null)
            {
                judgeTxt.text = "PERFECT";
                judgeTxt.color = new Color(0.32f, 0.78f, 1.00f, 1f);
            }
            SetTmpByName("ScoreText", "48,250");
            SetTmpByName("TimeProgressText", "1:52  /  4:24");
            GameObject progFill = GameObject.Find("ProgressBarFill");
            if (progFill != null)
            {
                Image img = progFill.GetComponent<Image>();
                if (img != null) img.fillAmount = 0.42f;
            }

            // 드럼스틱 배치
            GameObject leftStick = GameObject.Find("LeftVRStick");
            GameObject rightStick = GameObject.Find("RightVRStick");
            GameObject dockM0 = GameObject.Find("LeftStickDock");
            GameObject dockM1 = GameObject.Find("RightStickDock");
            if (dockM0 != null) dockM0.SetActive(false);
            if (dockM1 != null) dockM1.SetActive(false);
            if (leftStick != null)
            {
                leftStick.transform.position = new Vector3(-0.34f, 1.05f, 0.24f);
                leftStick.transform.rotation = Quaternion.Euler(14f, 5f, 0f);
            }
            if (rightStick != null)
            {
                rightStick.transform.position = new Vector3(0.34f, 1.05f, 0.24f);
                rightStick.transform.rotation = Quaternion.Euler(14f, -5f, 0f);
            }

            // 공용 프리뷰 머티리얼 생성 (URP Lit + URP Transparent/Additive)
            Material carbonMat = MakePreviewLitMat(new Color(0.06f, 0.08f, 0.13f), Color.black, 0.58f, 0.80f);
            Material titaniumMat = MakePreviewLitMat(new Color(0.46f, 0.54f, 0.68f), Color.black, 0.85f, 0.90f);
            Material cyanCoreMat = MakePreviewLitMat(new Color(0.42f, 0.88f, 1.00f), new Color(0.28f, 0.82f, 1.00f) * 1.65f, 0.65f, 0.20f);
            Material goldCoreMat = MakePreviewLitMat(new Color(1.00f, 0.88f, 0.44f), new Color(1.00f, 0.80f, 0.28f) * 1.65f, 0.65f, 0.20f);
            Material mintCoreMat = MakePreviewLitMat(new Color(0.28f, 0.95f, 0.66f), new Color(0.22f, 0.94f, 0.60f) * 1.55f, 0.65f, 0.20f);
            Material whiteGlowMat = MakePreviewLitMat(Color.white, new Color(0.86f, 0.96f, 1.00f) * 1.80f, 0.30f, 0.05f);
            Material cyanFieldMat = MakePreviewAdditiveMat(new Color(0.24f, 0.80f, 1.00f, 0.24f));
            Material cyanHitFieldMat = MakePreviewAdditiveMat(new Color(0.28f, 0.84f, 1.00f, 0.42f));
            Material mintHitFieldMat = MakePreviewAdditiveMat(new Color(0.24f, 0.94f, 0.64f, 0.40f));
            Material goldAuraMat = MakePreviewAdditiveMat(new Color(1.00f, 0.82f, 0.34f, 0.26f));

            Mesh octaMesh = BuildPreviewOctahedronMesh();
            Mesh ringMeshOuter = BuildPreviewRingMesh(0.162f, 0.172f, 48);
            Mesh ringMeshInner = BuildPreviewRingMesh(0.104f, 0.112f, 48);
            Mesh discMesh = BuildPreviewDiscMesh(0.160f, 40);
            Mesh orbitRingMesh = BuildPreviewRingMesh(0.095f, 0.104f, 36);

            // 기존 HitPad 비주얼을 숨기고 선택된 시안(1/2/3)의 3D 타격지점으로 교체
            GameObject[] pads = { GameObject.Find("HitPad_0"), GameObject.Find("HitPad_1"), GameObject.Find("HitPad_2"), GameObject.Find("HitPad_3") };
            for (int i = 0; i < pads.Length; i++)
            {
                if (pads[i] == null) continue;
                foreach (Renderer r in pads[i].GetComponentsInChildren<Renderer>(true)) r.enabled = false;

                bool isPerfHit = (i == 1);
                bool isGoodHit = (i == 2);
                Material accentMat = isGoodHit ? mintCoreMat : cyanCoreMat;
                Material fieldMat = isPerfHit ? cyanHitFieldMat : (isGoodHit ? mintHitFieldMat : cyanFieldMat);

                GameObject customPad = new GameObject($"Style{styleIndex}_HitGate_{i}");
                customPad.transform.SetParent(pads[i].transform, false);
                customPad.transform.localPosition = Vector3.zero;
                customPad.transform.localRotation = Quaternion.identity;

                if (styleIndex == 1)
                {
                    // 시안 1: 세로형 오픈 레이저 포털 게이트 (┌───┐)
                    float halfSpan = 0.184f;
                    float gateH = 0.215f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(s * halfSpan, gateH * 0.5f, 0f), Vector3.zero, new Vector3(0.022f, gateH, 0.036f), carbonMat);
                        AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(s * halfSpan, gateH + 0.008f, 0f), Vector3.zero, new Vector3(0.028f, 0.014f, 0.042f), titaniumMat);
                        AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(s * (halfSpan - 0.012f), gateH * 0.5f, 0f), Vector3.zero, new Vector3(0.006f, gateH * 0.88f, 0.010f), accentMat);
                    }
                    // 상단 수평 레이저 아치바 & 하단 판정선 레이저 빔
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(0f, gateH, 0f), Vector3.zero, new Vector3(halfSpan * 2f - 0.01f, 0.009f, 0.009f), accentMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(0f, 0.004f, 0f), Vector3.zero, new Vector3(halfSpan * 2f - 0.01f, 0.006f, 0.010f), whiteGlowMat);
                    // 포털 내부 반투명 에너지 커튼
                    AddPreviewPrim(customPad.transform, PrimitiveType.Quad, new Vector3(0f, gateH * 0.5f, 0f), Vector3.zero, new Vector3(halfSpan * 2f - 0.024f, gateH - 0.012f, 1f), fieldMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Quad, new Vector3(0f, gateH * 0.5f, 0f), new Vector3(0f, 180f, 0f), new Vector3(halfSpan * 2f - 0.024f, gateH - 0.012f, 1f), fieldMat);
                }
                else if (styleIndex == 2)
                {
                    // 시안 2: 이중 원형 홀로그램 조준 링 + 4방향 크로스헤어 + 중앙 에너지 디스크 (사각 틀 제로!)
                    AddPreviewMesh(customPad.transform, ringMeshOuter, new Vector3(0f, 0.018f, 0f), Vector3.zero, Vector3.one, accentMat);
                    AddPreviewMesh(customPad.transform, ringMeshInner, new Vector3(0f, 0.028f, 0f), Vector3.zero, Vector3.one, whiteGlowMat);
                    AddPreviewMesh(customPad.transform, discMesh, new Vector3(0f, 0.012f, 0f), Vector3.zero, Vector3.one, fieldMat);
                    // 4방향 정밀 조준 틱
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(-0.140f, 0.026f, 0f), Vector3.zero, new Vector3(0.052f, 0.004f, 0.008f), accentMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3( 0.140f, 0.026f, 0f), Vector3.zero, new Vector3(0.052f, 0.004f, 0.008f), accentMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(0f, 0.026f, -0.140f), Vector3.zero, new Vector3(0.008f, 0.004f, 0.052f), accentMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(0f, 0.026f,  0.140f), Vector3.zero, new Vector3(0.008f, 0.004f, 0.052f), accentMat);
                    // 중앙 미세 다이아몬드 코어
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(0f, 0.028f, 0f), new Vector3(0f, 45f, 0f), new Vector3(0.024f, 0.005f, 0.024f), whiteGlowMat);
                }
                else
                {
                    // 시안 3: SF V자 쉐브론 레이저 크래들 (>>> 화살표 노트가 딱 도킹되는 V형 게이트)
                    float wingLen = 0.215f;
                    float angle = 32f;
                    // 외곽 V 레일
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(-0.090f, 0.014f, 0.032f), new Vector3(0f, -angle, 0f), new Vector3(wingLen, 0.007f, 0.012f), accentMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3( 0.090f, 0.014f, 0.032f), new Vector3(0f,  angle, 0f), new Vector3(wingLen, 0.007f, 0.012f), accentMat);
                    // 내곽 이중 V 레일
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(-0.078f, 0.012f, -0.022f), new Vector3(0f, -angle, 0f), new Vector3(wingLen * 0.85f, 0.005f, 0.008f), whiteGlowMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3( 0.078f, 0.012f, -0.022f), new Vector3(0f,  angle, 0f), new Vector3(wingLen * 0.85f, 0.005f, 0.008f), whiteGlowMat);
                    // 3개 티타늄 레이저 핀 (좌·우 윙팁 + 전방 꼭짓점)
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cylinder, new Vector3(-0.180f, 0.022f,  0.088f), Vector3.zero, new Vector3(0.018f, 0.022f, 0.018f), titaniumMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cylinder, new Vector3( 0.180f, 0.022f,  0.088f), Vector3.zero, new Vector3(0.018f, 0.022f, 0.018f), titaniumMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cylinder, new Vector3( 0.000f, 0.020f, -0.062f), Vector3.zero, new Vector3(0.022f, 0.018f, 0.022f), carbonMat);
                    // V자 내부 반투명 글로우 윙 필드
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3(-0.084f, 0.008f, 0.008f), new Vector3(0f, -angle, 0f), new Vector3(wingLen * 0.92f, 0.003f, 0.056f), fieldMat);
                    AddPreviewPrim(customPad.transform, PrimitiveType.Cube, new Vector3( 0.084f, 0.008f, 0.008f), new Vector3(0f,  angle, 0f), new Vector3(wingLen * 0.92f, 0.003f, 0.056f), fieldMat);
                }
            }

            // 4레일 위에 선택된 시안(1/2/3)의 3D 입체 노트 배치
            CurvedLaneTrack[] tracks = UnityEngine.Object.FindObjectsByType<CurvedLaneTrack>(FindObjectsInactive.Include);
            Array.Sort(tracks, (a, b) => string.CompareOrdinal(a.name, b.name));

            void PlaceStyleNote(int lane, float dist, bool isDouble)
            {
                if (lane < 0 || lane >= tracks.Length) return;
                float heightOff = (styleIndex == 1) ? 0.105f : (styleIndex == 2 ? 0.135f : 0.082f);
                tracks[lane].EvaluateAtDistance(dist, heightOff, out Vector3 pos, out Quaternion rot);
                GameObject n = new GameObject($"Style{styleIndex}_Note_{lane}_{dist:F1}");
                n.transform.SetPositionAndRotation(pos, rot);

                Material coreMat = isDouble ? goldCoreMat : cyanCoreMat;
                Material auraMat = isDouble ? goldAuraMat : cyanFieldMat;

                if (styleIndex == 1)
                {
                    // 시안 1: 비트세이버풍 3D 입체 에너지 블록 (어두운 카본 아머 프레임 + 찬란한 내부 코어 + 정면 화이트 쉐브론)
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.205f, 0.125f, 0.135f), coreMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, Vector3.zero, Vector3.zero, new Vector3(0.228f, 0.146f, 0.156f), auraMat);
                    // 상·하·좌·우 카본 아머 리브 프레임
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(0f,  0.064f, 0f), Vector3.zero, new Vector3(0.220f, 0.016f, 0.148f), carbonMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(0f, -0.064f, 0f), Vector3.zero, new Vector3(0.220f, 0.016f, 0.148f), carbonMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(-0.106f, 0f, 0f), Vector3.zero, new Vector3(0.018f, 0.132f, 0.148f), titaniumMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3( 0.106f, 0f, 0f), Vector3.zero, new Vector3(0.018f, 0.132f, 0.148f), titaniumMat);
                    // 플레이어를 향하는 정면(-Z) 순백 쉐브론 화살표 엠블럼
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(-0.026f, 0f, -0.071f), new Vector3(0f, 0f, -38f), new Vector3(0.064f, 0.012f, 0.008f), whiteGlowMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3( 0.026f, 0f, -0.071f), new Vector3(0f, 0f,  38f), new Vector3(0.064f, 0.012f, 0.008f), whiteGlowMat);
                }
                else if (styleIndex == 2)
                {
                    // 시안 2: 3D 부유 각면 크리스탈 다이아몬드 + 기울어진 발광 궤도 링 + 외부 오라
                    AddPreviewMesh(n.transform, octaMesh, Vector3.zero, new Vector3(0f, 25f, 0f), new Vector3(0.115f, 0.155f, 0.115f), coreMat);
                    AddPreviewMesh(n.transform, octaMesh, Vector3.zero, new Vector3(0f, 25f, 0f), new Vector3(0.145f, 0.190f, 0.145f), auraMat);
                    AddPreviewMesh(n.transform, orbitRingMesh, Vector3.zero, new Vector3(22f, 0f, -18f), Vector3.one * 1.25f, whiteGlowMat);
                }
                else
                {
                    // 시안 3: SF 쉐브론 날개형(>>>) 에어로 윙 에너지 화살표 노트
                    float wingLen = 0.205f;
                    float angle = 32f;
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(-0.084f, 0.008f, 0.022f), new Vector3(0f, -angle, 0f), new Vector3(wingLen, 0.024f, 0.044f), coreMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3( 0.084f, 0.008f, 0.022f), new Vector3(0f,  angle, 0f), new Vector3(wingLen, 0.024f, 0.044f), coreMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(-0.084f, 0.008f, 0.022f), new Vector3(0f, -angle, 0f), new Vector3(wingLen * 1.08f, 0.040f, 0.068f), auraMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3( 0.084f, 0.008f, 0.022f), new Vector3(0f,  angle, 0f), new Vector3(wingLen * 1.08f, 0.040f, 0.068f), auraMat);
                    // 다크 티타늄 중앙 스파인 & 순백 선단 노즈코어
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(0f, 0.012f, 0.005f), Vector3.zero, new Vector3(0.036f, 0.030f, 0.120f), carbonMat);
                    AddPreviewPrim(n.transform, PrimitiveType.Cube, new Vector3(0f, 0.014f, -0.048f), new Vector3(0f, 45f, 0f), new Vector3(0.034f, 0.026f, 0.034f), whiteGlowMat);
                }
            }

            PlaceStyleNote(0, 1.50f, false);
            PlaceStyleNote(3, 2.35f, false);
            PlaceStyleNote(1, 3.55f, true);
            PlaceStyleNote(2, 3.55f, true);
            PlaceStyleNote(0, 6.00f, true);
            PlaceStyleNote(3, 6.00f, true);
            PlaceStyleNote(1, 8.80f, false);

            // 타격 VFX 시뮬레이션 (HitPad_1 파랑 Perfect + HitPad_2 민트 Good)
            GameObject perfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HitVfxPerfect.prefab");
            GameObject goodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HitVfxGood.prefab");
            if (perfPrefab != null && pads[1] != null)
            {
                GameObject fx1 = (GameObject)PrefabUtility.InstantiatePrefab(perfPrefab);
                fx1.transform.SetPositionAndRotation(pads[1].transform.position + Vector3.up * 0.04f, pads[1].transform.rotation);
                foreach (ParticleSystem ps in fx1.GetComponentsInChildren<ParticleSystem>(true)) ps.Simulate(0.10f, false, true);
            }
            if (goodPrefab != null && pads[2] != null)
            {
                GameObject fx2 = (GameObject)PrefabUtility.InstantiatePrefab(goodPrefab);
                fx2.transform.SetPositionAndRotation(pads[2].transform.position + Vector3.up * 0.04f, pads[2].transform.rotation);
                foreach (ParticleSystem ps in fx2.GetComponentsInChildren<ParticleSystem>(true)) ps.Simulate(0.11f, false, true);
            }

            foreach (ParticleSystem ps in UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Exclude))
            {
                if (ps.main.loop && !ps.name.StartsWith("FeverStageSparks")) ps.Simulate(4.8f, false, true);
            }

            CapturePreviewCamera(
                new Vector3(0f, 1.56f, -0.32f),
                Quaternion.Euler(14.5f, 0f, 0f),
                68f,
                outPath);

            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
        }

        private static Material MakePreviewLitMat(Color baseCol, Color emiCol, float smooth, float metal)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material m = new Material(sh);
            m.SetColor("_BaseColor", baseCol);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emiCol.maxColorComponent > 0.001f)
            {
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emiCol);
            }
            return m;
        }

        private static Material MakePreviewAdditiveMat(Color col)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            Material m = new Material(sh);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.EnableKeyword("_BLENDMODE_ADD");
            m.renderQueue = 3060;
            m.SetColor("_BaseColor", col);
            return m;
        }

        private static void AddPreviewPrim(Transform parent, PrimitiveType prim, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(prim);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            Renderer r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static void AddPreviewMesh(Transform parent, Mesh mesh, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            GameObject go = new GameObject("PreviewMeshPart");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static Mesh BuildPreviewOctahedronMesh()
        {
            Vector3 top = new Vector3(0f, 0.5f, 0f);
            Vector3 bot = new Vector3(0f, -0.5f, 0f);
            Vector3[] eq = { new Vector3(0.5f, 0f, 0f), new Vector3(0f, 0f, 0.5f), new Vector3(-0.5f, 0f, 0f), new Vector3(0f, 0f, -0.5f) };
            Vector3[] verts = new Vector3[24];
            int[] tris = new int[24];
            int vi = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = eq[i];
                Vector3 b = eq[(i + 1) % 4];
                verts[vi] = top; verts[vi + 1] = b; verts[vi + 2] = a;
                tris[vi] = vi; tris[vi + 1] = vi + 1; tris[vi + 2] = vi + 2;
                vi += 3;
                verts[vi] = bot; verts[vi + 1] = a; verts[vi + 2] = b;
                tris[vi] = vi; tris[vi + 1] = vi + 1; tris[vi + 2] = vi + 2;
                vi += 3;
            }
            Mesh m = new Mesh { vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }

        private static Mesh BuildPreviewRingMesh(float innerR, float outerR, int segs)
        {
            Vector3[] verts = new Vector3[segs * 2];
            int[] tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float s = Mathf.Sin(a), c = Mathf.Cos(a);
                verts[i * 2] = new Vector3(s * innerR, 0f, c * innerR);
                verts[i * 2 + 1] = new Vector3(s * outerR, 0f, c * outerR);
                int next = (i + 1) % segs;
                int ti = i * 6;
                tris[ti] = i * 2; tris[ti + 1] = i * 2 + 1; tris[ti + 2] = next * 2;
                tris[ti + 3] = i * 2 + 1; tris[ti + 4] = next * 2 + 1; tris[ti + 5] = next * 2;
            }
            Mesh m = new Mesh { vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }

        private static Mesh BuildPreviewDiscMesh(float radius, int segs)
        {
            Vector3[] verts = new Vector3[segs + 1];
            int[] tris = new int[segs * 3];
            verts[0] = Vector3.zero;
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                verts[i + 1] = new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius);
                int next = (i + 1) % segs;
                tris[i * 3] = 0; tris[i * 3 + 1] = i + 1; tris[i * 3 + 2] = next + 1;
            }
            Mesh m = new Mesh { vertices = verts, triangles = tris };
            m.RecalculateNormals();
            return m;
        }

        private static void CapturePreviewCamera(Vector3 pos, Quaternion rot, float fov, string outPath)
        {
            GameObject camObj = new GameObject("VfxPreviewCaptureCamera");
            camObj.transform.SetPositionAndRotation(pos, rot);
            Camera cam = camObj.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 150f;
            cam.allowHDR = true;
            cam.clearFlags = CameraClearFlags.Skybox;

            var urpCam = camObj.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;

            bool prevAsync = ShaderUtil.allowAsyncCompilation;
            ShaderUtil.allowAsyncCompilation = false;

            int width = 1920;
            int height = 1080;
            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            // 첫 프레임 비동기 셰이더 컴파일 플레이스홀더(청록 단색)를 원천 차단하기 위해 동기 웜업 후 캡처
            cam.Render();
            cam.Render();
            ShaderUtil.allowAsyncCompilation = prevAsync;

            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release();

            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camObj);

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            File.WriteAllBytes(outPath, png);
            Debug.Log($"[VR Rhythm Beat] Scene VFX Preview captured -> {outPath} ({png.Length} bytes)");
        }

        private static TMPro.TMP_Text FindTmpByName(string objName)
        {
            GameObject go = GameObject.Find(objName);
            return go != null ? go.GetComponent<TMPro.TMP_Text>() : null;
        }

        private static void SetTmpByName(string objName, string text)
        {
            TMPro.TMP_Text t = FindTmpByName(objName);
            if (t != null) t.text = text;
        }

        [MenuItem("VR Rhythm Beat/Build Windows x64 (x64build)", false, 60)]
        public static void BuildWindowsX64()
        {
            VRRhythmOpenXRSetup.ConfigurePCVROpenXR();

            string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "x64build");
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "RhythmGame.exe");

            var enabledScenes = new List<string>();
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.enabled && File.Exists(s.path))
                {
                    enabledScenes.Add(s.path);
                }
            }

            if (enabledScenes.Count == 0)
            {
                enabledScenes.AddRange(RequiredScenes);
            }

            BuildPlayerOptions buildOptions = new BuildPlayerOptions
            {
                scenes = enabledScenes.ToArray(),
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            var sb = new StringBuilder();
            sb.AppendLine("=== VR Rhythm Beat Windows x64 Build Report ===");
            sb.AppendLine($"Result     : {summary.result}");
            sb.AppendLine($"OutputPath : {summary.outputPath}");
            sb.AppendLine($"TotalSize  : {summary.totalSize / (1024f * 1024f):F2} MB ({summary.totalSize} bytes)");
            sb.AppendLine($"TotalTime  : {summary.totalTime.TotalSeconds:F1}s");
            sb.AppendLine($"Errors     : {summary.totalErrors}");
            sb.AppendLine($"Warnings   : {summary.totalWarnings}");
            sb.AppendLine($"Scenes     : {string.Join(", ", enabledScenes)}");

            string reportOut = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "VRRhythm_BuildReport.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportOut));
            File.WriteAllText(reportOut, sb.ToString(), Encoding.UTF8);
            Debug.Log(sb.ToString());

            if (summary.result != BuildResult.Succeeded && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("VR Rhythm Beat/Rebuild & Run Full Automated Verification", false, 50)]
        public static void RebuildAndVerifyAll()
        {
            VRRhythmOpenXRSetup.ConfigurePCVROpenXR();
            VRRhythmSceneBuilder.BuildAllScenesAndAssets();

            var failures = new List<string>();
            var report = new StringBuilder();
            report.AppendLine("=== VR Rhythm Beat 4-Lane + XRGrabStick + Audio Fix Verification Report ===");

            // 1. Build Settings 검증 (2씬: 00_VRCore + 01_GameStage)
            Check(EditorBuildSettings.scenes.Length == 2, $"BuildSettings scene count = {EditorBuildSettings.scenes.Length} (expected 2)", failures, report);
            for (int i = 0; i < Math.Min(2, EditorBuildSettings.scenes.Length); i++)
            {
                Check(EditorBuildSettings.scenes[i].path == RequiredScenes[i] && EditorBuildSettings.scenes[i].enabled,
                    $"BuildSettings[{i}] = {EditorBuildSettings.scenes[i].path} (enabled={EditorBuildSettings.scenes[i].enabled})",
                    failures, report);
            }

            bool anyObsolete = false;
            foreach (string oldPath in ObsoleteScenes)
            {
                if (File.Exists(oldPath)) anyObsolete = true;
            }
            Check(!anyObsolete, "Obsolete 4 duplicated scenes cleaned up", failures, report);
            Check(!File.Exists("Assets/Meshes/CurvedLaneSurface_4.asset") && !File.Exists("Assets/Meshes/CurvedLaneSurface_5.asset"),
                "Obsolete 6-lane extra meshes (4, 5) cleaned up", failures, report);

            // 2. Physics Layer Matrix 검증
            int stickLayer = LayerMask.NameToLayer("Stick");
            int hitPadLayer = LayerMask.NameToLayer("HitPad");
            int noteLayer = LayerMask.NameToLayer("Note");
            Check(stickLayer >= 0 && hitPadLayer >= 0 && noteLayer >= 0,
                $"Layers: Stick={stickLayer}, HitPad={hitPadLayer}, Note={noteLayer}", failures, report);
            if (stickLayer >= 0 && hitPadLayer >= 0)
            {
                Check(!Physics.GetIgnoreLayerCollision(stickLayer, hitPadLayer), "Physics: Stick <-> HitPad collision ENABLED", failures, report);
                Check(Physics.GetIgnoreLayerCollision(stickLayer, 0), "Physics: Stick <-> Default collision IGNORED", failures, report);
                Check(Physics.GetIgnoreLayerCollision(stickLayer, stickLayer), "Physics: Stick <-> Stick collision IGNORED", failures, report);
            }

            // 3. 오디오 임포트 검증 (DecompressOnLoad + preloadAudioData=True)
            AudioImporter audioImp = AssetImporter.GetAtPath("Assets/Audio/NCS_Fade.wav") as AudioImporter;
            AudioClip fadeClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/NCS_Fade.wav");
            Check(fadeClip != null && fadeClip.length > 260f,
                $"AudioClip NCS_Fade.wav loaded (length={(fadeClip != null ? fadeClip.length : 0f):F2}s)", failures, report);
            Check(audioImp != null && audioImp.defaultSampleSettings.preloadAudioData &&
                  audioImp.defaultSampleSettings.loadType == AudioClipLoadType.DecompressOnLoad,
                $"AudioImporter DecompressOnLoad & preloadAudioData (loadType={audioImp?.defaultSampleSettings.loadType}, preload={audioImp?.defaultSampleSettings.preloadAudioData})",
                failures, report);

            // 4. 4개 채보 에셋 전수 4레일(0~3) 유효성 검증
            string[] chartPaths =
            {
                "Assets/Beatmaps/Fade_Showcase60s.asset",
                "Assets/Beatmaps/Fade_Easy.asset",
                "Assets/Beatmaps/Fade_Normal.asset",
                "Assets/Beatmaps/Fade_Hard.asset"
            };
            foreach (string cp in chartPaths)
            {
                BeatmapData chart = AssetDatabase.LoadAssetAtPath<BeatmapData>(cp);
                int badLaneNotes = 0;
                double minSameLaneGap = 999.0;
                int simulNotes = 0;
                double[] prevLaneT = { -100.0, -100.0, -100.0, -100.0 };
                if (chart != null && chart.notes != null)
                {
                    for (int ni = 0; ni < chart.notes.Count; ni++)
                    {
                        NoteData nd = chart.notes[ni];
                        if (nd.laneIndex < 0 || nd.laneIndex > 3)
                        {
                            badLaneNotes++;
                            continue;
                        }
                        double gap = nd.targetTime - prevLaneT[nd.laneIndex];
                        if (gap < minSameLaneGap) minSameLaneGap = gap;
                        prevLaneT[nd.laneIndex] = nd.targetTime;

                        bool isSimul = (ni > 0 && Math.Abs(nd.targetTime - chart.notes[ni - 1].targetTime) < 0.025)
                                    || (ni + 1 < chart.notes.Count && Math.Abs(chart.notes[ni + 1].targetTime - nd.targetTime) < 0.025);
                        if (isSimul) simulNotes++;
                    }
                }
                int minExpectedNotes = cp.Contains("Fade_Hard") ? 900 : (cp.Contains("Fade_Normal") ? 750 : (cp.Contains("Fade_Easy") ? 550 : 100));
                double minRequiredGap = cp.Contains("Fade_Hard") ? 0.30 : 0.50;
                Check(chart != null && chart.audioClip != null && chart.notes.Count >= minExpectedNotes && badLaneNotes == 0 && chart.songTitle == "FADE" && minSameLaneGap >= minRequiredGap,
                    $"4-Lane Ergo Chart '{Path.GetFileNameWithoutExtension(cp)}' valid (notes={chart?.notes?.Count ?? 0}, doubles={simulNotes / 2}, minSameLaneGap={minSameLaneGap:F3}s >= {minRequiredGap:F2}s)",
                    failures, report);
            }

            Sprite softUiSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/SoftBorderlessRect.png");
            Check(softUiSprite != null && softUiSprite.border.x > 0f,
                $"SoftBorderlessRect.png sprite loaded (border={softUiSprite?.border})", failures, report);

            TMPro.TMP_FontAsset krFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/UI/Fonts/MalgunGothic_SDF.asset");
            TMPro.TMP_FontAsset krBoldFont = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/UI/Fonts/MalgunGothic_Bold_SDF.asset");
            Check(krFont != null && krFont.material != null && krFont.atlasTexture != null &&
                  krBoldFont != null && krBoldFont.material != null && krBoldFont.atlasTexture != null,
                $"Dual Korean Dynamic TMP Fonts loaded (Regular={krFont?.name}, Bold={krBoldFont?.name})", failures, report);

            Mesh roundedNote = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Meshes/NoteRoundedPill.asset");
            Mesh roundedPad = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Meshes/HitPadOrangeCushion.asset");
            Check(roundedNote != null && roundedNote.vertexCount > 100 && roundedPad != null && roundedPad.vertexCount > 100,
                $"Rounded 3D meshes built (NotePill verts={roundedNote?.vertexCount ?? 0}, DrumPad verts={roundedPad?.vertexCount ?? 0})", failures, report);

            Material perfVfxMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_VfxPerfect.mat");
            Material goodVfxMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_VfxGood.mat");
            Material perfWaveMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_VfxPerfectWave.mat");
            Material goodWaveMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_VfxGoodWave.mat");
            Material ambientDustMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_AmbientDust.mat");
            Material twinkleMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Mat_TwilightTwinkle.mat");
            Color perfCol = perfVfxMat != null && perfVfxMat.HasProperty("_BaseColor") ? perfVfxMat.GetColor("_BaseColor") : Color.black;
            Color goodCol = goodVfxMat != null && goodVfxMat.HasProperty("_BaseColor") ? goodVfxMat.GetColor("_BaseColor") : Color.black;
            Check(perfVfxMat != null && perfCol.b > perfCol.r && perfCol.b >= 0.80f &&
                  goodVfxMat != null && goodCol.g > goodCol.r && goodCol.g > goodCol.b,
                $"Judgment VFX colors synced (Perfect=Blue {perfCol}, Good=Green {goodCol})", failures, report);

            bool allTexturedTransparent =
                perfVfxMat != null && perfVfxMat.GetTexture("_BaseMap") != null && perfVfxMat.GetFloat("_Surface") > 0.5f &&
                goodVfxMat != null && goodVfxMat.GetTexture("_BaseMap") != null && goodVfxMat.GetFloat("_Surface") > 0.5f &&
                perfWaveMat != null && perfWaveMat.GetTexture("_BaseMap") != null &&
                goodWaveMat != null && goodWaveMat.GetTexture("_BaseMap") != null &&
                ambientDustMat != null && ambientDustMat.GetTexture("_BaseMap") != null &&
                twinkleMat != null && twinkleMat.GetTexture("_BaseMap") != null;
            Check(allTexturedTransparent,
                $"ParticlePack textures bound on URP Transparent/Additive particle materials (Spark={perfVfxMat?.GetTexture("_BaseMap")?.name}, Wave={perfWaveMat?.GetTexture("_BaseMap")?.name}, Dust={ambientDustMat?.GetTexture("_BaseMap")?.name}, Twinkle={twinkleMat?.GetTexture("_BaseMap")?.name})",
                failures, report);

            GameObject perfVfxPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HitVfxPerfect.prefab");
            GameObject goodVfxPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HitVfxGood.prefab");
            int perfLayers = perfVfxPrefabGo != null ? perfVfxPrefabGo.GetComponentsInChildren<ParticleSystem>(true).Length : 0;
            int goodLayers = goodVfxPrefabGo != null ? goodVfxPrefabGo.GetComponentsInChildren<ParticleSystem>(true).Length : 0;
            int cfxrUnsafeCount = 0;
            foreach (GameObject vfxGo in new[] { perfVfxPrefabGo, goodVfxPrefabGo })
            {
                if (vfxGo == null) continue;
                foreach (Component c in vfxGo.GetComponentsInChildren<Component>(true))
                {
                    if (c != null && (c.GetType().Name.Contains("CFXR_Effect") || c is Light)) cfxrUnsafeCount++;
                }
            }
            Check(perfLayers >= 2 && goodLayers >= 2 && cfxrUnsafeCount == 0,
                $"Cosmic CFXR Hit VFX Prefabs built & VR-safe (PerfectPS={perfLayers}, GoodPS={goodLayers}, UnsafeCFXR/Lights={cfxrUnsafeCount})", failures, report);

            GameObject stickPrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/VRStick.prefab");
            bool hasPrecisionSaber = stickPrefabGo != null && stickPrefabGo.transform.Find("PrecisionEnergySaber") != null;
            Check(hasPrecisionSaber, $"VRStick.prefab equipped with sleek PrecisionEnergySaber ({hasPrecisionSaber})", failures, report);

            // 5. Scene 0: 00_VRCore.unity 검증
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);
            report.AppendLine($"\n--- Scene: {RequiredScenes[0]} (Persistent VR Core + Unified Menu) ---");
            VerifyCoreScene(failures, report);

            // 6. Scene 1: 01_GameStage.unity 검증
            EditorSceneManager.OpenScene(RequiredScenes[1], OpenSceneMode.Single);
            report.AppendLine($"\n--- Scene: {RequiredScenes[1]} (4-Lane Additive Game Stage + XRGrabSticks) ---");
            VerifyAdditiveGameStageScene(failures, report);

            // 00_VRCore 씬으로 복귀
            EditorSceneManager.OpenScene(RequiredScenes[0], OpenSceneMode.Single);

            report.AppendLine("\n=== SUMMARY ===");
            report.AppendLine(failures.Count == 0 ? "ALL CHECKS PASSED (0 failures)!" : $"FAILED CHECKS: {failures.Count}");
            foreach (string f in failures) report.AppendLine("  FAIL: " + f);

            string summary = report.ToString();
            Debug.Log(summary);

            string reportOut = Path.Combine(Directory.GetCurrentDirectory(), "Logs", "VRRhythm_VerifyReport.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportOut));
            File.WriteAllText(reportOut, summary, Encoding.UTF8);

            if (failures.Count > 0 && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        private static void VerifyCoreScene(List<string> failures, StringBuilder report)
        {
            Check(CountMissingScriptsInActiveScene() == 0, $"Missing scripts = {CountMissingScriptsInActiveScene()}", failures, report);
            Check(CountNullMaterialsInActiveScene() == 0, $"MeshRenderers with null material = {CountNullMaterialsInActiveScene()}", failures, report);

            bool hasFloorCollider = GameObject.Find("CosmicFloorCollider") != null;
            bool hasPlatform = GameObject.Find("PlayerPlatform") != null;
            bool hasLandmarks = GameObject.Find("CosmicGalaxyLandmarks") != null;
            bool hasEnvAnim = UnityEngine.Object.FindAnyObjectByType<CosmicEnvironmentAnimator>() != null;
            bool hasSpectrum = UnityEngine.Object.FindAnyObjectByType<NCSCircleSpectrumVisualizer>() != null;
            bool hasDust = GameObject.Find("ArenaAmbientDust") != null;
            bool hasSkybox = RenderSettings.skybox != null &&
                (RenderSettings.skybox.name.StartsWith("Skybox") || RenderSettings.skybox.name == "Mat_TwilightCoastSkybox");
            Check(hasFloorCollider && hasPlatform && hasLandmarks && hasEnvAnim && hasSpectrum && hasDust && hasSkybox,
                $"Minimal Cosmic Glass Arena present (FloorCol={hasFloorCollider}, Deck={hasPlatform}, EnvAnim={hasEnvAnim}, Spectrum={hasSpectrum}, Dust={hasDust}, Skybox={RenderSettings.skybox?.name ?? "null"})",
                failures, report);

            Camera cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            AudioListener listener = UnityEngine.Object.FindAnyObjectByType<AudioListener>();
            XRInteractionManager xri = UnityEngine.Object.FindAnyObjectByType<XRInteractionManager>();
            XRUIInputModule uiMod = UnityEngine.Object.FindAnyObjectByType<XRUIInputModule>();
            XRInputModalityManager modMgr = UnityEngine.Object.FindAnyObjectByType<XRInputModalityManager>();
            Volume globalVol = UnityEngine.Object.FindAnyObjectByType<Volume>();
            VRScreenFader fader = UnityEngine.Object.FindAnyObjectByType<VRScreenFader>();
            VRStickRigBootstrap stickBoot = UnityEngine.Object.FindAnyObjectByType<VRStickRigBootstrap>();
            GameSessionManager session = UnityEngine.Object.FindAnyObjectByType<GameSessionManager>();
            MenuViewController menuView = UnityEngine.Object.FindAnyObjectByType<MenuViewController>();

            Check(cam != null && listener != null, $"Persistent Camera & AudioListener present ({cam?.name})", failures, report);
            Check(xri != null && uiMod != null && globalVol != null, "XRI Manager + XRUIInputModule + Global Volume present", failures, report);
            Check(modMgr == null || !modMgr.enabled, $"XRInputModalityManager disabled (disabled={modMgr == null || !modMgr.enabled})", failures, report);
            Check(fader != null && stickBoot != null && session != null && menuView != null,
                "Core runtime systems (VRScreenFader, VRStickRigBootstrap, GameSessionManager, MenuViewController) present", failures, report);

            NearFarInteractor[] nfInteractors = UnityEngine.Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include);
            Check(nfInteractors.Length >= 2, $"NearFarInteractors on Persistent XR Rig = {nfInteractors.Length} (expected >= 2)", failures, report);
            foreach (NearFarInteractor nfi in nfInteractors)
            {
                Check(nfi.selectActionTrigger == XRBaseInputInteractor.InputTriggerType.Toggle &&
                      nfi.farAttachMode == InteractorFarAttachMode.Near,
                    $"NearFarInteractor '{nfi.name}' configured for zero-drift Toggle+Near grab", failures, report);
            }

            LobbyUIController lobby = UnityEngine.Object.FindAnyObjectByType<LobbyUIController>(FindObjectsInactive.Include);
            SongSelectUIController sel = UnityEngine.Object.FindAnyObjectByType<SongSelectUIController>(FindObjectsInactive.Include);
            ResultUIController res = UnityEngine.Object.FindAnyObjectByType<ResultUIController>(FindObjectsInactive.Include);
            Check(lobby != null && sel != null && res != null, "Unified menu controllers (Lobby, SongSelect, Result) all present", failures, report);
            Check(lobby != null && lobby.gameObject.activeSelf && sel != null && !sel.gameObject.activeSelf && res != null && !res.gameObject.activeSelf,
                "Initial menu state clean (Lobby=Active, SongSelect=Inactive, Result=Inactive)", failures, report);

            Image panelBg = GameObject.Find("PanelBG")?.GetComponent<Image>();
            Check(panelBg != null && panelBg.sprite != null && panelBg.sprite.name == "SoftBorderlessRect",
                $"Borderless SoftUI applied on PanelBG ({panelBg?.sprite?.name ?? "null"})", failures, report);

            bool hasVolDown = GameObject.Find("LobbyVolumeDownButton") != null;
            bool hasVolUp = GameObject.Find("LobbyVolumeUpButton") != null;
            bool hasVolTxt = GameObject.Find("LobbyVolumeValueText") != null;
            Check(hasVolDown && hasVolUp && hasVolTxt,
                $"Lobby Master Sound controls present (Down={hasVolDown}, Up={hasVolUp}, Label={hasVolTxt})", failures, report);
        }

        private static void VerifyAdditiveGameStageScene(List<string> failures, StringBuilder report)
        {
            Check(CountMissingScriptsInActiveScene() == 0, $"Missing scripts = {CountMissingScriptsInActiveScene()}", failures, report);
            Check(CountNullMaterialsInActiveScene() == 0, $"MeshRenderers with null material = {CountNullMaterialsInActiveScene()}", failures, report);

            int camCount = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include).Length;
            int listenerCount = UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length;
            int eventSysCount = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length;
            int xriCount = UnityEngine.Object.FindObjectsByType<XRInteractionManager>(FindObjectsInactive.Include).Length;
            bool hasDupFloor = GameObject.Find("ArenaFloorDisc") != null;
            Check(camCount == 0 && listenerCount == 0 && eventSysCount == 0 && xriCount == 0 && !hasDupFloor,
                $"Zero duplicated core infra in 01_GameStage (Cam={camCount}, Listener={listenerCount}, EventSys={eventSysCount}, XRI={xriCount}, DupFloor={hasDupFloor})",
                failures, report);

            AdditiveCoreAutoLoader autoLoader = UnityEngine.Object.FindAnyObjectByType<AdditiveCoreAutoLoader>();
            WorldCanvasCameraBinder[] camBinders = UnityEngine.Object.FindObjectsByType<WorldCanvasCameraBinder>(FindObjectsInactive.Include);
            Check(autoLoader != null && camBinders.Length >= 2, $"AdditiveCoreAutoLoader & WorldCanvasCameraBinders ({camBinders.Length}) present", failures, report);

            // XRGrabInteractable 드럼스틱 2개 검증 (드리프트 방지 설정 확인)
            StickController[] sticks = UnityEngine.Object.FindObjectsByType<StickController>(FindObjectsInactive.Include);
            Check(sticks.Length == 2, $"XRGrabInteractable StickControllers in 01_GameStage = {sticks.Length} (expected 2)", failures, report);
            foreach (StickController s in sticks)
            {
                XRGrabInteractable grab = s.GetComponent<XRGrabInteractable>();
                CapsuleCollider cap = s.GetComponent<CapsuleCollider>();
                Rigidbody rb = s.GetComponent<Rigidbody>();
                Check(grab != null && grab.attachTransform != null && !grab.useDynamicAttach &&
                      grab.movementType == XRBaseInteractable.MovementType.Instantaneous,
                    $"Stick '{s.name}' XRGrabInteractable(attach={grab?.attachTransform?.name}, dynamicAttach={grab?.useDynamicAttach}, move={grab?.movementType})",
                    failures, report);
                Check(cap != null && !cap.isTrigger && cap.height >= 0.80f && rb != null && rb.isKinematic && !rb.useGravity && s.transform.position.y >= 1.15f,
                    $"Stick '{s.name}' extended length (h={cap?.height:F2}m), eye-level dock (y={s.transform.position.y:F2}m) & physics valid", failures, report);
            }

            // 스틱 그랩 전 암전 베일 + 시야 확장 컨트롤러 + 2단 분리 HUD 검증
            StageIntroRevealController introCtrl = UnityEngine.Object.FindAnyObjectByType<StageIntroRevealController>();
            bool hasVeil = GameObject.Find("StageFocusVeil") != null;
            bool hasGrabPrompt = GameObject.Find("GrabSticksPromptCanvas") != null;
            bool hasCenterHud = GameObject.Find("CenterFocusHUD") != null;
            bool hasTopBar = GameObject.Find("TopMinimalBar") != null;
            Check(introCtrl != null && hasVeil && hasGrabPrompt && hasCenterHud && hasTopBar,
                $"Dark-Veil Reveal & 2-Tier HUD present (IntroCtrl={introCtrl != null}, Veil={hasVeil}, Prompt={hasGrabPrompt}, CenterHUD={hasCenterHud}, TopBar={hasTopBar})",
                failures, report);

            // 4개 인체공학적 곡선 레일 & 낮은 높이의 4개 HitPad 검증
            CurvedLaneTrack[] lanes = UnityEngine.Object.FindObjectsByType<CurvedLaneTrack>(FindObjectsInactive.Include);
            HitPadButton[] pads = UnityEngine.Object.FindObjectsByType<HitPadButton>(FindObjectsInactive.Include);
            Check(lanes.Length == 4, $"CurvedLaneTracks = {lanes.Length} (expected 4)", failures, report);
            Check(pads.Length == 4, $"HitPadButtons = {pads.Length} (expected 4)", failures, report);

            foreach (CurvedLaneTrack lane in lanes)
            {
                MeshFilter mf = lane.GetComponentInChildren<MeshFilter>();
                Check(mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 10,
                    $"Lane '{lane.name}' curved mesh verts={(mf?.sharedMesh != null ? mf.sharedMesh.vertexCount : 0)}", failures, report);
            }

            foreach (HitPadButton pad in pads)
            {
                BoxCollider bc = pad.GetComponent<BoxCollider>();
                float padY = pad.transform.position.y;
                float padR = new Vector2(pad.transform.position.x, pad.transform.position.z).magnitude;
                Check(bc != null && bc.isTrigger && padY >= 0.72f && padY <= 0.94f && padR >= 0.95f,
                    $"HitPad '{pad.name}' forward ergonomic placement (r={padR:F2}m, y={padY:F2}m)", failures, report);
            }

            RhythmConductor conductor = UnityEngine.Object.FindAnyObjectByType<RhythmConductor>();
            JudgmentManager judge = UnityEngine.Object.FindAnyObjectByType<JudgmentManager>();
            NotePooler pooler = UnityEngine.Object.FindAnyObjectByType<NotePooler>();
            VfxPooler vfx = UnityEngine.Object.FindAnyObjectByType<VfxPooler>();
            ArenaBeatPulse beatPulse = UnityEngine.Object.FindAnyObjectByType<ArenaBeatPulse>();
            CockpitHeightCalibrator heightCalib = UnityEngine.Object.FindAnyObjectByType<CockpitHeightCalibrator>();
            VRPauseMenuController pauseMenu = UnityEngine.Object.FindAnyObjectByType<VRPauseMenuController>();
            RhythmHudUI hud = UnityEngine.Object.FindAnyObjectByType<RhythmHudUI>();

            Check(conductor != null && judge != null && pooler != null && vfx != null && hud != null,
                "Core gameplay managers (Conductor, Judgment, NotePooler, VfxPooler, HUD) all present", failures, report);
            Check(beatPulse != null && heightCalib != null && pauseMenu != null,
                "Gameplay polish systems (ArenaBeatPulse, HeightCalibrator, VRPauseMenu) all present", failures, report);

            bool hasHudPauseBtn = GameObject.Find("HudPauseButton") != null;
            Transform pauseRoot = pauseMenu != null ? pauseMenu.transform.Find("PausePanelRoot") : null;
            bool hasPauseResume = pauseRoot != null && pauseRoot.Find("ResumeButton") != null;
            bool hasPauseLobby = pauseRoot != null && pauseRoot.Find("PauseLobbyButton") != null;
            Check(hasHudPauseBtn && hasPauseResume && hasPauseLobby,
                $"In-Game Pause controls wired (TopBar ||={hasHudPauseBtn}, Resume={hasPauseResume}, Lobby={hasPauseLobby})", failures, report);

            if (conductor != null)
            {
                AudioSource bgm = conductor.GetComponent<AudioSource>();
                Check(bgm != null && bgm.clip != null && bgm.volume >= 0.15f && bgm.volume <= 0.65f,
                    $"RhythmConductor AudioSource.clip = {bgm?.clip?.name} (vol={bgm?.volume:F2})", failures, report);
                Check(conductor.Beatmap != null && conductor.Beatmap.audioClip != null && conductor.Beatmap.notes.Count > 100,
                    $"Conductor Beatmap = {conductor.Beatmap?.name} ({conductor.Beatmap?.notes?.Count ?? 0} notes, clip={conductor.Beatmap?.audioClip?.name})",
                    failures, report);
            }
        }

        private static int CountMissingScriptsInActiveScene()
        {
            int count = 0;
            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    count += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                }
            }
            return count;
        }

        private static int CountNullMaterialsInActiveScene()
        {
            int count = 0;
            foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                if (mr.sharedMaterial == null) count++;
            }
            return count;
        }

        private static void Check(bool condition, string message, List<string> failures, StringBuilder report)
        {
            report.AppendLine((condition ? "  [PASS] " : "  [FAIL] ") + message);
            if (!condition) failures.Add(message);
        }
    }
}
