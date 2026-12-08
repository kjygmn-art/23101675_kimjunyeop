using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VRRhythmBeat.Core;

namespace VRRhythmBeat.UI
{
    /// <summary>
    /// VR 로비 UI 컨트롤러.
    /// - 곡 선택 / 퀵플레이 / 종료 버튼
    /// - 마스터 사운드 볼륨 조절 (- / +, PlayerPrefs 영구 저장 및 전체 씬 즉시 반영)
    /// - 로비 체류 중 잔잔한 트와일라잇 앰비언트 BGM 부드러운 페이드인 루프
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class LobbyUIController : MonoBehaviour
    {
        [Header("Buttons")]
        [SerializeField] private Button songSelectButton;
        [SerializeField] private Button quickPlayButton;
        [SerializeField] private Button quitButton;

        [Header("Master Volume Controls")]
        [SerializeField] private Button volumeDownButton;
        [SerializeField] private Button volumeUpButton;
        [SerializeField] private TMP_Text volumeValueText;

        [Header("Optional Quick Play Default")]
        [SerializeField] private BeatmapData quickPlayBeatmap;

        [Header("Audio")]
        [SerializeField] private AudioClip clickClip;
        [SerializeField, Range(0f, 1f)] private float ambientBgmVolume = 0.24f;
        [SerializeField] private float fadeInSeconds = 1.1f;

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        private AudioClip _clickClip;
        private static AudioClip _sharedLobbyBgmClip;
        private float _fadeTimer;

        private void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _clickClip = clickClip != null ? clickClip : ProceduralAudioFactory.CreateNoteHitChimeSfx(true);

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = 0f;

            if (_sharedLobbyBgmClip == null)
            {
                _sharedLobbyBgmClip = ProceduralAudioFactory.CreateTwilightLobbyAmbientBgm();
            }
            _bgmSource.clip = _sharedLobbyBgmClip;

            _ = GameSessionManager.Instance;
            HighScoreStore.ApplyMasterVolumeToAudioListener();

            if (songSelectButton != null) songSelectButton.onClick.AddListener(OnClickSongSelect);
            if (quickPlayButton != null) quickPlayButton.onClick.AddListener(OnClickQuickPlay);
            if (quitButton != null) quitButton.onClick.AddListener(OnClickQuit);
            if (volumeDownButton != null) volumeDownButton.onClick.AddListener(() => AdjustMasterVolume(-0.1f));
            if (volumeUpButton != null) volumeUpButton.onClick.AddListener(() => AdjustMasterVolume(+0.1f));

            RefreshVolumeLabel();
        }

        private void OnEnable()
        {
            HighScoreStore.ApplyMasterVolumeToAudioListener();
            RefreshVolumeLabel();

            if (_bgmSource != null && _bgmSource.clip != null)
            {
#if UNITY_EDITOR
                if (UnityEditor.EditorUtility.audioMasterMute)
                {
                    UnityEditor.EditorUtility.audioMasterMute = false;
                }
#endif
                _fadeTimer = 0f;
                _bgmSource.volume = 0f;
                if (!_bgmSource.isPlaying)
                {
                    _bgmSource.Play();
                }
            }
        }

        private void OnDisable()
        {
            if (_bgmSource != null && _bgmSource.isPlaying)
            {
                _bgmSource.Stop();
            }
        }

        private void Update()
        {
            if (_bgmSource != null && _bgmSource.isPlaying && _bgmSource.volume < ambientBgmVolume)
            {
                _fadeTimer += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_fadeTimer / Mathf.Max(0.1f, fadeInSeconds));
                _bgmSource.volume = Mathf.SmoothStep(0f, ambientBgmVolume, t);
            }

            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            {
                OnClickSongSelect();
            }
        }

        private void AdjustMasterVolume(float delta)
        {
            float next = Mathf.Round((HighScoreStore.GetMasterVolume() + delta) * 10f) * 0.1f;
            HighScoreStore.SetMasterVolume(next);
            RefreshVolumeLabel();
            PlayClickSfx();
        }

        private void RefreshVolumeLabel()
        {
            if (volumeValueText == null) return;
            int pct = Mathf.RoundToInt(HighScoreStore.GetMasterVolume() * 100f);
            volumeValueText.text = pct <= 0 ? "SOUND   MUTE" : $"SOUND   {pct}%";
        }

        public void OnClickSongSelect()
        {
            PlayClickSfx();
            GameSessionManager.Instance.GoToSongSelect();
        }

        public void OnClickQuickPlay()
        {
            PlayClickSfx();
            if (quickPlayBeatmap != null)
            {
                GameSessionManager.Instance.StartSong(quickPlayBeatmap);
            }
            else
            {
                GameSessionManager.Instance.StartSelectedSong();
            }
        }

        public void OnClickQuit()
        {
            PlayClickSfx();
            GameSessionManager.Instance.QuitApplication();
        }

        private void PlayClickSfx()
        {
            if (_sfxSource != null && _clickClip != null)
            {
                _sfxSource.PlayOneShot(_clickClip, 0.35f);
            }
        }

        public void Configure(
            Button selectBtn,
            Button quickBtn,
            Button quitBtn,
            BeatmapData defaultBeatmap,
            Button volDown = null,
            Button volUp = null,
            TMP_Text volLabel = null,
            AudioClip uiClickSfx = null)
        {
            songSelectButton = selectBtn;
            quickPlayButton = quickBtn;
            quitButton = quitBtn;
            quickPlayBeatmap = defaultBeatmap;
            volumeDownButton = volDown;
            volumeUpButton = volUp;
            volumeValueText = volLabel;
            if (uiClickSfx != null) clickClip = uiClickSfx;
        }
    }
}
