using UnityEngine;

namespace VRRhythmBeat.Visuals
{
    /// <summary>
    /// Alan Walker - Fade (NCS Circle Spectrum) 영상에서 영감을 받은
    /// 눈이 편안한 저눈부심(Low-Glare) 오디오 반응형 원형 스펙트럼 비주얼라이저.
    /// - AudioListener.GetSpectrumData를 부드럽게 감쇠(Smoothing)하여 번쩍임/눈 피로 없이
    ///   물결치듯 반응하며, 음악이 멈춘 로비에서도 은은한 호흡 파동을 유지합니다.
    /// </summary>
    public class NCSCircleSpectrumVisualizer : MonoBehaviour
    {
        [Header("Spectrum Bars (Radial Array)")]
        [SerializeField] private Transform[] barTransforms;
        [SerializeField] private float innerRadius = 4.1f;
        [SerializeField] private float baseBarLength = 0.16f;
        [SerializeField] private float maxBarExtension = 1.45f;
        [SerializeField] private float barWidth = 0.12f;

        [Header("Eye-Friendly Smoothing")]
        [SerializeField] private float riseSpeed = 10f;
        [SerializeField] private float fallSpeed = 4.2f;
        [SerializeField] private float spectrumGain = 9.5f;

        [Header("Subtle Breathing Ring")]
        [SerializeField] private Transform coreRingTransform;
        [SerializeField] private float slowRotateSpeed = 3.2f;

        private readonly float[] _spectrum = new float[64];
        private float[] _smoothedValues;

        private void Awake()
        {
            if (barTransforms != null)
            {
                _smoothedValues = new float[barTransforms.Length];
            }
        }

        private void Update()
        {
            if (barTransforms == null || barTransforms.Length == 0) return;
            if (_smoothedValues == null || _smoothedValues.Length != barTransforms.Length)
            {
                _smoothedValues = new float[barTransforms.Length];
            }

            // 현재 재생 중인 모든 오디오(곡 선택 미리듣기 + 인게임 BGM)의 스펙트럼을 자동 수집
            AudioListener.GetSpectrumData(_spectrum, 0, FFTWindow.BlackmanHarris);

            int count = barTransforms.Length;
            float time = Time.time;
            float bassEnergy = (_spectrum[1] + _spectrum[2] + _spectrum[3]) * 0.333f;

            for (int i = 0; i < count; i++)
            {
                Transform bar = barTransforms[i];
                if (bar == null) continue;

                // 좌우 대칭 원형 스펙트럼 분포 (저음은 상단/하단, 중·고음은 측면으로 부드럽게 배치)
                int half = count / 2;
                int mirrorIdx = i < half ? i : (count - 1 - i);
                float freqFrac = mirrorIdx / (float)Mathf.Max(1, half - 1);
                int bin = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1f, 26f, freqFrac * freqFrac)), 1, _spectrum.Length - 1);

                // 로그 압축으로 급격한 스파이크(눈부심) 완화
                float raw = _spectrum[bin] * spectrumGain;
                float audioTarget = Mathf.Clamp01(Mathf.Log10(1f + raw * 12f) * 0.72f);

                // 음악이 없는 로비에서도 잔잔하게 살아 숨쉬는 미세 파동
                float idleWave = (Mathf.Sin(time * 1.4f + i * 0.35f) * 0.5f + 0.5f) * 0.14f;
                float target = Mathf.Max(idleWave, audioTarget);

                float speed = target > _smoothedValues[i] ? riseSpeed : fallSpeed;
                _smoothedValues[i] = Mathf.Lerp(_smoothedValues[i], target, 1f - Mathf.Exp(-speed * Time.deltaTime));

                float len = baseBarLength + _smoothedValues[i] * maxBarExtension;

                float angle = (i / (float)count) * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0f);
                bar.localPosition = dir * (innerRadius + len * 0.5f);
                bar.localScale = new Vector3(barWidth, len, barWidth * 0.75f);
            }

            // 아주 천천히 회전하며 살아있는 공간감 제공 (멀미 없는 초저속 3°/s)
            transform.Rotate(0f, 0f, slowRotateSpeed * Time.deltaTime, Space.Self);

            if (coreRingTransform != null)
            {
                float ringPulse = 1f + Mathf.Clamp01(bassEnergy * 8f) * 0.035f;
                coreRingTransform.localScale = Vector3.Lerp(
                    coreRingTransform.localScale,
                    Vector3.one * ringPulse,
                    1f - Mathf.Exp(-6f * Time.deltaTime));
            }
        }

        public void Configure(Transform[] bars, Transform coreRing, float radius, float baseLen, float maxExt, float width)
        {
            barTransforms = bars;
            coreRingTransform = coreRing;
            innerRadius = radius;
            baseBarLength = baseLen;
            maxBarExtension = maxExt;
            barWidth = width;
        }
    }
}
