using System;
using UnityEngine;
using VRRhythmBeat.Gameplay;

namespace VRRhythmBeat.Core
{
    /// <summary>
    /// AudioSettings.dspTime 기반 절대 시간 동기화 리듬 엔진(Conductor).
    /// 프레임 드랍 시에도 음악과 노드의 씽크가 밀리지 않도록 dspTime으로 스폰 및 위치를 통제합니다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class RhythmConductor : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private BeatmapData beatmap;
        [SerializeField] private NotePooler notePooler;
        [SerializeField] private JudgmentManager judgmentManager;
        [SerializeField] private Transform[] laneParents = new Transform[4];

        [Header("Track Geometry (Local Z of Each Lane)")]
        [Tooltip("노드가 소실점(먼 끝)에서 나타나는 Local Z 좌표")]
        [SerializeField] private float spawnLocalZ = 18.0f;

        [Tooltip("주황색 타격 버튼(HitPad)이 위치한 Local Z 좌표")]
        [SerializeField] private float hitButtonLocalZ = 0.85f;

        [Tooltip("레일 표면 위로 노드가 떠서 달리는 Local Y 오프셋")]
        [SerializeField] private float noteLocalY = 0.14f;

        [Tooltip("노드가 플레이어를 향해 다가오는 속도 (m/s)")]
        [SerializeField] private float noteSpeed = 8.0f;

        [Header("Playback Settings")]
        [SerializeField, Range(0f, 1f)] private float bgmVolume = 0.35f;
        [SerializeField] private bool autoStartOnPlay = true;
        [Tooltip("PlayScheduled 호출 전 오디오 스레드 준비 여유 시간(초)")]
        [SerializeField] private double startDelaySeconds = 0.25;
        [Tooltip("곡이 끝난 뒤 결과 씬(04_Result)으로 자동 전환되기 전 대기 시간(초)")]
        [SerializeField] private float resultTransitionDelay = 1.8f;
        [SerializeField] private bool autoLoadResultSceneOnFinish = true;

        /// <summary>현재 곡의 절대 재생 위치(초, dspTime 기준).</summary>
        public double SongPosition { get; private set; }

        /// <summary>채보의 첫 번째 노트 타격 시각(초). HUD 카운트다운 표시에 사용됩니다.</summary>
        public double FirstNoteTime => (beatmap != null && beatmap.notes != null && beatmap.notes.Count > 0)
            ? beatmap.notes[0].targetTime
            : 3.0;

        /// <summary>노드가 지평선(스폰 끝)에서 타격 버튼까지 도달하는 데 걸리는 시간(초).</summary>
        public double ApproachTime => GetTrackTravelDistance() / Mathf.Max(0.1f, noteSpeed);

        private float GetTrackTravelDistance()
        {
            if (laneParents != null)
            {
                for (int i = 0; i < laneParents.Length; i++)
                {
                    if (laneParents[i] == null) continue;
                    CurvedLaneTrack curved = laneParents[i].GetComponent<CurvedLaneTrack>();
                    if (curved != null && curved.TrackLength > 0.5f)
                    {
                        return curved.TrackLength;
                    }
                }
            }
            return Mathf.Max(1f, spawnLocalZ - hitButtonLocalZ);
        }

        /// <summary>현재 곡의 진행률 (0.0 ~ 1.0).</summary>
        public float Progress01
        {
            get
            {
                double span = Math.Max(1.0, _songEndTime - _songStartOffset);
                return Mathf.Clamp01((float)((SongPosition - _songStartOffset) / span));
            }
        }

        public double ElapsedDisplaySeconds => Math.Max(0.0, SongPosition - _songStartOffset);
        public double TotalDisplaySeconds => Math.Max(1.0, _songEndTime - _songStartOffset);

        public bool IsPlaying { get; private set; }
        public bool IsPaused { get; private set; }
        public BeatmapData Beatmap => beatmap;

        public event Action OnSongStarted;
        public event Action OnSongFinished;

        private double _dspSongStartTime;
        private double _pauseStartDspTime;
        private double _totalPausedDuration;
        private int _nextSpawnIndex;
        private double _songStartOffset;
        private double _songEndTime;
        private bool _waitingForResultTransition;
        private float _resultTransitionTimer;
        private bool _audioPlaybackStarted;
        private int _lastAudioTimeSamples;
        private float _audioStallTimer;

