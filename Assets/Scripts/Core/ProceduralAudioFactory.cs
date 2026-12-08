using UnityEngine;

namespace VRRhythmBeat.Core
{
    /// <summary>
    /// 외부 오디오 에셋(.mp3/.wav)이 아직 연결되지 않았을 때도 즉시 테스트·시연할 수 있도록
    /// 파헬벨의 캐논(Canon in D) BGM과 1차/2차 효과음을 프로시저럴 AudioClip으로 생성합니다.
    /// Inspector에 실제 음원 파일을 넣으면 해당 음원이 최우선 사용됩니다.
    /// </summary>
    public static class ProceduralAudioFactory
    {
        private const int SampleRate = 44100;

        /// <summary>
        /// 90 BPM 캐논(Canon in D) 화성(D-A-Bm-F#m-G-D-G-A)에 맞춘 신스 BGM을 생성합니다.
        /// BeatmapData.PopulateCanonInDSample()의 박자와 1:1 정확히 동기화됩니다.
        /// </summary>
        public static AudioClip CreateCanonInDBgm(float bpm = 90f)
        {
            double beatSec = 60.0 / bpm;
            int totalBeats = 72; // 4박 예비박 + 64박 본곡 + 4박 여운
            int totalSamples = Mathf.CeilToInt((float)(totalBeats * beatSec * SampleRate));
            float[] data = new float[totalSamples];

            // 캐논 8코드 베이스 주파수 (D3, A2, B2, F#2, G2, D2, G2, A2)
            float[] bassFreqs = { 146.83f, 110.00f, 123.47f, 92.50f, 98.00f, 73.42f, 98.00f, 110.00f };
            // 캐논 대표 멜로디 주파수 (F#5, E5, D5, C#5, B4, A4, B4, C#5)
            float[] leadFreqs = { 739.99f, 659.25f, 587.33f, 554.37f, 493.88f, 440.00f, 493.88f, 554.37f };
            // 아르페지오 화음 (각 코드의 3음/5음)
            float[] arpFreqs = { 587.33f, 440.00f, 493.88f, 369.99f, 392.00f, 293.66f, 392.00f, 440.00f };

            double leadInSec = 4.0 * beatSec;

            // 1) 예비박(4박) 부드러운 메트로놈 카운트인
            for (int b = 0; b < 4; b++)
            {
                AddPluckTone(data, b * beatSec, 0.08, b == 0 ? 880f : 660f, 0.22f);
            }

            // 2) 본곡 4개 섹션 (총 64박 = 16마디 = 캐논 8코드 x 4사이클)
            for (int cycle = 0; cycle < 4; cycle++)
            {
                double cycleStart = leadInSec + cycle * 16.0 * beatSec;

                for (int chord = 0; chord < 8; chord++)
                {
                    double chordStart = cycleStart + chord * 2.0 * beatSec;
                    float bass = bassFreqs[chord];
                    float lead = leadFreqs[chord];
                    float arp = arpFreqs[chord];

                    // 모든 사이클: 따뜻한 첼로풍 베이스 지속음 (2박)
                    AddWarmPad(data, chordStart, 2.0 * beatSec, bass, 0.22f);
                    // 매 박자마다 은은한 리듬 펄스
                    AddPluckTone(data, chordStart, 0.25, bass * 2f, 0.14f);
                    AddPluckTone(data, chordStart + beatSec, 0.20, arp, 0.10f);

                    // 사이클 1 이상: 메인 캐논 멜로디
                    if (cycle >= 1)
                    {
                        AddPluckTone(data, chordStart, 1.8 * beatSec, lead, 0.20f);
                    }

                    // 사이클 2 이상: 8분음표 캐논 아르페지오
                    if (cycle >= 2)
                    {
                        for (int step = 0; step < 4; step++)
                        {
                            double t = chordStart + step * 0.5 * beatSec;
                            float freq = (step % 2 == 0) ? lead : arp * 1.5f;
                            AddPluckTone(data, t, 0.35 * beatSec, freq, 0.12f);
                        }
                    }

                    // 사이클 3 (클라이맥스): 옥타브 하모니 추가
                    if (cycle >= 3)
                    {
                        AddPluckTone(data, chordStart, 0.9 * beatSec, lead * 2f, 0.10f);
                        AddPluckTone(data, chordStart + beatSec, 0.9 * beatSec, arp * 2f, 0.10f);
                    }
                }
            }

            // 3) 피날레 D 메이저 화음 (D4 + F#4 + A4 + D5)
            double finaleStart = leadInSec + 64.0 * beatSec;
            AddWarmPad(data, finaleStart, 3.5 * beatSec, 293.66f, 0.18f);
            AddWarmPad(data, finaleStart, 3.5 * beatSec, 369.99f, 0.14f);
            AddWarmPad(data, finaleStart, 3.5 * beatSec, 440.00f, 0.14f);
            AddPluckTone(data, finaleStart, 3.5 * beatSec, 587.33f, 0.20f);

            // 소프트 클리핑 방지 정규화
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = Mathf.Clamp(data[i], -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create("Procedural_CanonInD_90BPM", totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// 1차 피드백용: 주황색 버튼을 막대기로 쳤을 때 나는 짧고 둔탁한 물리 타격음.
        /// </summary>
        public static AudioClip CreateButtonThudSfx()
        {
            int samples = Mathf.CeilToInt(0.085f * SampleRate);
            float[] data = new float[samples];

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 48f);
                float freq = Mathf.Lerp(175f, 68f, t / 0.085f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t);
                float click = Mathf.Sin(2f * Mathf.PI * 520f * t) * Mathf.Exp(-t * 140f) * 0.35f;
                data[i] = (tone * 0.75f + click) * env * 0.7f;
            }

            AudioClip clip = AudioClip.Create("Procedural_ButtonThud", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// 2차 피드백용: Perfect/Good 판정 성공 시 나는 맑고 경쾌한 전자음.
        /// </summary>
        public static AudioClip CreateNoteHitChimeSfx(bool isPerfect)
        {
            float duration = isPerfect ? 0.22f : 0.16f;
            int samples = Mathf.CeilToInt(duration * SampleRate);
            float[] data = new float[samples];

            float f1 = isPerfect ? 1046.50f : 783.99f; // C6 (Perfect) vs G5 (Good)
            float f2 = isPerfect ? 1567.98f : 1174.66f; // G6 vs D6

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.005f);
                float env = attack * Mathf.Exp(-t * (isPerfect ? 14f : 19f));
                float wave = Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.65f
                           + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.35f;
                data[i] = wave * env * 0.65f;
            }

            AudioClip clip = AudioClip.Create(isPerfect ? "Procedural_PerfectChime" : "Procedural_GoodChime", samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// 로비 화면의 공허함을 없애는 잔잔하고 따뜻한 24초 심리스 루프 트와일라잇 앰비언트 BGM을 생성합니다.
        /// (Fade와 어울리는 F#m7 - Dmaj7 - Aadd9 - E6 화성 패드 + 은은한 벨 아르페지오 + 부드러운 파도/바람결)
        /// </summary>
        public static AudioClip CreateTwilightLobbyAmbientBgm()
        {
            const float loopSeconds = 24f;
            int totalSamples = Mathf.CeilToInt(loopSeconds * SampleRate);
            float[] left = new float[totalSamples];
            float[] right = new float[totalSamples];

            // 4개 잔잔한 황혼 코드 (각 6초씩 = 24초 완벽 루프)
            float[][] chords =
            {
                new[] { 185.00f, 220.00f, 277.18f, 329.63f }, // F#m7 (F#3, A3, C#4, E4)
                new[] { 146.83f, 220.00f, 277.18f, 369.99f }, // Dmaj7 (D3, A3, C#4, F#4)
                new[] { 220.00f, 277.18f, 329.63f, 493.88f }, // Aadd9 (A3, C#4, E4, B4)
                new[] { 164.81f, 246.94f, 329.63f, 415.30f }  // E6/Emaj (E3, B3, E4, G#4)
            };

            // 은은한 멜로디 벨 아르페지오 시퀀스 (1.5초 간격)
            float[] bellNotes =
            {
                554.37f, 659.25f, 440.00f, 369.99f, // F#m7
                554.37f, 440.00f, 739.99f, 659.25f, // Dmaj7
                659.25f, 554.37f, 493.88f, 440.00f, // Aadd9
                493.88f, 415.30f, 329.63f, 440.00f  // E
            };

            const float chordDur = 6.0f;
            for (int c = 0; c < chords.Length; c++)
            {
                float cStart = c * chordDur;
                int startIdx = Mathf.FloorToInt(cStart * SampleRate);
                int endIdx = Mathf.Min(totalSamples, Mathf.FloorToInt((cStart + chordDur) * SampleRate));

                // 부드러운 저음 서브 베이스 + 스테레오 디튠 웜 패드
                float bassFreq = chords[c][0] * 0.5f;
                for (int i = startIdx; i < endIdx; i++)
                {
                    float localT = (i - startIdx) / (float)SampleRate;
                    float globalT = i / (float)SampleRate;
                    float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(localT / 1.4f));
                    float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((chordDur - localT) / 1.6f));
                    float breath = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 0.25f * globalT);
                    float env = fadeIn * fadeOut * breath;

                    float bass = Mathf.Sin(2f * Mathf.PI * bassFreq * globalT) * 0.20f;
                    float padL = bass;
                    float padR = bass;

                    for (int n = 0; n < chords[c].Length; n++)
                    {
                        float f = chords[c][n];
                        // 미세 디튠으로 풍성하고 따뜻한 스테레오 패드 질감 생성
                        float wL = Mathf.Sin(2f * Mathf.PI * (f * 0.9985f) * globalT) * 0.78f
                                 + Mathf.Sin(2f * Mathf.PI * (f * 2.001f) * globalT) * 0.14f;
                        float wR = Mathf.Sin(2f * Mathf.PI * (f * 1.0015f) * globalT) * 0.78f
                                 + Mathf.Sin(2f * Mathf.PI * (f * 1.999f) * globalT) * 0.14f;
                        padL += wL * 0.135f;
                        padR += wR * 0.135f;
                    }

                    left[i] += padL * env;
                    right[i] += padR * env;
                }
            }

            // 잔잔한 트와일라잇 로즈/벨 아르페지오 (좌우 은은하게 패닝)
            for (int b = 0; b < bellNotes.Length; b++)
            {
                float startSec = b * 1.5f + 0.35f;
                float freq = bellNotes[b];
                float pan = (b % 2 == 0) ? 0.38f : 0.62f;
                int startIdx = Mathf.FloorToInt(startSec * SampleRate);
                int noteSamples = Mathf.FloorToInt(2.6f * SampleRate);

                for (int k = 0; k < noteSamples; k++)
                {
                    int idx = (startIdx + k) % totalSamples; // 루프 끝에서 시작점으로 잔향이 자연스럽게 이어짐
                    float t = k / (float)SampleRate;
                    float attack = Mathf.Clamp01(t / 0.025f);
                    float decay = Mathf.Exp(-t * 2.2f);
                    float shimmer = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.76f
                                  + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.18f * Mathf.Exp(-t * 3.5f)
                                  + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.06f * Mathf.Exp(-t * 6.0f);
                    float sample = shimmer * attack * decay * 0.15f;
                    left[idx] += sample * (1f - pan);
                    right[idx] += sample * pan;
                }
            }

            // 아주 은은한 밤바다 바람결 (저역 필터 노이즈 — 거슬림 없는 벨벳 텍스처)
            System.Random rng = new System.Random(20141119);
            float lpL = 0f, lpR = 0f;
            float maxAbs = 0.001f;
            for (int i = 0; i < totalSamples; i++)
            {
                float globalT = i / (float)SampleRate;
                float oceanSwell = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * (globalT / 12f));
                float nL = (float)(rng.NextDouble() * 2.0 - 1.0);
                float nR = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpL = lpL * 0.965f + nL * 0.035f;
                lpR = lpR * 0.965f + nR * 0.035f;

                left[i] += lpL * 0.045f * oceanSwell;
                right[i] += lpR * 0.045f * oceanSwell;

                float absL = Mathf.Abs(left[i]);
                float absR = Mathf.Abs(right[i]);
                if (absL > maxAbs) maxAbs = absL;
                if (absR > maxAbs) maxAbs = absR;
            }

