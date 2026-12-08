using UnityEngine;

namespace VRRhythmBeat.UI
{
    /// <summary>
    /// 애디티브 씬(01_GameStage)의 World-Space Canvas가 영속 코어 씬(00_VRCore)의
    /// XR Main Camera를 자동으로 이벤트 카메라로 바인딩하도록 보장합니다.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public class WorldCanvasCameraBinder : MonoBehaviour
    {
        private Canvas _canvas;

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            BindCamera();
        }

        private void OnEnable()
        {
            BindCamera();
        }

        private void Start()
        {
            if (_canvas != null && _canvas.worldCamera == null)
            {
                BindCamera();
            }
        }

        private void BindCamera()
        {
            if (_canvas == null) return;
            Camera cam = Camera.main;
            if (cam == null)
            {
                cam = FindAnyObjectByType<Camera>();
            }
            if (cam != null)
            {
                _canvas.worldCamera = cam;
            }
        }
    }
}
