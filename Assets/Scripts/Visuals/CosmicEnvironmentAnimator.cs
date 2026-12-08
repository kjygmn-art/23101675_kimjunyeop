using UnityEngine;

namespace VRRhythmBeat.Visuals
{
    /// <summary>
    /// 우주 은하수 하이웨이(Cosmic Galaxy Highway)의 4K 성운 스카이박스 느린 공전 및
    /// 허공에 떠 있는 발광 성간 크리스탈·행성 고리의 부드러운 부유/자전 애니메이션을 제어합니다.
    /// (런타임 GC 할당 0)
    /// </summary>
    public class CosmicEnvironmentAnimator : MonoBehaviour
    {
        [Header("Skybox Slow Cosmic Rotation")]
        [SerializeField] private float skyboxRotationSpeedDeg = 0.65f;

        [Header("Floating Cosmic Crystals")]
        [SerializeField] private Transform[] floatingCrystals;
        [SerializeField] private float floatAmplitude = 0.35f;
        [SerializeField] private float floatSpeed = 0.75f;
        [SerializeField] private float spinSpeedDeg = 11f;

        [Header("Distant Ringed Planet")]
        [SerializeField] private Transform planetTransform;
        [SerializeField] private float planetSpinSpeedDeg = 1.8f;

        private Vector3[] _basePositions;
        private float[] _phases;
        private static readonly int RotationId = Shader.PropertyToID("_Rotation");

        private void Awake()
        {
            CacheCrystalBases();
        }

        private void CacheCrystalBases()
        {
            if (floatingCrystals == null) return;
            _basePositions = new Vector3[floatingCrystals.Length];
            _phases = new float[floatingCrystals.Length];
            for (int i = 0; i < floatingCrystals.Length; i++)
            {
                if (floatingCrystals[i] != null)
                {
                    _basePositions[i] = floatingCrystals[i].localPosition;
                }
                _phases[i] = i * 1.17f;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float t = Time.time;

            // 1) 4K 은하수 스카이박스 느린 우주 회전
            Material sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty(RotationId))
            {
                float cur = sky.GetFloat(RotationId);
                sky.SetFloat(RotationId, (cur + skyboxRotationSpeedDeg * dt) % 360f);
            }

            // 2) 부유 발광 성간 크리스탈 부드러운 상하 유영 및 자전
            if (floatingCrystals != null && _basePositions != null)
            {
                for (int i = 0; i < floatingCrystals.Length; i++)
                {
                    Transform tr = floatingCrystals[i];
                    if (tr == null) continue;
                    float yOff = Mathf.Sin(t * floatSpeed + _phases[i]) * floatAmplitude;
                    Vector3 bp = _basePositions[i];
                    tr.localPosition = new Vector3(bp.x, bp.y + yOff, bp.z);
                    tr.Rotate(0f, spinSpeedDeg * dt * ((i % 2 == 0) ? 1f : -0.8f), 0f, Space.Self);
                }
            }

            // 3) 원경 토성 고리 행성 느린 자전
            if (planetTransform != null)
            {
                planetTransform.Rotate(0f, planetSpinSpeedDeg * dt, 0f, Space.Self);
            }
        }

        public void Configure(Transform[] crystals, Transform planet)
        {
            floatingCrystals = crystals;
            planetTransform = planet;
            CacheCrystalBases();
        }
    }
}
