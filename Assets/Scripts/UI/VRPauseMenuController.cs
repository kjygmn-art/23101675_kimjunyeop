using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR;
using VRRhythmBeat.Core;
using VRRhythmBeat.Interaction;

namespace VRRhythmBeat.UI
{
    /// <summary>
    /// 인게임 VR 일시정지(Pause) 팝업 메뉴 컨트롤러.
    /// - 상단 HUD의 [ || ] 퍼즈 버튼 클릭, 왼손 컨트롤러 Menu / Secondary(Y), 또는 키보드 P 키로 토글
    /// - RESUME / RETRY / LOBBY / SONG SELECT / 높이 재보정 / 오디오 싱크 조절 제공
    /// </summary>
    public class VRPauseMenuController : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private RhythmConductor conductor;
        [SerializeField] private CockpitHeightCalibrator heightCalibrator;
        [SerializeField] private GameObject pausePanelRoot;

        [Header("HUD Trigger & Menu Buttons")]
        [SerializeField] private Button hudPauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button lobbyButton;
        [SerializeField] private Button songSelectButton;
        [SerializeField] private Button recalibrateHeightButton;
        [SerializeField] private Button offsetMinusButton;
        [SerializeField] private Button offsetPlusButton;
        [SerializeField] private TMP_Text syncOffsetText;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private CanvasGroup topHudGroup;
        [SerializeField] private CanvasGroup centerHudGroup;

        private bool _isPaused;
        private bool _isResumingCountdown;
        private bool _prevVrMenuPressed;
        private AudioSource _sfxSource;
        private RhythmHudUI _hudUi;
        private Coroutine _resumeCoroutine;

        private void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            if (_sfxSource == null) _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            if (clickClip == null) clickClip = ProceduralAudioFactory.CreateNoteHitChimeSfx(true);
            _hudUi = FindAnyObjectByType<RhythmHudUI>(FindObjectsInactive.Include);

            if (hudPauseButton != null) hudPauseButton.onClick.AddListener(TogglePause);
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (retryButton != null) retryButton.onClick.AddListener(Retry);
            if (lobbyButton != null) lobbyButton.onClick.AddListener(GoToLobby);
            if (songSelectButton != null) songSelectButton.onClick.AddListener(GoToSongSelect);
            if (recalibrateHeightButton != null) recalibrateHeightButton.onClick.AddListener(RecalibrateHeight);
            if (offsetMinusButton != null) offsetMinusButton.onClick.AddListener(() => AdjustOffsetMs(-10));
            if (offsetPlusButton != null) offsetPlusButton.onClick.AddListener(() => AdjustOffsetMs(+10));

            if (pausePanelRoot != null)
            {
                pausePanelRoot.SetActive(false);
            }