        private void Awake()
        {
            if (bgmSource == null)
            {
                bgmSource = GetComponent<AudioSource>();
            }

            // 전역 AudioListener 음소거/일시정지 및 Unity 에디터 Game뷰 Mute Audio 강제 해제
#if UNITY_EDITOR
            if (UnityEditor.EditorUtility.audioMasterMute)
            {
                UnityEditor.EditorUtility.audioMasterMute = false;
                Debug.Log("[RhythmConductor] Unity 에디터 Game 뷰 'Mute Audio'가 켜져 있어 자동으로 해제했습니다.");
            }
#endif
            HighScoreStore.ApplyMasterVolumeToAudioListener();

            bgmSource.playOnAwake = false;
            bgmSource.loop = false;
            bgmSource.spatialBlend = 0f; // BGM은 거리 감쇠 없는 선명한 2D 스테레오로 출력
            bgmSource.volume = bgmVolume;
            bgmSource.mute = false;
            bgmSource.ignoreListenerPause = true;
            bgmSource.bypassEffects = true;
            bgmSource.bypassListenerEffects = true;
            bgmSource.bypassReverbZones = true;

            // 씬에 AudioListener가 없으면 메인 카메라에 자동 추가
            if (FindAnyObjectByType<AudioListener>() == null && Camera.main != null)
            {
                Camera.main.gameObject.AddComponent<AudioListener>();
            }
        }

        private void Start()
        {
            if (autoStartOnPlay)
            {
                StartSong();
            }
        }

        /// <summary>
        /// AudioSettings.dspTime 기반 절대 시간 동기화로 음악과 4레일 노트 스폰을 시작합니다.
        /// Unity 6에서 Vorbis + PlayScheduled가 무음으로 멈추는 현상을 방지하기 위해
        /// DecompressOnLoad + 직접 Play() + timeSamples 워치독으로 100% 출력을 보장합니다.
        /// </summary>
        public void StartSong()
        {
            EnsureBeatmapAndAudioReady();

            if (beatmap == null || beatmap.notes == null || beatmap.notes.Count == 0)
            {
                Debug.LogError("[RhythmConductor] 재생할 채보(BeatmapData)가 비어 있습니다.");
                return;
            }

            beatmap.SortNotesByTime();

            if (judgmentManager != null)
            {
                judgmentManager.ResetState();
            }

            _nextSpawnIndex = 0;
            _totalPausedDuration = 0.0;
            IsPaused = false;
            _waitingForResultTransition = false;
            _resultTransitionTimer = 0f;
            _audioPlaybackStarted = false;
            _lastAudioTimeSamples = -1;
            _audioStallTimer = 0f;

            _songStartOffset = Math.Max(0.0, beatmap.songStartOffsetSeconds);
            double clipLen = bgmSource.clip != null ? bgmSource.clip.length : (beatmap.notes[beatmap.notes.Count - 1].targetTime + 3.0);
            _songEndTime = (beatmap.songEndTimeSeconds > _songStartOffset + 1.0)
                ? Math.Min(clipLen, beatmap.songEndTimeSeconds)
                : clipLen;

            // 노드가 지평선에서 버튼까지 이동할 시간(ApproachTime)이 첫 노트 여유보다 길면 자동 보정
            double firstNoteRelative = beatmap.notes[0].targetTime - _songStartOffset;
            double requiredLeadIn = Math.Max(startDelaySeconds, ApproachTime - firstNoteRelative + 0.25);

            _dspSongStartTime = AudioSettings.dspTime + requiredLeadIn;

            HighScoreStore.ApplyMasterVolumeToAudioListener();

            if (bgmSource.clip != null && bgmSource.clip.loadState != AudioDataLoadState.Loaded)
            {
                bgmSource.clip.LoadAudioData();
            }

            bgmSource.Stop();
            bgmSource.spatialBlend = 0f;
            bgmSource.volume = bgmVolume;
            bgmSource.mute = false;
            bgmSource.ignoreListenerPause = true;

            double totalOffset = beatmap.audioOffsetSeconds + HighScoreStore.GetUserAudioOffsetSeconds();
            SongPosition = _songStartOffset + (AudioSettings.dspTime - _dspSongStartTime) - totalOffset;
            IsPlaying = true;
            OnSongStarted?.Invoke();
        }

