using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VRRhythmBeat.Core;

namespace VRRhythmBeat.UI
{
    /// <summary>
    /// 02_SongSelect 씬의 노래·난이도·노트 속도 선택 VR UI 컨트롤러.
    /// 선택한 BeatmapData와 속도를 GameSessionManager에 저장한 뒤 03_Game 씬으로 전환합니다.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class SongSelectUIController : MonoBehaviour
    {
        [Header("Available Charts")]
        [SerializeField] private BeatmapData[] beatmaps;

        [Header("UI Buttons")]
        [SerializeField] private Button[] songCardButtons;
        [SerializeField] private Image[] songCardBackgrounds;
        [SerializeField] private Button speedDownButton;
        [SerializeField] private Button speedUpButton;
        [SerializeField] private Button offsetDownButton;
        [SerializeField] private Button offsetUpButton;
        [SerializeField] private Button playButton;
        [SerializeField] private Button backButton;

        [Header("Detail Panel Texts")]
        [SerializeField] private TMP_Text selectedTitleText;
        [SerializeField] private TMP_Text selectedDifficultyText;
        [SerializeField] private TMP_Text selectedMetaText;
        [SerializeField] private TMP_Text selectedDescText;
        [SerializeField] private TMP_Text bestRecordText;
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private TMP_Text offsetValueText;

        [Header("Card Highlight Colors (Cosmic Smoked Glass)")]
        [SerializeField] private Color normalCardColor = new Color(0.14f, 0.22f, 0.36f, 0.34f);
        [SerializeField] private Color selectedCardColor = new Color(0.11f, 0.34f, 0.60f, 0.76f);

        [Header("Audio")]
        [SerializeField] private AudioClip customSelectClip;
        [SerializeField] private AudioClip customStartClip;

        private int _selectedIndex;
        private float _currentSpeed = 8.0f;
        private AudioSource _sfxSource;
        private AudioSource _previewSource;
        private AudioClip _selectClip;
        private AudioClip _startClip;

        private void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _previewSource = gameObject.AddComponent<AudioSource>();
            _previewSource.playOnAwake = false;
            _previewSource.loop = true;
            _previewSource.spatialBlend = 0f;
            _previewSource.volume = 0.18f;

            _selectClip = customSelectClip != null ? customSelectClip : ProceduralAudioFactory.CreateNoteHitChimeSfx(false);
            _startClip = customStartClip != null ? customStartClip : ProceduralAudioFactory.CreateNoteHitChimeSfx(true);

            if (songCardButtons != null)
            {
                for (int i = 0; i < songCardButtons.Length; i++)
                {
                    int idx = i;
                    if (songCardButtons[i] != null)
                    {
                        songCardButtons[i].onClick.AddListener(() => SelectIndex(idx, true));
                    }
                }
            }

            if (speedDownButton != null) speedDownButton.onClick.AddListener(() => AdjustSpeed(-0.5f));
            if (speedUpButton != null) speedUpButton.onClick.AddListener(() => AdjustSpeed(+0.5f));
            if (offsetDownButton != null) offsetDownButton.onClick.AddListener(() => AdjustOffsetMs(-10));
            if (offsetUpButton != null) offsetUpButton.onClick.AddListener(() => AdjustOffsetMs(+10));
            if (playButton != null) playButton.onClick.AddListener(OnClickPlay);
            if (backButton != null) backButton.onClick.AddListener(OnClickBack);
        }

        private void OnEnable()
        {
            // 패널이 열릴 때마다 직전 선택 곡·최고 기록·미리듣기를 최신 상태로 갱신
            int initialIdx = (beatmaps != null && beatmaps.Length > 1) ? 1 : 0;
            if (GameSessionManager.HasInstance && GameSessionManager.Instance.SelectedBeatmap != null && beatmaps != null)
            {
                for (int i = 0; i < beatmaps.Length; i++)
                {
                    if (beatmaps[i] == GameSessionManager.Instance.SelectedBeatmap)
                    {
                        initialIdx = i;
                        break;
                    }
                }
            }

            SelectIndex(initialIdx, false);
        }

