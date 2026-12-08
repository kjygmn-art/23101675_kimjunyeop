using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace VRRhythmBeat.Interaction
{
    /// <summary>
    /// XRGrabInteractable(그랩 컴포넌트) 기반 VR 드럼스틱 컨트롤러.
    /// - 고정 GripAttachPoint + useDynamicAttach=false + MovementType.Instantaneous로
    ///   잡는 순간 손목 각도에 1:1 고정되어 위치/각도 틀어짐(드리프트)을 원천 차단합니다.
    /// - 손을 놓으면 바닥에 떨어지지 않고 플레이어 허리 앞 StickDock으로 부드럽게 복귀합니다.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider))]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(XRGrabInteractable))]
    public class StickController : MonoBehaviour
    {
        public enum HandSide
        {
            Left,
            Right
        }

        [Header("Hand & Haptics (XRI 3.x)")]
        [SerializeField] private HandSide handSide = HandSide.Right;
        [SerializeField] private HapticImpulsePlayer hapticImpulsePlayer;
        [SerializeField] private Transform gripAttachPoint;

        [Header("Dock & Visuals")]
        [SerializeField] private Transform dockAnchor;
        [SerializeField] private Color stickGlowColor = new Color(0.28f, 0.82f, 1.0f);
        [SerializeField] private float dockReturnSpeed = 10f;
        [SerializeField] private float tipLocalZ = 0.73f;

        public HandSide Side => handSide;
        public bool IsGrabbed => _isGrabbed;
        public float TipSpeed { get; private set; }
        public Vector3 TipVelocity { get; private set; }

        private CapsuleCollider _capsuleCollider;
        private Rigidbody _rigidbody;
        private XRGrabInteractable _grabInteractable;
        private TrailRenderer _trailRenderer;
        private GameObject _hiddenControllerVisual;
        private Vector3 _prevTipWorldPos;
        private bool _hasPrevTip;
        private bool _isGrabbed;

        private void Reset()
        {
            ConfigurePhysicsAndGrab();
        }

        private void Awake()
        {
            ConfigurePhysicsAndGrab();
            ApplyStickTint(stickGlowColor);
            EnsureTrail(stickGlowColor);
        }

        private void OnEnable()
        {
            if (_grabInteractable != null)
            {
                _grabInteractable.selectEntered.AddListener(HandleSelectEntered);
                _grabInteractable.selectExited.AddListener(HandleSelectExited);
            }
        }

        private void OnDisable()
        {
            if (_grabInteractable != null)
            {
                _grabInteractable.selectEntered.RemoveListener(HandleSelectEntered);
                _grabInteractable.selectExited.RemoveListener(HandleSelectExited);
            }

            RestoreHiddenControllerVisual();
        }

        private void LateUpdate()
        {
            // 잡고 있지 않을 때는 눈높이 StickDock에서 은은하게 부유하며 그랩을 유도 (낙하/분실 방지)
            if (!_isGrabbed && dockAnchor != null)
            {
                float phase = handSide == HandSide.Left ? 0f : 1.1f;
                Vector3 bobOffset = Vector3.up * (Mathf.Sin(Time.time * 2.2f + phase) * 0.015f);
                float t = 1f - Mathf.Exp(-dockReturnSpeed * Time.deltaTime);
                transform.position = Vector3.Lerp(transform.position, dockAnchor.position + bobOffset, t);
                transform.rotation = Quaternion.Slerp(transform.rotation, dockAnchor.rotation, t);
            }

            Vector3 currentTip = transform.TransformPoint(new Vector3(0f, 0f, tipLocalZ));
            if (_hasPrevTip && Time.deltaTime > 1e-5f)
            {
                Vector3 rawVel = (currentTip - _prevTipWorldPos) / Time.deltaTime;
                TipVelocity = Vector3.Lerp(TipVelocity, rawVel, 0.55f);
                TipSpeed = TipVelocity.magnitude;
            }
            _prevTipWorldPos = currentTip;
            _hasPrevTip = true;
        }

        private void HandleSelectEntered(SelectEnterEventArgs args)
        {
            _isGrabbed = true;
            ConfigurePhysicsOnly();

            Transform interactorTr = args.interactorObject?.transform;
            if (interactorTr != null)
            {
                // 잡은 컨트롤러가 왼손인지 오른손인지 자동 판별해 햅틱 연결
                Transform rootCtrl = FindControllerRoot(interactorTr);
                if (rootCtrl != null)
                {
                    if (rootCtrl.name.IndexOf("Left", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        handSide = HandSide.Left;
                    }
                    else if (rootCtrl.name.IndexOf("Right", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        handSide = HandSide.Right;
                    }

                    hapticImpulsePlayer = rootCtrl.GetComponentInChildren<HapticImpulsePlayer>(true);
                    HideControllerVisualWhileGrabbed(rootCtrl);
                }
                else
                {
                    hapticImpulsePlayer = interactorTr.GetComponentInParent<HapticImpulsePlayer>(true);
                }
            }

            if (_trailRenderer != null)
            {
                _trailRenderer.Clear();
                _trailRenderer.emitting = true;
            }

            SendHaptic(0.35f, 0.06f);
        }

        private void HandleSelectExited(SelectExitEventArgs args)
        {
            _isGrabbed = false;
            ConfigurePhysicsOnly();
            RestoreHiddenControllerVisual();

            if (_trailRenderer != null)
            {
                _trailRenderer.emitting = false;
            }
        }

        private void ConfigurePhysicsAndGrab()
        {
            ConfigurePhysicsOnly();

            _grabInteractable = GetComponent<XRGrabInteractable>();
            if (_grabInteractable != null)
            {
                if (gripAttachPoint == null)
                {
                    gripAttachPoint = transform.Find("GripAttachPoint");
                }

                if (gripAttachPoint != null)
                {
                    _grabInteractable.attachTransform = gripAttachPoint;
                }

                // 위치/각도 틀어짐 원천 차단 핵심 설정:
                // 1) useDynamicAttach = false -> 항상 손잡이 중심 GripAttachPoint에 정확히 스냅
                // 2) MovementType.Instantaneous -> 빠른 드럼 스윙에도 지연·드리프트 0
                // 3) smoothPosition/Rotation = false -> 손 움직임과 1:1 즉각 동기화
                _grabInteractable.useDynamicAttach = false;
                _grabInteractable.matchAttachPosition = true;
                _grabInteractable.matchAttachRotation = true;
                _grabInteractable.movementType = XRBaseInteractable.MovementType.Instantaneous;
                _grabInteractable.trackPosition = true;
                _grabInteractable.trackRotation = true;
                _grabInteractable.smoothPosition = false;
                _grabInteractable.smoothRotation = false;
                _grabInteractable.throwOnDetach = false;
                _grabInteractable.forceGravityOnDetach = false;
                _grabInteractable.retainTransformParent = false;
            }
        }

        private void ConfigurePhysicsOnly()
        {
            _capsuleCollider = GetComponent<CapsuleCollider>();
            if (_capsuleCollider != null)
            {
                _capsuleCollider.isTrigger = false;
            }

            _rigidbody = GetComponent<Rigidbody>();
            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = true;
                _rigidbody.useGravity = false;
                _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
                _rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            }

            int stickLayer = LayerMask.NameToLayer("Stick");
            if (stickLayer >= 0)
            {
                gameObject.layer = stickLayer;
            }
        }

        private void HideControllerVisualWhileGrabbed(Transform controllerRoot)
        {
            RestoreHiddenControllerVisual();
            Transform visual = FindDeepChild(controllerRoot, handSide == HandSide.Left ? "Left Controller Visual" : "Right Controller Visual");
            if (visual == null)
            {
                visual = FindDeepChild(controllerRoot, handSide == HandSide.Left ? "XR Controller Left" : "XR Controller Right");
            }
            if (visual != null && visual.gameObject.activeSelf)
            {
                _hiddenControllerVisual = visual.gameObject;
                _hiddenControllerVisual.SetActive(false);
            }
        }

        private void RestoreHiddenControllerVisual()
        {
            if (_hiddenControllerVisual != null)
            {
                _hiddenControllerVisual.SetActive(true);
                _hiddenControllerVisual = null;
            }
        }

        private static Transform FindControllerRoot(Transform tr)
        {
            Transform cur = tr;
            while (cur != null)
            {
                if (cur.name == "Left Controller" || cur.name == "Right Controller")
                {
                    return cur;
                }
                cur = cur.parent;
            }
            return null;
        }

        private static Transform FindDeepChild(Transform parent, string targetName)
        {
            if (parent == null) return null;
            foreach (Transform child in parent)
            {
                if (child.name == targetName) return child;
                Transform found = FindDeepChild(child, targetName);
                if (found != null) return found;
            }
            return null;
        }

        private void ApplyStickTint(Color glowColor)
        {
            // 새 PrecisionEnergySaber 이중 플라즈마 블레이드 우선 틴팅 (+ 구버전 폴백 유지)
            Transform saberRoot = transform.Find("PrecisionEnergySaber");
            if (saberRoot != null)
            {
                TintPart(saberRoot.Find("BladeInnerCore"), glowColor, 0.35f, 1.55f);
                TintPart(saberRoot.Find("BladeInnerTip"), glowColor, 0.35f, 1.55f);
                TintPart(saberRoot.Find("EmitterLedRing"), glowColor, 0.55f, 1.65f);
                TintAuraPart(saberRoot.Find("BladeOuterAura"), glowColor, 0.28f);
                TintAuraPart(saberRoot.Find("BladeOuterTipAura"), glowColor, 0.28f);
                return;
            }

            TintPart(transform.Find("RodMesh"), glowColor, 0.55f, 1.45f);
            TintPart(transform.Find("RodTipCap"), glowColor, 0.55f, 1.45f);
            TintPart(transform.Find("GuardRing"), glowColor, 0.55f, 1.45f);
        }

        private static void TintPart(Transform part, Color glowColor, float baseBlend, float emissionMul)
        {
            if (part == null) return;
            Renderer r = part.GetComponent<Renderer>();
            if (r == null) return;

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", Color.Lerp(Color.white, glowColor, baseBlend));
            mpb.SetColor("_EmissionColor", glowColor * emissionMul);
            r.SetPropertyBlock(mpb);
        }

        private static void TintAuraPart(Transform part, Color glowColor, float alpha)
        {
            if (part == null) return;
            Renderer r = part.GetComponent<Renderer>();
            if (r == null) return;

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", new Color(glowColor.r, glowColor.g, glowColor.b, alpha));
            r.SetPropertyBlock(mpb);
        }

        private void EnsureTrail(Color glowColor)
        {
            // 프리팹(RodTipCap)에 이미 구성된 URP Transparent/Additive TrailRenderer를 우선 재사용해 이중 트레일 버그 차단
            _trailRenderer = GetComponentInChildren<TrailRenderer>(true);
            if (_trailRenderer == null)
            {
                Transform tip = transform.Find("RodTipCap") ?? transform.Find("StickTip");
                if (tip == null)
                {
                    GameObject tipObj = new GameObject("StickTip");
                    tip = tipObj.transform;
                    tip.SetParent(transform, false);
                    tip.localPosition = new Vector3(0f, 0f, tipLocalZ);
                }
                _trailRenderer = tip.gameObject.AddComponent<TrailRenderer>();
            }

            _trailRenderer.time = 0.13f;
            _trailRenderer.minVertexDistance = 0.012f;
            _trailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trailRenderer.receiveShadows = false;
            _trailRenderer.emitting = _isGrabbed;

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.Lerp(Color.white, glowColor, 0.35f), 0f), new GradientColorKey(glowColor, 1f) },
                new[] { new GradientAlphaKey(0.68f, 0f), new GradientAlphaKey(0.28f, 0.45f), new GradientAlphaKey(0f, 1f) });
            _trailRenderer.colorGradient = grad;
        }

        public void SendHaptic(float amplitude, float duration)
        {
            if (hapticImpulsePlayer == null)
            {
                hapticImpulsePlayer = GetComponentInParent<HapticImpulsePlayer>(true);
            }

            if (hapticImpulsePlayer != null)
            {
                hapticImpulsePlayer.SendHapticImpulse(
                    Mathf.Clamp01(amplitude),
                    Mathf.Max(0.01f, duration));
            }
        }

        public void ConfigureHand(HandSide side, HapticImpulsePlayer player)
        {
            handSide = side;
            hapticImpulsePlayer = player;
            ConfigurePhysicsAndGrab();
        }

        public void ConfigureGrabStick(HandSide side, Transform attachPoint, Transform dock, Color glowColor)
        {
            handSide = side;
            gripAttachPoint = attachPoint;
            dockAnchor = dock;
            stickGlowColor = glowColor;
            ConfigurePhysicsAndGrab();
        }
    }
}