        private void BeginDirectAudioPlayback(double targetSongSeconds)
        {
            if (bgmSource == null || bgmSource.clip == null) return;

            if (bgmSource.clip.loadState != AudioDataLoadState.Loaded)
            {
                bgmSource.clip.LoadAudioData();
            }

#if UNITY_EDITOR
            if (UnityEditor.EditorUtility.audioMasterMute)
            {
                UnityEditor.EditorUtility.audioMasterMute = false;
            }
#endif
            HighScoreStore.ApplyMasterVolumeToAudioListener();
            bgmSource.spatialBlend = 0f;
            bgmSource.volume = bgmVolume;
            bgmSource.mute = false;

            float safeTime = Mathf.Clamp((float)targetSongSeconds, 0f, Mathf.Max(0f, bgmSource.clip.length - 0.1f));
            bgmSource.Stop();
            bgmSource.time = safeTime;
            bgmSource.Play();

            // 실제 Play()가 호출된 순간을 기준으로 dspTime 영점을 미세 동기화
            double totalOffset = beatmap.audioOffsetSeconds + HighScoreStore.GetUserAudioOffsetSeconds();
            _dspSongStartTime = AudioSettings.dspTime - (safeTime - _songStartOffset) - _totalPausedDuration - totalOffset;
            _audioPlaybackStarted = true;
            _lastAudioTimeSamples = bgmSource.timeSamples;
            _audioStallTimer = 0f;

            Debug.Log($"[RhythmConductor] BGM Started: '{bgmSource.clip.name}' @ {safeTime:F2}s (loadState={bgmSource.clip.loadState}, isPlaying={bgmSource.isPlaying}, vol={bgmSource.volume:F2})");
        }