        private void OnDisable()
        {
            if (_previewSource != null && _previewSource.isPlaying)
            {
                _previewSource.Stop();
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.digit1Key.wasPressedThisFrame) SelectIndex(0, true);
            else if (kb.digit2Key.wasPressedThisFrame) SelectIndex(1, true);
            else if (kb.digit3Key.wasPressedThisFrame) SelectIndex(2, true);
            else if (kb.digit4Key.wasPressedThisFrame) SelectIndex(3, true);
            else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) OnClickPlay();
            else if (kb.escapeKey.wasPressedThisFrame) OnClickBack();
        }

        public void SelectIndex(int index, bool playSound)
        {
            if (beatmaps == null || beatmaps.Length == 0) return;
            _selectedIndex = Mathf.Clamp(index, 0, beatmaps.Length - 1);

            BeatmapData data = beatmaps[_selectedIndex];
            if (data != null)
            {
                _currentSpeed = data.recommendedNoteSpeed;
                GameSessionManager.Instance.SelectSong(data);
                RefreshDetailPanel(data);
                PlaySongPreview(data);
            }

            RefreshCardHighlights();

            if (playSound && _sfxSource != null && _selectClip != null)
            {
                _sfxSource.PlayOneShot(_selectClip, 0.32f);
            }
        }

        private void PlaySongPreview(BeatmapData data)
        {
            if (_previewSource == null || data == null || data.audioClip == null) return;
#if UNITY_EDITOR
            if (UnityEditor.EditorUtility.audioMasterMute)
            {
                UnityEditor.EditorUtility.audioMasterMute = false;
            }
#endif
            if (_previewSource.clip == data.audioClip && _previewSource.isPlaying) return;

            if (data.audioClip.loadState != AudioDataLoadState.Loaded)
            {
                data.audioClip.LoadAudioData();
            }

            _previewSource.Stop();
            _previewSource.clip = data.audioClip;
            // Drop 1 하이라이트 구간(80초)부터 미리듣기 재생
            float previewStart = data.audioClip.length > 85f ? 80f : 0f;
            _previewSource.time = previewStart;
            _previewSource.Play();
        }

        private void AdjustSpeed(float delta)
        {
            _currentSpeed = Mathf.Clamp(_currentSpeed + delta, 5.0f, 14.0f);
            GameSessionManager.Instance.SetNoteSpeed(_currentSpeed);
            RefreshSpeedLabel();

            if (_sfxSource != null && _selectClip != null)
            {
                _sfxSource.PlayOneShot(_selectClip, 0.45f);
            }
        }

        private void RefreshDetailPanel(BeatmapData data)
        {
            Color diffColor = GetDifficultyColor(data.difficultyLabel);

            // 곡명은 깔끔하게 "FADE"로 통일하고 난이도에 따라 제목 색상을 부드럽게 변경
            if (selectedTitleText != null)
            {
                selectedTitleText.text = data.songTitle;
                selectedTitleText.color = diffColor;
            }

            if (selectedDifficultyText != null)
            {
                selectedDifficultyText.text = data.difficultyLabel;
                selectedDifficultyText.color = diffColor;
            }

            if (selectedMetaText != null)
            {
                int noteCount = data.notes != null ? data.notes.Count : 0;
                int durSec = (data.songEndTimeSeconds > data.songStartOffsetSeconds + 1.0)
                    ? Mathf.RoundToInt((float)(data.songEndTimeSeconds - data.songStartOffsetSeconds))
                    : (data.audioClip != null ? Mathf.RoundToInt(data.audioClip.length) : 264);
                string durText = $"{durSec / 60}:{durSec % 60:00}";
                selectedMetaText.text = $"{data.artist}   |   {durText}   |   {data.bpm:0} BPM   |   {noteCount} Notes";
            }

            if (selectedDescText != null)
            {
                selectedDescText.text = data.description;
            }

            if (bestRecordText != null)
            {
                HighScoreStore.Record rec = HighScoreStore.LoadRecord(HighScoreStore.GetChartKey(data));
                if (rec.hasPlayed)
                {
                    bestRecordText.text = $"BEST   {rec.bestScore:N0}   ({rec.bestGrade})";
                    bestRecordText.color = new Color(0.90f, 0.77f, 0.44f, 1f);
                }
                else
                {
                    bestRecordText.text = "BEST   --";
                    bestRecordText.color = new Color(0.60f, 0.68f, 0.78f, 0.72f);
                }
            }

            RefreshSpeedLabel();
            RefreshOffsetLabel();
        }

        private void AdjustOffsetMs(int deltaMs)
        {
            double cur = HighScoreStore.GetUserAudioOffsetSeconds();
            HighScoreStore.SetUserAudioOffsetSeconds(cur + deltaMs * 0.001);
            RefreshOffsetLabel();

            if (_sfxSource != null && _selectClip != null)
            {
                _sfxSource.PlayOneShot(_selectClip, 0.30f);
            }
        }

        private void RefreshOffsetLabel()
        {
            if (offsetValueText != null)
            {
                int ms = Mathf.RoundToInt((float)(HighScoreStore.GetUserAudioOffsetSeconds() * 1000.0));
                offsetValueText.text = $"SYNC   {(ms >= 0 ? "+" : "")}{ms} ms";
            }
        }

        private void RefreshSpeedLabel()
        {
            if (speedValueText != null)
            {
                speedValueText.text = $"SPEED   {_currentSpeed:0.0}";
            }
        }

        private void RefreshCardHighlights()
        {
            if (songCardBackgrounds == null) return;
            for (int i = 0; i < songCardBackgrounds.Length; i++)
            {
                if (songCardBackgrounds[i] != null)
                {
                    songCardBackgrounds[i].color = (i == _selectedIndex) ? selectedCardColor : normalCardColor;
                }
            }
        }

        public static Color GetDifficultyColor(string diff)
        {
            if (string.IsNullOrEmpty(diff)) return new Color(0.92f, 0.94f, 0.97f);
            string upper = diff.ToUpperInvariant();
            if (upper.Contains("DEMO")) return new Color(0.90f, 0.77f, 0.42f); // #E6C46A Soft Champagne Gold
            if (upper.Contains("EASY")) return new Color(0.43f, 0.83f, 0.63f); // #6ED4A0 Soft Mint
            if (upper.Contains("HARD")) return new Color(0.90f, 0.49f, 0.47f); // #E67E78 Soft Coral Rose
            return new Color(0.41f, 0.71f, 0.91f);                             // #68B4E8 Soft Twilight Sky
        }

        public void OnClickPlay()
        {
            if (_sfxSource != null && _startClip != null)
            {
                _sfxSource.PlayOneShot(_startClip, 0.75f);
            }

            if (beatmaps != null && _selectedIndex >= 0 && _selectedIndex < beatmaps.Length && beatmaps[_selectedIndex] != null)
            {
                GameSessionManager.Instance.SelectSong(beatmaps[_selectedIndex]);
                GameSessionManager.Instance.SetNoteSpeed(_currentSpeed);
            }

            GameSessionManager.Instance.StartSelectedSong();
        }

        public void OnClickBack()
        {
            if (_sfxSource != null && _selectClip != null) _sfxSource.PlayOneShot(_selectClip, 0.32f);
            GameSessionManager.Instance.GoToLobby();
        }

        public void Configure(
            BeatmapData[] charts,
            Button[] cardButtons,
            Image[] cardBgs,
            Button speedDown,
            Button speedUp,
            Button playBtn,
            Button backBtn,
            TMP_Text titleText,
            TMP_Text diffText,
            TMP_Text metaText,
            TMP_Text descText,
            TMP_Text speedText,
            TMP_Text bestText = null,
            Button offsetDown = null,
            Button offsetUp = null,
            TMP_Text offsetText = null,
            AudioClip selectSfx = null,
            AudioClip startSfx = null)
        {
            beatmaps = charts;
            songCardButtons = cardButtons;
            songCardBackgrounds = cardBgs;
            speedDownButton = speedDown;
            speedUpButton = speedUp;
            offsetDownButton = offsetDown;
            offsetUpButton = offsetUp;
            playButton = playBtn;
            backButton = backBtn;
            selectedTitleText = titleText;
            selectedDifficultyText = diffText;
            selectedMetaText = metaText;
            selectedDescText = descText;
            bestRecordText = bestText;
            speedValueText = speedText;
            offsetValueText = offsetText;
            if (selectSfx != null) customSelectClip = selectSfx;
            if (startSfx != null) customStartClip = startSfx;
        }
    }
}
