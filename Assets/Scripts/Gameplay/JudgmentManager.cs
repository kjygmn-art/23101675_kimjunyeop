using System;
using System.Collections.Generic;
using UnityEngine;
using VRRhythmBeat.Core;
using VRRhythmBeat.Interaction;

namespace VRRhythmBeat.Gameplay
{
    /// <summary>
    /// Step 3 판정 매니저 & 2차 피드백 오케스트레이터.
    /// - 6개 레일별 활성 노드 큐(Queue)를 관리하여 O(1) 속도로 선두 노드의 Z축 거리를 판정합니다.
    /// - 오차 <= 0.3f: Perfect (100점)
    /// - 0.3f < 오차 <= 0.6f: Good (50점)
    /// - 오차 > 0.6f: 허공 타격 (무시, 콤보 유지)
    /// - 타격선 뒤(hitPadZ - 0.6f 미만) 통과 시: 강제 Miss (0점, 콤보 초기화) 후 풀 반환
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class JudgmentManager : MonoBehaviour
    {
        public const int LaneCount = 4;

        [Header("Core References")]
        [SerializeField] private NotePooler notePooler;
        [SerializeField] private VfxPooler vfxPooler;
        [SerializeField] private HitPadButton[] hitPads = new HitPadButton[LaneCount];

        [Header("Time-Based Judgment Windows (Seconds, Scroll-Speed Independent)")]
        [Tooltip("Perfect 판정 허용 오차(초) — VR 물리 프레임(50Hz)을 고려한 ±68ms")]
        [SerializeField] private float perfectWindowSeconds = 0.068f;
        [Tooltip("Good 판정 허용 오차(초) — ±135ms")]
        [SerializeField] private float goodWindowSeconds = 0.135f;

        private double _currentSongPosition;

        [Header("Scoring")]
        [SerializeField] private int perfectScore = 100;
        [SerializeField] private int goodScore = 50;

        [Header("2nd-Tier Feedback (On Perfect / Good Hit)")]
        [SerializeField] private AudioSource hitSfxSource;
        [Tooltip("비워두면 내장된 맑은 Perfect 전자음이 자동 생성됩니다.")]
        [SerializeField] private AudioClip perfectChimeClip;
        [Tooltip("비워두면 내장된 경쾌한 Good 전자음이 자동 생성됩니다.")]
        [SerializeField] private AudioClip goodChimeClip;
        [SerializeField, Range(0f, 1f)] private float hitChimeVolume = 0.42f;

        // 레일 0~5별 현재 주행 중인 활성 노드 리스트 (시간순 정렬 유지)
        private readonly List<NoteController>[] _laneActiveNotes = new List<NoteController>[LaneCount];

        public int Score { get; private set; }
        public int Combo { get; private set; }
        public int MaxCombo { get; private set; }
        public int PerfectCount { get; private set; }
        public int GoodCount { get; private set; }
        public int MissCount { get; private set; }
        public int ActiveNoteCount { get; private set; }

        /// <summary>콤보 피버 점수 배수 (20콤보 이상 x2, 50콤보 이상 x4).</summary>
        public int ScoreMultiplier => Combo >= 50 ? 4 : (Combo >= 20 ? 2 : 1);

        public event Action<JudgmentType, int, float> OnJudgment; // (판정, 레일번호, Z오차)
        public event Action<int, int, int> OnScoreUpdated;        // (점수, 현재콤보, 최대콤보)

        private void Awake()
        {
            for (int i = 0; i < LaneCount; i++)
            {
                _laneActiveNotes[i] = new List<NoteController>(32);
            }

            if (hitSfxSource == null)
            {
                hitSfxSource = GetComponent<AudioSource>();
            }
            hitSfxSource.playOnAwake = false;
            hitSfxSource.spatialBlend = 0f; // 2차 판정 전자음은 명료한 2D 스테레오로 출력

            if (perfectChimeClip == null)
            {
                perfectChimeClip = ProceduralAudioFactory.CreateNoteHitChimeSfx(true);
            }
            if (goodChimeClip == null)
            {
                goodChimeClip = ProceduralAudioFactory.CreateNoteHitChimeSfx(false);
            }

            ConfigurePhysicsLayerIsolation();
        }

        /// <summary>
        /// Physics Layer 충돌 매트릭스 안전장치:
        /// Stick 레이어는 오직 HitPad 레이어와만 상호작용하도록 런타임에도 보장합니다.
        /// </summary>
        private static void ConfigurePhysicsLayerIsolation()
        {
            int stickLayer = LayerMask.NameToLayer("Stick");
            int hitPadLayer = LayerMask.NameToLayer("HitPad");
            int noteLayer = LayerMask.NameToLayer("Note");

            if (stickLayer < 0 || hitPadLayer < 0) return;

            for (int layer = 0; layer < 32; layer++)
            {
                if (layer == hitPadLayer)
                {
                    Physics.IgnoreLayerCollision(stickLayer, layer, false);
                }
                else
                {
                    Physics.IgnoreLayerCollision(stickLayer, layer, true);
                }
            }

            if (noteLayer >= 0)
            {
                for (int layer = 0; layer < 32; layer++)
                {
                    Physics.IgnoreLayerCollision(noteLayer, layer, true);
                }
            }
        }

        public void ResetState()
        {
            for (int lane = 0; lane < LaneCount; lane++)
            {
                List<NoteController> list = _laneActiveNotes[lane];
                for (int i = 0; i < list.Count; i++)
                {
                    if (notePooler != null)
                    {
                        notePooler.ReturnNote(list[i]);
                    }
                }
                list.Clear();
            }

            ActiveNoteCount = 0;
            Score = 0;
            Combo = 0;
            MaxCombo = 0;
            PerfectCount = 0;
            GoodCount = 0;
            MissCount = 0;

            OnScoreUpdated?.Invoke(Score, Combo, MaxCombo);
        }

        /// <summary>
        /// RhythmConductor가 노드를 스폰할 때 해당 레일의 활성 큐에 등록합니다.
        /// </summary>
        public void RegisterActiveNote(int laneIndex, NoteController note)
        {
            if (laneIndex < 0 || laneIndex >= LaneCount || note == null) return;

            _laneActiveNotes[laneIndex].Add(note);
            ActiveNoteCount++;
        }

        /// <summary>
        /// 매 프레임 RhythmConductor에서 호출:
        /// 1) 모든 활성 노드의 위치를 dspTime 기반 songPosition으로 동기화
        /// 2) 타격선을 지나 플레이어 등 뒤로 넘어간 노드를 강제 Miss 처리 후 풀 반환
        /// </summary>
        public void UpdateActiveNotes(double songPosition)
        {
            _currentSongPosition = songPosition;

            for (int lane = 0; lane < LaneCount; lane++)
            {
                List<NoteController> list = _laneActiveNotes[lane];

                // 1) 모든 노드 위치 동기화
                for (int i = 0; i < list.Count; i++)
                {
                    list[i].SyncPosition(songPosition);
                }

                // 2) 시간 기반 강제 Miss 검사 (타격 시각으로부터 goodWindowSeconds 이상 지나간 선두 노트)
                while (list.Count > 0)
                {
                    NoteController frontNote = list[0];
                    double lateSeconds = songPosition - frontNote.TargetTime;
                    if (lateSeconds > goodWindowSeconds)
                    {
                        list.RemoveAt(0);
                        ActiveNoteCount = Mathf.Max(0, ActiveNoteCount - 1);

                        if (notePooler != null)
                        {
                            notePooler.ReturnNote(frontNote);
                        }

                        ApplyMiss(lane, -(float)lateSeconds);
                    }
                    else
                    {
                        break;
                    }
                }

                // 3) 노트 접근 예고 글로우 (빈 레일이 되었을 때도 반드시 0으로 초기화해 발광 고착 버그 차단!)
                if (hitPads != null && lane < hitPads.Length && hitPads[lane] != null)
                {
                    float approachGlow = 0f;
                    if (list.Count > 0)
                    {
                        float d = list[0].SignedDistanceToHitPad;
                        if (d >= -0.2f && d <= 2.2f)
                        {
                            approachGlow = Mathf.Clamp01(1f - Mathf.Max(0f, d) / 2.2f);
                        }
                    }
                    hitPads[lane].SetApproachGlow(approachGlow);
                }
            }
        }

        /// <summary>
        /// 스크롤 속도에 무관한 시간(ms) 기반 정밀 판정 메서드.
        /// signedTimeError > 0: FAST(빠름), < 0: SLOW(느림).
        /// </summary>
        public void EvaluateLaneHit(int laneIndex, HitPadButton hitButton, StickController stick)
        {
            if (laneIndex < 0 || laneIndex >= LaneCount || hitButton == null) return;

            List<NoteController> list = _laneActiveNotes[laneIndex];
            if (list.Count == 0)
            {
                return;
            }

            NoteController frontNote = list[0];
            float signedTimeError = (float)(frontNote.TargetTime - _currentSongPosition);
            float absTimeError = Mathf.Abs(signedTimeError);

            if (absTimeError <= perfectWindowSeconds)
            {
                ConsumeNoteAndReward(laneIndex, frontNote, JudgmentType.Perfect, signedTimeError, absTimeError, hitButton);
            }
            else if (absTimeError <= goodWindowSeconds)
            {
                ConsumeNoteAndReward(laneIndex, frontNote, JudgmentType.Good, signedTimeError, absTimeError, hitButton);
            }
            else
            {
                // 허용 시간 밖 허공 타격: 무시, 콤보 유지
            }
        }

        private void ConsumeNoteAndReward(
            int laneIndex,
            NoteController note,
            JudgmentType judgment,
            float signedDist,
            float error,
            HitPadButton hitButton)
        {
            _laneActiveNotes[laneIndex].RemoveAt(0);
            ActiveNoteCount = Mathf.Max(0, ActiveNoteCount - 1);

            bool isPerfect = judgment == JudgmentType.Perfect;
            Combo++;
            if (Combo > MaxCombo) MaxCombo = Combo;

            int basePts = isPerfect ? perfectScore : goodScore;
            Score += basePts * ScoreMultiplier;

            if (isPerfect) PerfectCount++;
            else GoodCount++;

            // 2차 피드백: 파란색(Perfect) / 초록색(Good) 패드 점멸 + 파티클 + 원형 파장 링 + 전자음
            if (hitButton != null)
            {
                hitButton.FlashJudgment(isPerfect);
            }

            if (vfxPooler != null)
            {
                vfxPooler.PlayHitBurst(hitButton.transform.position, isPerfect, hitButton.transform.rotation);
            }

            if (hitSfxSource != null)
            {
                AudioClip chime = isPerfect ? perfectChimeClip : goodChimeClip;
                if (chime != null)
                {
                    hitSfxSource.PlayOneShot(chime, hitChimeVolume);
                }
            }

            // 노드 회수 (오브젝트 풀 반환)
            if (notePooler != null)
            {
                notePooler.ReturnNote(note);
            }

            OnJudgment?.Invoke(judgment, laneIndex, signedDist);
            OnScoreUpdated?.Invoke(Score, Combo, MaxCombo);
        }

        private void ApplyMiss(int laneIndex, float error)
        {
            MissCount++;
            Combo = 0;

            if (hitPads != null && laneIndex >= 0 && laneIndex < hitPads.Length && hitPads[laneIndex] != null)
            {
                hitPads[laneIndex].FlashMiss();
            }

            OnJudgment?.Invoke(JudgmentType.Miss, laneIndex, error);
            OnScoreUpdated?.Invoke(Score, Combo, MaxCombo);
        }

        public void ConfigureReferences(NotePooler pooler, VfxPooler vfx, HitPadButton[] pads, AudioClip customPerfectClip = null, AudioClip customGoodClip = null)
        {
            hitSfxSource = GetComponent<AudioSource>();
            if (hitSfxSource != null)
            {
                hitSfxSource.playOnAwake = false;
                hitSfxSource.spatialBlend = 0f;
            }
            notePooler = pooler;
            vfxPooler = vfx;
            hitPads = pads;
            if (customPerfectClip != null) perfectChimeClip = customPerfectClip;
            if (customGoodClip != null) goodChimeClip = customGoodClip;
        }
    }
}
