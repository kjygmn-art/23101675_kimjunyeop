using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace VRRhythmBeat.Interaction
{
    /// <summary>
    /// 영속 XR Origin (XR Rig)의 양손 NearFarInteractor를 XRGrabInteractable 드럼스틱에
    /// 최적화하여 튜닝합니다.
    /// - Stick 레이어(Layer 6)를 Near/Far 캐스터에 자동 포함 -> 원거리/근거리 모두 그랩 가능
    /// - FarAttachMode.Near + MotionStabilizationMode.Never + useManipulationInput=false ->
    ///   그랩 시 손에 정확히 밀착 고정되어 위치·각도가 절대 틀어지지 않음
    /// - InputTriggerType.Toggle -> Grip 한 번으로 편하게 쥐고 유지(손가락 피로 방지), 다시 Grip으로 해제
    /// </summary>
    public class VRStickRigBootstrap : MonoBehaviour
    {
        [Header("Gameplay Locomotion Lock")]
        [SerializeField] private bool disableLocomotionInGame = true;

        private Transform _leftController;
        private Transform _rightController;
        private GameObject _leftTeleport;
        private GameObject _rightTeleport;
        private GameObject _locomotionRoot;
        private NearFarInteractor[] _interactors;
        private bool _isGameplayMode;

        public bool IsGameplayMode => _isGameplayMode;

        private void Awake()
        {
            ConfigureRigInteractors();
            ApplyModeState();
        }

        private void Start()
        {
            ConfigureRigInteractors();
            ApplyModeState();
        }

        private void LateUpdate()
        {
            // OpenXR/XRI 초기화 직후 컨트롤러가 비활성화되는 현상 방지
            if (_leftController != null && !_leftController.gameObject.activeSelf)
            {
                _leftController.gameObject.SetActive(true);
            }
            if (_rightController != null && !_rightController.gameObject.activeSelf)
            {
                _rightController.gameObject.SetActive(true);
            }
        }

        public void SetGameplayMode(bool isGameplay)
        {
            _isGameplayMode = isGameplay;
            if (_leftController == null || _rightController == null)
            {
                ConfigureRigInteractors();
            }

            // 게임에서 메뉴로 복귀할 때 들고 있던 그랩 스틱 선택 해제 (안전 정리)
            if (!isGameplay && _interactors != null)
            {
                XRInteractionManager mgr = FindAnyObjectByType<XRInteractionManager>();
                if (mgr != null)
                {
                    foreach (NearFarInteractor nfi in _interactors)
                    {
                        if (nfi != null && nfi.hasSelection)
                        {
                            mgr.CancelInteractorSelection((IXRSelectInteractor)nfi);
                        }
                    }
                }
            }

            ApplyModeState();
        }

        private void ApplyModeState()
        {
            if (disableLocomotionInGame)
            {
                bool allowLocomotion = !_isGameplayMode;
                if (_locomotionRoot != null) _locomotionRoot.SetActive(allowLocomotion);
                if (_leftTeleport != null) _leftTeleport.SetActive(allowLocomotion);
                if (_rightTeleport != null) _rightTeleport.SetActive(allowLocomotion);
            }
        }

        public void ConfigureRigInteractors()
        {
            GameObject xrOrigin = GameObject.Find("XR Origin (XR Rig)");
            Transform root = xrOrigin != null ? xrOrigin.transform : transform;

            XRInputModalityManager modalityMgr = root.GetComponent<XRInputModalityManager>();
            if (modalityMgr != null)
            {
                modalityMgr.enabled = false;
            }

            Transform locomotion = FindDeepChild(root, "Locomotion");
            if (locomotion != null) _locomotionRoot = locomotion.gameObject;

            _leftController = FindDeepChild(root, "Left Controller");
            _rightController = FindDeepChild(root, "Right Controller");
            if (_leftController != null)
            {
                _leftController.gameObject.SetActive(true);
                Transform tp = FindDeepChild(_leftController, "Teleport Interactor");
                if (tp != null) _leftTeleport = tp.gameObject;
            }
            if (_rightController != null)
            {
                _rightController.gameObject.SetActive(true);
                Transform tp = FindDeepChild(_rightController, "Teleport Interactor");
                if (tp != null) _rightTeleport = tp.gameObject;
            }

            // 양손 NearFarInteractor에 Stick 레이어 그랩 + 손 고정(Near) + 드리프트 방지 설정 적용
            int stickLayer = LayerMask.NameToLayer("Stick");
            int stickBit = stickLayer >= 0 ? (1 << stickLayer) : 0;

            _interactors = root.GetComponentsInChildren<NearFarInteractor>(true);
            foreach (NearFarInteractor nfi in _interactors)
            {
                if (nfi == null) continue;

                // Grip 한 번 클릭으로 스틱을 안정적으로 쥐고 스윙 (다시 클릭 시 Dock 복귀)
                nfi.selectActionTrigger = XRBaseInputInteractor.InputTriggerType.Toggle;
                // 원거리에서 그랩해도 손잡이가 손 안으로 정확히 스냅되도록 Near 모드 설정
                nfi.farAttachMode = InteractorFarAttachMode.Near;

                if (stickBit != 0)
                {
                    if (nfi.nearInteractionCaster is SphereInteractionCaster sphereCaster)
                    {
                        sphereCaster.physicsLayerMask |= stickBit;
                    }
                    if (nfi.farInteractionCaster is CurveInteractionCaster curveCaster)
                    {
                        curveCaster.raycastMask |= stickBit;
                    }
                }

                // 조이스틱 조작이나 모션 스태빌라이저로 인해 그랩한 스틱 위치가 틀어지는 현상 원천 차단
                if (nfi.interactionAttachController is InteractionAttachController attachCtrl)
                {
                    attachCtrl.useManipulationInput = false;
                    attachCtrl.motionStabilizationMode = MotionStabilizationMode.Never;
                }
            }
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
    }
}
