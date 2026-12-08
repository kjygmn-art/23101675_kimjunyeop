using UnityEngine;
using VRRhythmBeat.Core;
using VRRhythmBeat.Gameplay;

namespace VRRhythmBeat.Interaction
{
    /// <summary>
    /// Step 2 기믹 스위치: 6개 레일의 끝자락에 배치된 주황색 물리 타격 버튼(Hit Pad).
    /// BoxCollider(isTrigger = true)에 막대기(Stick)가 진입하는 순간(OnTriggerEnter):
    ///   1) 1차 피드백 상시 실행 (Z축 눌림 애니메이션 + 둔탁한 버튼음 + 컨트롤러 햅틱)
    ///   2) 연결된 레일(Lane 0~5)의 JudgmentManager 판정 호출
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(AudioSource))]
    public class HitPadButton : MonoBehaviour
    {
        [Header("Lane Binding")]
        [SerializeField, Range(0, 5)] private int laneIndex;
        [SerializeField] private JudgmentManager judgmentManager;

        [Header("Visual Press Animation (Z-Axis, Zero GC)")]
        [Tooltip("실제로 Z축으로 눌렸다 복귀할 주황색 버튼 메시 Transform")]
        [SerializeField] private Transform buttonVisual;
        [Tooltip("버튼이 눌릴 때 Local Z축으로 들어가는 깊이(m)")]
        [SerializeField] private float pressDepthZ = 0.028f;
        [Tooltip("눌린 후 원위치로 복귀하는 총 애니메이션 시간(초)")]
        [SerializeField] private float pressAnimDuration = 0.14f;

        [Header("1st-Tier Feedback (Always on Button Touch)")]
        [Tooltip("비워두면 내장된 둔탁한 버튼 타격음이 자동 생성됩니다.")]
        [SerializeField] private AudioClip buttonThudClip;
        [SerializeField, Range(0f, 1f)] private float buttonSoundVolume = 0.42f;
        [SerializeField, Range(0f, 1f)] private float hapticAmplitude = 0.65f;
        [SerializeField, Range(0.01f, 0.2f)] private float hapticDuration = 0.055f;

        [Header("Trigger Stability")]
        [Tooltip("콜라이더 경계 미세 떨림으로 인한 중복 타격 방지 쿨다운(초)")]
        [SerializeField] private float hitCooldownSeconds = 0.055f;

        public int LaneIndex => laneIndex;

        private BoxCollider _boxCollider;
        private AudioSource _audioSource;
        private Vector3 _initialVisualLocalPos;
        private float _animElapsed = 1f;
        private bool _isAnimating;
        private double _lastHitDspTime = -10.0;

        private Renderer _visualRenderer;
        private Renderer[] _accentRailRenderers;
        private Color[] _accentRailBaseColors;
        private Color[] _accentRailBaseEmissions;
        private MaterialPropertyBlock _mpb;
        private Color _baseSurfaceColor = new Color(0.085f, 0.125f, 0.205f);
        private Color _baseEmissionColor;
        private Color _activeSurfaceFlashColor = new Color(0.26f, 0.36f, 0.50f);
        private Color _activeFlashColor = new Color(0.76f, 0.82f, 0.90f) * 0.75f;
        private float _approachGlowIntensity;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Reset()
        {
            ConfigureTrigger();
        }

        private void Awake()
        {
            ConfigureTrigger();

            _audioSource = GetComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0.65f;

            if (buttonThudClip == null)
            {
                buttonThudClip = ProceduralAudioFactory.CreateButtonThudSfx();
            }

            if (buttonVisual == null)
            {
                buttonVisual = transform;
            }
            _initialVisualLocalPos = buttonVisual.localPosition;

            _visualRenderer = buttonVisual.GetComponentInChildren<Renderer>();
            if (_visualRenderer != null)
            {
                _mpb = new MaterialPropertyBlock();
                if (_visualRenderer.sharedMaterial != null && _visualRenderer.sharedMaterial.HasProperty(BaseColorId))
                {
                    _baseSurfaceColor = _visualRenderer.sharedMaterial.GetColor(BaseColorId);
                }
                if (_visualRenderer.sharedMaterial != null && _visualRenderer.sharedMaterial.HasProperty(EmissionColorId))
                {
                    _baseEmissionColor = _visualRenderer.sharedMaterial.GetColor(EmissionColorId);
                }
                else
                {
                    _baseEmissionColor = new Color(0.18f, 0.26f, 0.38f) * 0.25f;
                }
            }

            // 전면/후면 V자 네온 레일도 함께 캐싱하여 타격·접근 시 V자 전체가 일체감 있게 점등되도록 연결
            Transform outerRail = transform.Find("PadOuterRing");
            Transform innerRail = transform.Find("PadInnerChevronRail");
            var railList = new System.Collections.Generic.List<Renderer>(2);
            if (outerRail != null && outerRail.TryGetComponent(out Renderer rOut)) railList.Add(rOut);
            if (innerRail != null && innerRail.TryGetComponent(out Renderer rIn)) railList.Add(rIn);
            _accentRailRenderers = railList.ToArray();
            _accentRailBaseColors = new Color[_accentRailRenderers.Length];
            _accentRailBaseEmissions = new Color[_accentRailRenderers.Length];
            for (int i = 0; i < _accentRailRenderers.Length; i++)
            {
                Material sm = _accentRailRenderers[i].sharedMaterial;
                _accentRailBaseColors[i] = (sm != null && sm.HasProperty(BaseColorId)) ? sm.GetColor(BaseColorId) : Color.white;
                _accentRailBaseEmissions[i] = (sm != null && sm.HasProperty(EmissionColorId)) ? sm.GetColor(EmissionColorId) : Color.cyan * 0.7f;
            }
        }

        private void ConfigureTrigger()
        {
            _boxCollider = GetComponent<BoxCollider>();
            if (_boxCollider != null)
            {
                _boxCollider.isTrigger = true;
            }

            int hitPadLayer = LayerMask.NameToLayer("HitPad");
            if (hitPadLayer >= 0)
            {
                gameObject.layer = hitPadLayer;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            // 막대기(StickController)와의 충돌만 처리
            StickController stick = other.GetComponentInParent<StickController>();
            if (stick == null) return;

            ProcessHit(stick);
        }

        /// <summary>
        /// 에디터/데스크톱 테스트용(키보드 1~6)으로 버튼 눌림을 시뮬레이션할 때 호출합니다.
        /// </summary>
        public void TriggerDebugHit()
        {
            ProcessHit(null);
        }

        private void ProcessHit(StickController stick)
        {
            double now = AudioSettings.dspTime;
            if (now - _lastHitDspTime < hitCooldownSeconds)
            {
                return;
            }

            // 역방향 백스윙(버튼 뒤에서 팔을 뺄 때 스치는 오타격) 방지 필터
            if (stick != null && stick.TipSpeed > 0.35f)
            {
                float backwardDot = Vector3.Dot(stick.TipVelocity.normalized, -transform.forward);
                if (backwardDot > 0.78f)
                {
                    return;
                }
            }

            _lastHitDspTime = now;

            // --- 1차 피드백 (노드 유무와 관계없이 상시 발동, 스윙 속도 비례 햅틱/볼륨) ---
            StartPressAnimation();

            float velocityFactor = stick != null ? Mathf.Clamp01(stick.TipSpeed / 4.2f) : 0.6f;

            if (stick != null)
            {
                float dynamicAmp = Mathf.Lerp(hapticAmplitude * 0.65f, Mathf.Min(1f, hapticAmplitude * 1.4f), velocityFactor);
                stick.SendHaptic(dynamicAmp, hapticDuration);
            }

            if (_audioSource != null && buttonThudClip != null)
            {
                float dynamicVol = Mathf.Lerp(buttonSoundVolume * 0.75f, buttonSoundVolume, velocityFactor);
                _audioSource.PlayOneShot(buttonThudClip, dynamicVol);
            }

            // --- Step 3: 판정 매니저 호출 ---
            if (judgmentManager != null)
            {
                judgmentManager.EvaluateLaneHit(laneIndex, this, stick);
            }
        }

        /// <summary>
        /// 노트가 판정 게이트 앞 1.8m 이내로 접근할 때 투명 글래스 리셉터가 선명한 아이스 시안으로 호흡하며 타이밍을 예고합니다.
        /// </summary>
        public void SetApproachGlow(float normalizedIntensity)
        {
            _approachGlowIntensity = Mathf.Clamp01(normalizedIntensity);
            if (!_isAnimating && _visualRenderer != null && _mpb != null)
            {
                _visualRenderer.GetPropertyBlock(_mpb);
                Color baseCol = Color.Lerp(_baseSurfaceColor, new Color(0.55f, 0.88f, 1.00f, 0.85f), _approachGlowIntensity * 0.65f);
                Color glow = Color.Lerp(_baseEmissionColor, new Color(0.36f, 0.82f, 1.00f) * 0.95f, _approachGlowIntensity);
                _mpb.SetColor(BaseColorId, baseCol);
                _mpb.SetColor(EmissionColorId, glow);
                _visualRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void StartPressAnimation()
        {
            _activeSurfaceFlashColor = new Color(0.45f, 0.78f, 1.00f, 0.82f);
            _activeFlashColor = new Color(0.48f, 0.86f, 1.00f) * 0.95f;
            _animElapsed = 0f;
            _isAnimating = true;
            ApplyPressVisual(1f);
        }

        /// <summary>
        /// 노트 판정 성공 시 투명 글래스 리셉터가 판정 색상(Perfect=일렉트릭 블루, Good=에메랄드 민트)으로 선명하게 점등합니다.
        /// </summary>
        public void FlashJudgment(bool isPerfect)
        {
            _activeSurfaceFlashColor = isPerfect
                ? new Color(0.36f, 0.82f, 1.00f, 0.92f)
                : new Color(0.28f, 0.94f, 0.64f, 0.88f);
            _activeFlashColor = isPerfect
                ? new Color(0.28f, 0.82f, 1.00f) * 1.55f
                : new Color(0.24f, 0.94f, 0.60f) * 1.40f;
            _animElapsed = 0f;
            _isAnimating = true;
            ApplyPressVisual(1f);
        }

        /// <summary>
        /// 해당 레일에서 노트를 놓쳤을 때(Miss) 짧은 차분한 코랄 경고 점멸을 표시합니다.
        /// </summary>
        public void FlashMiss()
        {
            _activeSurfaceFlashColor = new Color(0.65f, 0.22f, 0.24f);
            _activeFlashColor = new Color(0.88f, 0.26f, 0.24f) * 1.15f;
            _animElapsed = 0f;
            _isAnimating = true;
            if (_visualRenderer != null && _mpb != null)
            {
                _visualRenderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, _activeSurfaceFlashColor);
                _mpb.SetColor(EmissionColorId, _activeFlashColor);
                _visualRenderer.SetPropertyBlock(_mpb);
            }
        }

        private void Update()
        {
            if (!_isAnimating) return;

            _animElapsed += Time.deltaTime;
            float normalized = Mathf.Clamp01(_animElapsed / Mathf.Max(0.01f, pressAnimDuration));

            // 빠르게 푹 들어갔다(전반 25%) 부드럽게 복귀(후반 75%)
            float depthFactor = normalized < 0.25f
                ? Mathf.Lerp(0.6f, 1f, normalized / 0.25f)
                : Mathf.SmoothStep(1f, 0f, (normalized - 0.25f) / 0.75f);

            ApplyPressVisual(depthFactor);

            if (normalized >= 1f)
            {
                _isAnimating = false;
                ApplyPressVisual(0f);
            }
        }

        private void ApplyPressVisual(float depthFactor)
        {
            if (buttonVisual != null)
            {
                // 수평 V자 드럼 타격 방향에 맞춰 아래(-Y)로 경쾌하게 눌렸다 복귀 (전면 V 레일과 겹침 방지!)
                buttonVisual.localPosition = _initialVisualLocalPos + new Vector3(0f, -pressDepthZ * depthFactor, 0f);
            }

            if (_visualRenderer != null && _mpb != null)
            {
                _visualRenderer.GetPropertyBlock(_mpb);
                Color surfColor = Color.Lerp(_baseSurfaceColor, _activeSurfaceFlashColor, depthFactor);
                Color flashColor = Color.Lerp(_baseEmissionColor, _activeFlashColor, depthFactor);
                _mpb.SetColor(BaseColorId, surfColor);
                _mpb.SetColor(EmissionColorId, flashColor);
                _visualRenderer.SetPropertyBlock(_mpb);
            }

            if (_accentRailRenderers != null && _mpb != null)
            {
                for (int i = 0; i < _accentRailRenderers.Length; i++)
                {
                    Renderer rr = _accentRailRenderers[i];
                    if (rr == null) continue;
                    rr.GetPropertyBlock(_mpb);
                    _mpb.SetColor(BaseColorId, Color.Lerp(_accentRailBaseColors[i], _activeSurfaceFlashColor, depthFactor * 0.85f));
                    _mpb.SetColor(EmissionColorId, Color.Lerp(_accentRailBaseEmissions[i], _activeFlashColor, depthFactor * 0.90f));
                    rr.SetPropertyBlock(_mpb);
                }
            }
        }

        /// <summary>
        /// 에디터 셋업 스크립트에서 레일 번호, 판정 매니저, 비주얼 메시를 연결합니다.
        /// </summary>
        public void ConfigurePad(int index, JudgmentManager manager, Transform visual, AudioClip customThudClip = null)
        {
            laneIndex = Mathf.Clamp(index, 0, 5);
            judgmentManager = manager;
            buttonVisual = visual;
            if (customThudClip != null) buttonThudClip = customThudClip;
            ConfigureTrigger();
        }
    }
}