            // 스테레오 인터리브 & 부드러운 노멀라이즈 (피크 0.80)
            float gain = 0.80f / maxAbs;
            float[] stereoData = new float[totalSamples * 2];
            for (int i = 0; i < totalSamples; i++)
            {
                stereoData[i * 2] = Mathf.Clamp(left[i] * gain, -1f, 1f);
                stereoData[i * 2 + 1] = Mathf.Clamp(right[i] * gain, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create("Procedural_TwilightLobbyAmbient", totalSamples, 2, SampleRate, false);
            clip.SetData(stereoData, 0);
            return clip;
        }

        private static void AddPluckTone(float[] buffer, double startSec, double durationSec, float freq, float amplitude)
        {
            int startIdx = Mathf.Max(0, Mathf.FloorToInt((float)(startSec * SampleRate)));
            int count = Mathf.FloorToInt((float)(durationSec * SampleRate));
            int endIdx = Mathf.Min(buffer.Length, startIdx + count);

            for (int i = startIdx; i < endIdx; i++)
            {
                float t = (i - startIdx) / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.006f);
                float decay = Mathf.Exp(-t * 5.5f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.72f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.20f
                           + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.08f;
                buffer[i] += wave * attack * decay * amplitude;
            }
        }

        private static void AddWarmPad(float[] buffer, double startSec, double durationSec, float freq, float amplitude)
        {
            int startIdx = Mathf.Max(0, Mathf.FloorToInt((float)(startSec * SampleRate)));
            int count = Mathf.FloorToInt((float)(durationSec * SampleRate));
            int endIdx = Mathf.Min(buffer.Length, startIdx + count);
            float dur = (float)durationSec;

            for (int i = startIdx; i < endIdx; i++)
            {
                float t = (i - startIdx) / (float)SampleRate;
                float attack = Mathf.Clamp01(t / 0.04f);
                float release = Mathf.Clamp01((dur - t) / 0.12f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.8f
                           + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.2f;
                buffer[i] += wave * attack * release * amplitude;
            }
        }
    }
}
