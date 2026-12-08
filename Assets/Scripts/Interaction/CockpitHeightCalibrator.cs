using UnityEngine;

namespace VRRhythmBeat.Interaction
{
    /// <summary>
    /// 플레이어의 HMD 눈높이(서 있거나 앉아 있는 자세 모두 포함)를 자동으로 감지하여
    /// 6레일 반원 콕핏 전체 높이를 가장 편안한 타격 높이로 보정합니다.
    /// </summary>
    public class CockpitHeightCalibrator : MonoBehaviour
    {
        [Tooltip("표준 성인 서 있는 눈높이 기준값(m)")]
        [SerializeField] private float referenceEyeHeight = 1.60f;

        [Tooltip("눈높이 차이를 콕핏 Y 오프셋에 반영하는 비율")]
        [SerializeField, Range(0.4f, 1.0f)] private float heightFollowRatio = 0.72f;

        [SerializeField] private float autoCalibrateDelay = 0.35f;
        [SerializeField] private bool autoCalibrateOnStart = true;

        private float _timer;
        private bool _calibrated;

        private void Start()
        {
            _timer = autoCalibrateDelay;
            _calibrated = !autoCalibrateOnStart;
        }

        private void Update()
        {
            if (_calibrated) return;

            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                _calibrated = true;
                RecalibrateToCurrentHeadHeight();
            }
        }

        /// <summary>
        /// 현재 HMD 카메라 눈높이를 읽어 콕핏 아치 높이를 즉시 재보정합니다. (일시정지 메뉴에서도 호출 가능)
        /// </summary>
        public void RecalibrateToCurrentHeadHeight()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            float eyeY = cam.transform.position.y;
            // 에디터 무헤드셋 테스트 등 비정상적인 0 높이일 때는 기본 높이 유지
            if (eyeY < 0.75f || eyeY > 2.35f) return;

            float clampedEye = Mathf.Clamp(eyeY, 1.05f, 2.05f);
            float offsetY = (clampedEye - referenceEyeHeight) * heightFollowRatio;
            offsetY = Mathf.Clamp(offsetY, -0.26f, 0.18f);

            Vector3 pos = transform.position;
            pos.y = offsetY;
            transform.position = pos;
        }
    }
}
