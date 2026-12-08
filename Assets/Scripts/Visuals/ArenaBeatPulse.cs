using UnityEngine;
using VRRhythmBeat.Core;
using VRRhythmBeat.Gameplay;

namespace VRRhythmBeat.Visuals
{
    /// <summary>
    /// RhythmConductor의 dspTime(BPM 박자) 및 Fade 드롭 구간·콤보 피버에 연동하여
    /// 콕핏 아치 바, 배경 네온 링의 발광 밝기와 색상을 실시간으로 고동치게 하는 연출 컨트롤러.
    /// (MaterialPropertyBlock 사용으로 런타임 GC 및 머티리얼 인스턴스 생성 0)
    /// </summary>
    public class ArenaBeatPulse : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private JudgmentManager judgmentManager;
        [SerializeField] private Renderer[] pulsingRenderers;
        [SerializeField] private ParticleSystem[] feverParticles;

        [Header("Theme Colors (Cosmic Glass & Ice-Cyan Palette)")]
        [SerializeField] private Color verseCyanColor = new Color(0.36f, 0.82f, 1.00f);
        [SerializeField] private Color dropPurpleGoldColor = new Color(0.58f, 0.50f, 1.00f);
        [SerializeField] private Color feverGoldColor = new Color(0.98f, 0.84f, 0.46f);

        private MaterialPropertyBlock _mpb;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (pulsingRenderers == null || pulsingRenderers.Length == 0) return;

            double songPos = conductor != null ? conductor.SongPosition : Time.time;
            float bpm = (conductor != null && conductor.Beatmap != null && conductor.Beatmap.bpm > 10f)
                ? conductor.Beatmap.bpm
                : 90f;

            // 정박마다 은은하게 호흡하듯 부드럽게 감쇠하는 비트 펄스 (눈부심 방지)
            double beats = songPos * (bpm / 60.0);
            double frac = beats - System.Math.Floor(beats);
            float beatPulse = Mathf.Exp(-(float)frac * 4.5f);

            // Fade의 Drop 1 (80~122.67s) / Drop 2 (176~240s) 구간 자동 인식
            bool isDropSection = (songPos >= 79.8 && songPos <= 122.8) || (songPos >= 175.8 && songPos <= 240.2);

            int combo = judgmentManager != null ? judgmentManager.Combo : 0;
            Color themeColor;
            if (combo >= 50)
            {
                // 하이퍼 피버에서도 눈이 피로하지 않도록 따뜻한 샴페인 골드 <-> 황혼 하늘 사이만 부드럽게 호흡
                float wave = Mathf.Sin((float)(songPos * 1.1)) * 0.5f + 0.5f;
                themeColor = Color.Lerp(verseCyanColor, feverGoldColor, 0.55f + wave * 0.45f);
            }
            else if (combo >= 20)
            {
                themeColor = Color.Lerp(verseCyanColor, feverGoldColor, isDropSection ? 0.75f : 0.48f);
            }
            else
            {
                themeColor = isDropSection ? dropPurpleGoldColor : verseCyanColor;
            }

            // 눈부심을 막기 위한 저자극 은은한 발광 강도 (호흡형)
            float intensity = (isDropSection ? 0.56f : 0.40f) + beatPulse * (isDropSection ? 0.30f : 0.20f);
            Color emission = themeColor * intensity;

            for (int i = 0; i < pulsingRenderers.Length; i++)
            {
                Renderer r = pulsingRenderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, Color.Lerp(Color.white, themeColor, 0.7f));
                _mpb.SetColor(EmissionColorId, emission);
                r.SetPropertyBlock(_mpb);
            }

            // 콤보 피버(20+ / 50+) 연동 좌우 상승 보케 파티클 강도 조절
            if (feverParticles != null && feverParticles.Length > 0)
            {
                float targetRate = combo >= 50 ? 12f : (combo >= 20 ? 5.5f : (isDropSection ? 3.0f : 0f));
                Color particleCol = combo >= 50
                    ? new Color(1.00f, 0.88f, 0.50f, 0.62f)
                    : new Color(0.52f, 0.84f, 1.00f, 0.48f);

                for (int i = 0; i < feverParticles.Length; i++)
                {
                    ParticleSystem fps = feverParticles[i];
                    if (fps == null) continue;
                    var em = fps.emission;
                    em.rateOverTime = targetRate;
                    var m = fps.main;
                    m.startColor = particleCol;
                }
            }
        }

        public void Configure(RhythmConductor rhythmConductor, JudgmentManager manager, Renderer[] targets, ParticleSystem[] feverFx = null)
        {
            conductor = rhythmConductor;
            judgmentManager = manager;
            pulsingRenderers = targets;
            feverParticles = feverFx;
        }
    }
}