        public void PauseSong()
        {
            if (!IsPlaying || IsPaused) return;
            IsPaused = true;
            _pauseStartDspTime = AudioSettings.dspTime;
            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.Pause();
            }
        }

        public void ResumeSong()
        {
            if (!IsPlaying || !IsPaused) return;
            _totalPausedDuration += AudioSettings.dspTime - _pauseStartDspTime;
            IsPaused = false;
            if (_audioPlaybackStarted && bgmSource != null)
            {
                bgmSource.UnPause();
            }
        }

        public void RestartSong()
        {
            StartSong();
        }

        private void Update()
        {
            if (_waitingForResultTransition)
            {
                _resultTransitionTimer -= Time.deltaTime;
                if (_resultTransitionTimer <= 0f)
                {
                    _waitingForResultTransition = false;
                    TransitionToResultScene();
                }
                return;
            }

            if (!IsPlaying || IsPaused) return;

            // 핵심: Time.deltaTime 대신 AudioSettings.dspTime + 유저 싱크 오프셋으로 절대 위치 산출
            double totalOffset = beatmap.audioOffsetSeconds + HighScoreStore.GetUserAudioOffsetSeconds();
            SongPosition = _songStartOffset + (AudioSettings.dspTime - _dspSongStartTime - _totalPausedDuration) - totalOffset;

            // 리드인 종료 시점에 직접 Play()로 확실하게 오디오 출력 시작
            if (!_audioPlaybackStarted && AudioSettings.dspTime >= _dspSongStartTime)
            {
                BeginDirectAudioPlayback(Math.Max(_songStartOffset, SongPosition));
            }
            else if (_audioPlaybackStarted && bgmSource != null && bgmSource.clip != null &&
                     SongPosition >= _songStartOffset && SongPosition < _songEndTime - 0.5)
            {
                // 오디오 워치독: isPlaying이 꺼졌거나 timeSamples가 0.35초 이상 진행되지 않으면 즉시 복구
                int curSamples = bgmSource.timeSamples;
                if (!bgmSource.isPlaying || curSamples == _lastAudioTimeSamples)
                {
                    _audioStallTimer += Time.unscaledDeltaTime;
                    if (_audioStallTimer >= 0.35f)
                    {
                        BeginDirectAudioPlayback(SongPosition);
                    }
                }
                else
                {
                    _lastAudioTimeSamples = curSamples;
                    _audioStallTimer = 0f;
                }
            }

            // 60초 쇼케이스 등 부분 재생 종료 구간 도달 시 오디오 부드럽게 페이드아웃
            if (beatmap.songEndTimeSeconds > 0.0 && bgmSource != null && bgmSource.isPlaying)
            {
                double remainToEnd = _songEndTime - SongPosition;
                if (remainToEnd < 1.5)
                {
                    bgmSource.volume = Mathf.Clamp01((float)(remainToEnd / 1.5)) * bgmVolume;
                }
            }

            SpawnDueNotes();

            if (judgmentManager != null)
            {
                judgmentManager.UpdateActiveNotes(SongPosition);
            }

            // 모든 노트가 처리되고 종료 시각에 도달하면 결과 씬 전환 예약
            bool allSpawned = _nextSpawnIndex >= beatmap.notes.Count;
            bool noActiveNotes = judgmentManager == null || judgmentManager.ActiveNoteCount == 0;
            if (allSpawned && noActiveNotes && SongPosition >= _songEndTime)
            {
                if (bgmSource != null && bgmSource.isPlaying) bgmSource.Stop();
                IsPlaying = false;
                OnSongFinished?.Invoke();

                if (autoLoadResultSceneOnFinish)
                {
                    _waitingForResultTransition = true;
                    _resultTransitionTimer = resultTransitionDelay;
                }
            }
        }

        private void TransitionToResultScene()
        {
            PlayResultData result = new PlayResultData
            {
                songTitle = beatmap != null ? beatmap.songTitle : "Canon in D",
                difficultyLabel = beatmap != null ? beatmap.difficultyLabel : "NORMAL",
                score = judgmentManager != null ? judgmentManager.Score : 0,
                maxCombo = judgmentManager != null ? judgmentManager.MaxCombo : 0,
                perfectCount = judgmentManager != null ? judgmentManager.PerfectCount : 0,
                goodCount = judgmentManager != null ? judgmentManager.GoodCount : 0,
                missCount = judgmentManager != null ? judgmentManager.MissCount : 0
            };

            GameSessionManager.Instance.CompleteStageAndShowResult(result);
        }

        private void SpawnDueNotes()
        {
            if (notePooler == null || judgmentManager == null) return;

            double approach = ApproachTime;

            while (_nextSpawnIndex < beatmap.notes.Count)
            {
                NoteData noteData = beatmap.notes[_nextSpawnIndex];
                double spawnTriggerTime = noteData.targetTime - approach;

                if (SongPosition < spawnTriggerTime)
                {
                    break;
                }

                // 인접 노트와 0.025초 이내로 겹치면 양손 동시타(골드 하이라이트) 판별
                bool isSimul = (_nextSpawnIndex > 0 && Math.Abs(noteData.targetTime - beatmap.notes[_nextSpawnIndex - 1].targetTime) < 0.025)
                            || (_nextSpawnIndex + 1 < beatmap.notes.Count && Math.Abs(beatmap.notes[_nextSpawnIndex + 1].targetTime - noteData.targetTime) < 0.025);

                SpawnSingleNote(noteData, isSimul);
                _nextSpawnIndex++;
            }
        }

        private void SpawnSingleNote(NoteData noteData, bool isSimultaneous)
        {
            int lane = noteData.laneIndex;
            if (lane < 0 || lane >= laneParents.Length || laneParents[lane] == null)
            {
                Debug.LogWarning($"[RhythmConductor] 유효하지 않은 레일 인덱스({lane})입니다.");
                return;
            }

            NoteController note = notePooler.GetNote();
            if (note == null) return;

            note.Initialize(
                noteData,
                laneParents[lane],
                hitButtonLocalZ,
                noteLocalY,
                noteSpeed,
                SongPosition,
                isSimultaneous);

            judgmentManager.RegisterActiveNote(lane, note);
        }

        private void EnsureBeatmapAndAudioReady()
        {
            // 노래 선택 씬(02_SongSelect)에서 고른 채보와 속도가 있으면 우선 적용
            if (GameSessionManager.HasInstance && GameSessionManager.Instance.SelectedBeatmap != null)
            {
                beatmap = GameSessionManager.Instance.SelectedBeatmap;
                noteSpeed = GameSessionManager.Instance.SelectedNoteSpeed;
                bgmSource.clip = null;
            }

            if (beatmap == null)
            {
                beatmap = ScriptableObject.CreateInstance<BeatmapData>();
                beatmap.PopulateCanonInDSample();
            }
            else if (beatmap.notes == null || beatmap.notes.Count == 0)
            {
                beatmap.PopulateCanonInDSample();
            }

            if (beatmap.audioClip != null)
            {
                bgmSource.clip = beatmap.audioClip;
            }
            else if (bgmSource.clip == null)
            {
                bgmSource.clip = ProceduralAudioFactory.CreateCanonInDBgm(beatmap.bpm);
            }
        }

        /// <summary>
        /// 에디터 셋업 도구가 씬의 레일/매니저 참조를 일괄 연결할 때 사용합니다.
        /// </summary>
        public void SetAutoStart(bool autoStart)
        {
            autoStartOnPlay = autoStart;
        }

        public void ConfigureReferences(
            BeatmapData beatmapAsset,
            NotePooler pooler,
            JudgmentManager manager,
            Transform[] lanes,
            float spawnZ,
            float hitZ,
            float localY,
            float speed)
        {
            bgmSource = GetComponent<AudioSource>();
            if (bgmSource != null)
            {
                bgmSource.playOnAwake = false;
                bgmSource.loop = false;
                bgmSource.spatialBlend = 0f;
                bgmSource.volume = bgmVolume;
                bgmSource.clip = beatmapAsset != null ? beatmapAsset.audioClip : null;
            }

            beatmap = beatmapAsset;
            notePooler = pooler;
            judgmentManager = manager;
            laneParents = lanes;
            spawnLocalZ = spawnZ;
            hitButtonLocalZ = hitZ;
            noteLocalY = localY;
            noteSpeed = speed;
        }
    }
}