            RefreshOffsetLabel();
        }

        private void Update()
        {
            bool toggleRequested = false;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.pKey.wasPressedThisFrame)
            {
                toggleRequested = true;
            }

            UnityEngine.XR.InputDevice leftHand = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            if (leftHand.isValid)
            {
                bool menuPressed = false;
                bool secPressed = false;
                leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.menuButton, out menuPressed);
                leftHand.TryGetFeatureValue(UnityEngine.XR.CommonUsages.secondaryButton, out secPressed);
                bool combined = menuPressed || secPressed;
                if (combined && !_prevVrMenuPressed)
                {
                    toggleRequested = true;
                }
                _prevVrMenuPressed = combined;
            }

            if (toggleRequested)
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            if (_isResumingCountdown) return;
            if (_isPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            // 스틱 그랩 전 인트로(!IsPlaying) 상태에서는 일시정지 팝업 차단
            if (_isPaused || _isResumingCountdown || conductor == null || !conductor.IsPlaying) return;
            _isPaused = true;
            PlayClickSfx();
            conductor.PauseSong();
            SetGameplayHudVisible(false);
            if (pausePanelRoot != null) pausePanelRoot.SetActive(true);
            RefreshOffsetLabel();
        }

        public void Resume()
        {
            if (!_isPaused || _isResumingCountdown) return;
            PlayClickSfx();
            _isPaused = false;
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            SetGameplayHudVisible(true);
            if (_resumeCoroutine != null) StopCoroutine(_resumeCoroutine);
            _resumeCoroutine = StartCoroutine(ResumeCountdownRoutine());
        }

        private void SetGameplayHudVisible(bool visible)
        {
            if (topHudGroup != null)
            {
                topHudGroup.alpha = visible ? 1f : 0f;
                topHudGroup.interactable = visible;
                topHudGroup.blocksRaycasts = visible;
            }
            if (centerHudGroup != null)
            {
                centerHudGroup.alpha = visible ? 1f : 0f;
            }
        }

        private System.Collections.IEnumerator ResumeCountdownRoutine()
        {
            _isResumingCountdown = true;
            if (_hudUi == null) _hudUi = FindAnyObjectByType<RhythmHudUI>(FindObjectsInactive.Include);

            string[] steps = { "3", "2", "1" };
            foreach (string s in steps)
            {
                if (_hudUi != null) _hudUi.ShowResumeCountdown(s);
                PlayClickSfx(0.24f);
                yield return new WaitForSecondsRealtime(0.45f);
            }

            if (_hudUi != null) _hudUi.ShowResumeCountdown("GO!");
            _isResumingCountdown = false;
            _resumeCoroutine = null;
            if (conductor != null) conductor.ResumeSong();
        }

        public void Retry()
        {
            PlayClickSfx();
            if (_resumeCoroutine != null) { StopCoroutine(_resumeCoroutine); _resumeCoroutine = null; }
            _isResumingCountdown = false;
            _isPaused = false;
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            SetGameplayHudVisible(true);
            if (conductor != null) conductor.RestartSong();
        }

        public void RecalibrateHeight()
        {
            PlayClickSfx();
            if (heightCalibrator != null)
            {
                heightCalibrator.RecalibrateToCurrentHeadHeight();
            }
        }

        private void AdjustOffsetMs(int deltaMs)
        {
            PlayClickSfx(0.26f);
            double curSec = HighScoreStore.GetUserAudioOffsetSeconds();
            HighScoreStore.SetUserAudioOffsetSeconds(curSec + deltaMs * 0.001);
            RefreshOffsetLabel();
        }

        private void PlayClickSfx(float vol = 0.34f)
        {
            if (_sfxSource != null && clickClip != null)
            {
                _sfxSource.PlayOneShot(clickClip, vol);
            }
        }

        private void RefreshOffsetLabel()
        {
            if (syncOffsetText == null) return;
            int ms = Mathf.RoundToInt((float)(HighScoreStore.GetUserAudioOffsetSeconds() * 1000.0));
            syncOffsetText.text = $"SYNC   {(ms >= 0 ? "+" : "")}{ms} ms";
        }

        public void GoToLobby()
        {
            _isPaused = false;
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            GameSessionManager.Instance.GoToLobby();
        }

        public void GoToSongSelect()
        {
            _isPaused = false;
            if (pausePanelRoot != null) pausePanelRoot.SetActive(false);
            GameSessionManager.Instance.GoToSongSelect();
        }

        public void Configure(
            RhythmConductor rhythmConductor,
            CockpitHeightCalibrator calibrator,
            GameObject panelRoot,
            Button resume,
            Button retry,
            Button recalibrate,
            Button offsetMinus,
            Button offsetPlus,
            Button songSelect,
            TMP_Text offsetLabel,
            Button lobby = null,
            Button hudPause = null,
            AudioClip uiClickSfx = null,
            CanvasGroup topHud = null,
            CanvasGroup centerHud = null)
        {
            conductor = rhythmConductor;
            heightCalibrator = calibrator;
            pausePanelRoot = panelRoot;
            resumeButton = resume;
            retryButton = retry;
            recalibrateHeightButton = recalibrate;
            offsetMinusButton = offsetMinus;
            offsetPlusButton = offsetPlus;
            songSelectButton = songSelect;
            syncOffsetText = offsetLabel;
            lobbyButton = lobby;
            hudPauseButton = hudPause;
            if (uiClickSfx != null) clickClip = uiClickSfx;
            if (topHud != null) topHudGroup = topHud;
            if (centerHud != null) centerHudGroup = centerHud;
        }
    }
}
