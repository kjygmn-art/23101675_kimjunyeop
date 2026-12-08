using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VRRhythmBeat.Core;
using VRRhythmBeat.Interaction;

namespace VRRhythmBeat.Gameplay
{
    /// <summary>
    /// 스테이지 진입 시 양손 스틱을 그랩하기 전까지는 눈앞의 스틱 2개만 보이도록
    /// 암전 집중 베일(StageFocusVeil) + 좁은 시야(Vignette)로 감싸고,
    /// 양손 스틱을 모두 집는 순간 시야가 서서히 넓어지며 4레일·황혼 해안가가 펼쳐진 뒤
    /// 노래와 노트를 시작하는 시네마틱 인트로 컨트롤러.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class StageIntroRevealController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private StickController leftStick;
        [SerializeField] private StickController rightStick;
        [SerializeField] private Transform stickDockStand;
        [SerializeField] private GameObject[] dockMarkerObjects;

        [Header("Dark Veil & Reveal Targets")]
        [SerializeField] private Renderer focusVeilRenderer;
        [SerializeField] private GameObject stageVisualsRoot;
        [SerializeField] private GameObject horizonRingsRoot;
        [SerializeField] private GameObject grabPromptRoot;
        [SerializeField] private TMP_Text grabStatusText;
        [SerializeField] private CanvasGroup centerHudGroup;
        [SerializeField] private CanvasGroup topHudGroup;

        [Header("Reveal Timing & Eye-Comfort Vignette")]
        [SerializeField] private float revealDuration = 1.15f;
        [SerializeField] private float waitingVignette = 0.62f;
        [SerializeField] private float normalVignette = 0.18f;
        [SerializeField] private Color veilBaseColor = new Color(0.025f, 0.040f, 0.075f, 1f);

        private MaterialPropertyBlock _mpb;
        private AudioSource _sfxSource;
        private AudioClip _confirmClip;
        private Vignette _vignette;
        private bool _revealTriggered;
        private bool _eyeAligned;
        private float _eyeAlignTimer = 0.12f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _confirmClip = ProceduralAudioFactory.CreateNoteHitChimeSfx(true);

            // 양손 스틱을 집기 전까지 곡 자동 시작을 차단
            if (conductor != null)
            {
                conductor.SetAutoStart(false);
            }

            // 4레일·배경 링·HUD를 초기 숨김 처리 (오직 눈앞 스틱 + 안내만 노출)
            if (stageVisualsRoot != null) stageVisualsRoot.SetActive(false);
            if (horizonRingsRoot != null) horizonRingsRoot.SetActive(false);
            if (grabPromptRoot != null) grabPromptRoot.SetActive(true);
            SetHudAlpha(0f);

