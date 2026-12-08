using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VRRhythmBeat.Core;

namespace VRRhythmBeat.UI
{
    /// <summary>
    /// 04_Result 씬의 스테이지 결과 표시 및 재도전/곡 선택/로비 복귀 VR UI 컨트롤러.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class ResultUIController : MonoBehaviour
    {
        [Header("Result Texts")]
        [SerializeField] private TMP_Text songHeaderText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text accuracyText;
        [SerializeField] private TMP_Text breakdownText;

        [Header("Navigation Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button songSelectButton;
        [SerializeField] private Button lobbyButton;

        [Header("Audio")]
        [SerializeField] private AudioClip customFanfareClip;
        [SerializeField] private AudioClip customClickClip;

        private AudioSource _sfxSource;
        private AudioClip _fanfareClip;
        private AudioClip _clickClip;

        private void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _fanfareClip = customFanfareClip != null ? customFanfareClip : ProceduralAudioFactory.CreateNoteHitChimeSfx(true);
            _clickClip = customClickClip != null ? customClickClip : _fanfareClip;

            if (retryButton != null) retryButton.onClick.AddListener(OnClickRetry);
            if (songSelectButton != null) songSelectButton.onClick.AddListener(OnClickSongSelect);
            if (lobbyButton != null) lobbyButton.onClick.AddListener(OnClickLobby);
        }

        private void OnEnable()
        {
            PlayResultData result;
            bool isNewRecord = false;
            if (GameSessionManager.HasInstance && GameSessionManager.Instance.HasResult)
            {
                result = GameSessionManager.Instance.LastResult;
                if (GameSessionManager.Instance.ConsumePendingResultSave())
                {
                    isNewRecord = HighScoreStore.SaveResult(result);
                }
            }
            else
            {
                // 결과 패널을 단독 확인할 때의 기본 표시값
                result = new PlayResultData
                {
                    songTitle = "Fade - VR Arcade",
                    difficultyLabel = "NORMAL",
                    score = 0,
                    maxCombo = 0,
                    perfectCount = 0,
                    goodCount = 0,
                    missCount = 0
                };
            }

            DisplayResult(result, isNewRecord);

            if (_sfxSource != null && _fanfareClip != null)
            {
                _sfxSource.PlayOneShot(_fanfareClip, 0.35f);
            }
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;

            if (kb.rKey.wasPressedThisFrame) OnClickRetry();
            else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) OnClickSongSelect();
            else if (kb.escapeKey.wasPressedThisFrame) OnClickLobby();
        }

        private void DisplayResult(PlayResultData result, bool isNewRecord)
        {
            if (songHeaderText != null)
            {
                songHeaderText.text = $"{result.songTitle}   |   {result.difficultyLabel}";
                songHeaderText.color = SongSelectUIController.GetDifficultyColor(result.difficultyLabel);
            }

            string grade = result.Grade;
            if (gradeText != null)
            {
                gradeText.text = grade;
                gradeText.color = GetGradeColor(grade);
            }

            if (scoreText != null)
            {
                scoreText.text = isNewRecord
                    ? $"FINAL SCORE   {result.score:N0}   <color=#F2D479>NEW RECORD!</color>"
                    : $"FINAL SCORE   {result.score:N0}";
            }

            if (accuracyText != null)
            {
                accuracyText.text = $"ACCURACY  {result.AccuracyPercent:0.0}%     |     MAX COMBO  {result.maxCombo}";
            }

            if (breakdownText != null)
            {
                breakdownText.text =
                    $"PERFECT  {result.perfectCount}      |      GOOD  {result.goodCount}      |      MISS  {result.missCount}";
            }
        }

        private static Color GetGradeColor(string grade)
        {
            switch (grade)
            {
                case "S+": return new Color(0.95f, 0.84f, 0.46f);
                case "S":  return new Color(0.50f, 0.84f, 0.96f);
                case "A":  return new Color(0.48f, 0.84f, 0.66f);
                case "B":  return new Color(0.90f, 0.68f, 0.44f);
                default:   return new Color(0.84f, 0.56f, 0.54f);
            }
        }

        public void OnClickRetry()
        {
            if (_sfxSource != null && _clickClip != null) _sfxSource.PlayOneShot(_clickClip, 0.34f);
            GameSessionManager.Instance.StartSelectedSong();
        }

        public void OnClickSongSelect()
        {
            if (_sfxSource != null && _clickClip != null) _sfxSource.PlayOneShot(_clickClip, 0.34f);
            GameSessionManager.Instance.GoToSongSelect();
        }

        public void OnClickLobby()
        {
            if (_sfxSource != null && _clickClip != null) _sfxSource.PlayOneShot(_clickClip, 0.34f);
            GameSessionManager.Instance.GoToLobby();
        }

        public void Configure(
            TMP_Text header,
            TMP_Text grade,
            TMP_Text score,
            TMP_Text accuracy,
            TMP_Text breakdown,
            Button retry,
            Button select,
            Button lobby,
            AudioClip fanfareSfx = null,
            AudioClip clickSfx = null)
        {
            songHeaderText = header;
            gradeText = grade;
            scoreText = score;
            accuracyText = accuracy;
            breakdownText = breakdown;
            retryButton = retry;
            songSelectButton = select;
            lobbyButton = lobby;
            if (fanfareSfx != null) customFanfareClip = fanfareSfx;
            if (clickSfx != null) customClickClip = clickSfx;
        }
    }
}