            // 암전 집중 베일 활성화 (스틱 뒤 0.82m에서 주변 세계를 부드럽게 가림)
            if (focusVeilRenderer != null)
            {
                focusVeilRenderer.enabled = true;
                focusVeilRenderer.transform.localScale = Vector3.one;
                SetVeilAlpha(0.985f);
            }
        }

        private void Start()
        {
            CacheVignette();
            SetVignetteIntensity(waitingVignette);
            AlignEyeHeightObjects();
            UpdateStatusText(false, false);
        }

        private void OnDestroy()
        {
            // 메뉴 복귀 시 비네트가 좁아진 채 남지 않도록 항상 기본값 복원
            SetVignetteIntensity(normalVignette);
        }

        private void Update()
        {
            if (_revealTriggered) return;

            // HMD 트래킹이 안정된 첫 0.12초 직후 눈높이에 스틱 도크와 베일 중심을 정확히 정렬
            if (!_eyeAligned)
            {
                _eyeAlignTimer -= Time.unscaledDeltaTime;
                if (_eyeAlignTimer <= 0f)
                {
                    _eyeAligned = true;
                    AlignEyeHeightObjects();
                }
            }

            bool leftGrabbed = leftStick != null && leftStick.IsGrabbed;
            bool rightGrabbed = rightStick != null && rightStick.IsGrabbed;

            UpdateStatusText(leftGrabbed, rightGrabbed);

            // PC 에디터 무헤드셋 테스트용 예외 단축키 (Space / Enter)
            Keyboard kb = Keyboard.current;
            bool keyboardForceStart = kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);

            if ((leftGrabbed && rightGrabbed) || keyboardForceStart)
            {
                _revealTriggered = true;
                StartCoroutine(RevealStageAndStartRoutine());
            }
        }

        private IEnumerator RevealStageAndStartRoutine()
        {
            // 1. 부드러운 확인 차임 + 양손 햅틱 피드백
            if (_sfxSource != null && _confirmClip != null)
            {
                _sfxSource.PlayOneShot(_confirmClip, 0.34f);
            }
            if (leftStick != null) leftStick.SendHaptic(0.4f, 0.08f);
            if (rightStick != null) rightStick.SendHaptic(0.4f, 0.08f);

            // 2. 그랩 프롬프트 및 눈높이 도크 링 숨김
            if (grabPromptRoot != null) grabPromptRoot.SetActive(false);
            if (dockMarkerObjects != null)
            {
                foreach (GameObject m in dockMarkerObjects)
                {
                    if (m != null) m.SetActive(false);
                }
            }

            // 3. 4레일·드럼 패드·원경 아치 활성화 (베일이 서서히 열리며 드러남)
            if (stageVisualsRoot != null) stageVisualsRoot.SetActive(true);
            if (horizonRingsRoot != null) horizonRingsRoot.SetActive(true);

            bool songStarted = false;
            float elapsed = 0f;
            float dur = Mathf.Max(0.4f, revealDuration);

            while (elapsed < dur)
            {
                elapsed += Time.unscaledDeltaTime;
                float rawT = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - rawT, 2.4f); // 부드러운 가속-감속 시야 개방

                // 베일이 바깥쪽으로 확장되며 서서히 투명해짐 -> 시야가 넓어지는 체감
                if (focusVeilRenderer != null)
                {
                    focusVeilRenderer.transform.localScale = Vector3.one * Mathf.Lerp(1f, 9.5f, ease);
                    SetVeilAlpha(Mathf.Lerp(0.985f, 0f, Mathf.Clamp01(rawT * 1.15f)));
                }

                // URP Vignette가 0.62 -> 0.18로 부드럽게 열림
                SetVignetteIntensity(Mathf.Lerp(waitingVignette, normalVignette, ease));

                // HUD가 뒤이어 은은하게 페이드인
                float hudT = Mathf.Clamp01((rawT - 0.22f) / 0.78f);
                SetHudAlpha(Mathf.SmoothStep(0f, 1f, hudT));

                // 시야가 약 72% 열렸을 때 자연스럽게 곡 시작 (3-2-1-GO 카운트다운 진입)
                if (!songStarted && rawT >= 0.72f)
                {
                    songStarted = true;
                    if (conductor != null) conductor.StartSong();
                }

                yield return null;
            }

            if (focusVeilRenderer != null)
            {
                SetVeilAlpha(0f);
                focusVeilRenderer.enabled = false;
            }

            SetVignetteIntensity(normalVignette);
            SetHudAlpha(1f);

            if (!songStarted && conductor != null)
            {
                conductor.StartSong();
            }
        }

        private void AlignEyeHeightObjects()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            float eyeY = cam.transform.position.y;
            if (eyeY < 0.85f || eyeY > 2.25f) eyeY = 1.56f;

            // 스틱을 플레이어 눈높이 바로 아래(가슴~어깨 높낮이)로 맞춰 "무조건 집어라" 유도
            if (stickDockStand != null)
            {
                Vector3 p = stickDockStand.position;
                p.y = Mathf.Clamp(eyeY - 0.22f, 1.05f, 1.52f);
                stickDockStand.position = p;
            }

            if (focusVeilRenderer != null)
            {
                Vector3 vp = focusVeilRenderer.transform.position;
                vp.y = eyeY;
                focusVeilRenderer.transform.position = vp;
            }

            if (grabPromptRoot != null)
            {
                Vector3 pp = grabPromptRoot.transform.position;
                pp.y = Mathf.Clamp(eyeY + 0.04f, 1.25f, 1.80f);
                grabPromptRoot.transform.position = pp;
            }
        }

        private void UpdateStatusText(bool leftOk, bool rightOk)
        {
            if (grabStatusText == null) return;
            string lTxt = leftOk ? "<color=#6ED4A0>LEFT  OK</color>" : "<color=#94A8BE>LEFT  --</color>";
            string rTxt = rightOk ? "<color=#E6C46A>RIGHT  OK</color>" : "<color=#94A8BE>RIGHT  --</color>";
            grabStatusText.text = $"{lTxt}          {rTxt}";
        }

        private void SetHudAlpha(float a)
        {
            if (centerHudGroup != null) centerHudGroup.alpha = a;
            if (topHudGroup != null)
            {
                topHudGroup.alpha = a;
                bool clickable = a >= 0.85f;
                topHudGroup.interactable = clickable;
                topHudGroup.blocksRaycasts = clickable;
            }
        }

        private void SetVeilAlpha(float alpha)
        {
            if (focusVeilRenderer == null) return;
            Color c = new Color(veilBaseColor.r, veilBaseColor.g, veilBaseColor.b, Mathf.Clamp01(alpha));
            focusVeilRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(ColorId, c);
            focusVeilRenderer.SetPropertyBlock(_mpb);
        }

        private void CacheVignette()
        {
            Volume vol = FindAnyObjectByType<Volume>();
            if (vol != null && vol.profile != null)
            {
                vol.profile.TryGet(out _vignette);
            }
        }

        private void SetVignetteIntensity(float val)
        {
            if (_vignette != null)
            {
                _vignette.intensity.Override(val);
            }
        }

        public void Configure(
            RhythmConductor rhythmConductor,
            StickController left,
            StickController right,
            Transform dockStand,
            GameObject[] dockMarkers,
            Renderer veilRenderer,
            GameObject visualsRoot,
            GameObject ringsRoot,
            GameObject promptRoot,
            TMP_Text statusText,
            CanvasGroup centerHud,
            CanvasGroup topHud)
        {
            conductor = rhythmConductor;
            leftStick = left;
            rightStick = right;
            stickDockStand = dockStand;
            dockMarkerObjects = dockMarkers;
            focusVeilRenderer = veilRenderer;
            stageVisualsRoot = visualsRoot;
            horizonRingsRoot = ringsRoot;
            grabPromptRoot = promptRoot;
            grabStatusText = statusText;
            centerHudGroup = centerHud;
            topHudGroup = topHud;
        }
    }
}
