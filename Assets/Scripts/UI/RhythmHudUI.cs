using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VRRhythmBeat.Core;
using VRRhythmBeat.Gameplay;

namespace VRRhythmBeat.UI
{
    /// <summary>
    /// VR U자형 터널 전방에 띄워 점수, 콤보, 실시간 판정(PERFECT / GOOD / MISS)과
    /// 재시작/곡 선택 복귀 버튼을 제공하는 World-Space HUD.
    /// </summary>
    public class RhythmHudUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private JudgmentManager judgmentManager;
        [SerializeField] private RhythmConductor conductor;

        [Header("Text Elements")]
        [SerializeField] private TMP_Text songTitleText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text comboLabelText;
        [SerializeField] private TMP_Text comboText;
        [SerializeField] private TMP_Text judgmentText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text timeProgressText;

        [Header("Progress Bar")]
        [SerializeField] private Image progressFillImage;

        [Header("Optional Action Buttons")]
        [SerializeField] private Button retryButton;
        [SerializeField] private Button exitToSongSelectButton;

        [Header("Judgment Popup Animation (Perfect=Blue / Good=Green / Miss=Coral)")]
        [SerializeField] private float popupDuration = 0.45f;
        [SerializeField] private Color perfectColor = new Color(0.32f, 0.74f, 1.00f);
        [SerializeField] private Color goodColor = new Color(0.30f, 0.88f, 0.52f);
        [SerializeField] private Color missColor = new Color(0.90f, 0.46f, 0.46f);

        private float _popupTimer;
        private bool _hasShownFirstJudgment;

        private void OnEnable()
        {
            if (judgmentManager != null)
            {
                judgmentManager.OnJudgment += HandleJudgment;
                judgmentManager.OnScoreUpdated += HandleScoreUpdated;
            }

            if (conductor != null)
            {
                conductor.OnSongStarted += HandleSongStarted;
                conductor.OnSongFinished += HandleSongFinished;
            }
        }

        private void OnDisable()
        {
            if (judgmentManager != null)
            {
                judgmentManager.OnJudgment -= HandleJudgment;
                judgmentManager.OnScoreUpdated -= HandleScoreUpdated;
            }

            if (conductor != null)
            {
                conductor.OnSongStarted -= HandleSongStarted;
                conductor.OnSongFinished -= HandleSongFinished;
            }
        }

        private void Awake()
        {
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(() =>
                {
                    if (conductor != null) conductor.RestartSong();
                });
            }

            if (exitToSongSelectButton != null)
            {
                exitToSongSelectButton.onClick.AddListener(() =>
                {
                    GameSessionManager.Instance.GoToSongSelect();
                });
            }
        }

        private void Start()
        {
            RefreshStaticLabels();
            HandleScoreUpdated(0, 0, 0);
            if (judgmentText != null)
            {
                judgmentText.text = "READY";
                judgmentText.color = Color.white;
            }
        }

        private void Update()
        {
            if (conductor != null && conductor.IsPlaying)
            {
                if (progressFillImage != null)
                {
                    progressFillImage.fillAmount = conductor.Progress01;
                }

                if (timeProgressText != null)
                {
                    int cur = Mathf.Max(0, Mathf.FloorToInt((float)conductor.ElapsedDisplaySeconds));
                    int tot = Mathf.Max(1, Mathf.FloorToInt((float)conductor.TotalDisplaySeconds));
                    timeProgressText.text = $"{cur / 60}:{cur % 60:00}  /  {tot / 60}:{tot % 60:00}";
                }
            }

            if (!_hasShownFirstJudgment && conductor != null && conductor.IsPlaying && judgmentText != null)
            {
                double remain = conductor.FirstNoteTime - conductor.SongPosition;
                if (remain > 0.15 && remain <= 3.5)
                {
                    int sec = Mathf.CeilToInt((float)remain);
                    judgmentText.text = sec.ToString();
                    judgmentText.color = new Color(1f, 0.85f, 0.25f);
                }
                else if (remain <= 0.15 && remain > -0.4)
                {
                    judgmentText.text = "GO!";
                    judgmentText.color = perfectColor;
                }
            }

            if (_popupTimer > 0f && judgmentText != null)
            {
                _popupTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_popupTimer / Mathf.Max(0.01f, popupDuration));
                float scale = Mathf.Lerp(1.0f, 1.25f, t);
                judgmentText.transform.localScale = Vector3.one * scale;
            }
        }

        private void HandleSongStarted()
        {
            _hasShownFirstJudgment = false;
            RefreshStaticLabels();
            if (judgmentText != null)
            {
                judgmentText.text = "READY";
                judgmentText.color = perfectColor;
                _popupTimer = popupDuration;
            }
        }

        private void HandleSongFinished()
        {
            if (judgmentText != null)
            {
                judgmentText.text = "STAGE CLEAR!";
                judgmentText.color = new Color(1f, 0.85f, 0.25f);
                judgmentText.transform.localScale = Vector3.one * 1.15f;
                _popupTimer = 0f;
            }
        }

        public void ShowResumeCountdown(string label)
        {
            if (judgmentText == null) return;
            judgmentText.text = label;
            judgmentText.color = label == "GO!" ? perfectColor : new Color(1f, 0.88f, 0.42f);
            _popupTimer = popupDuration * 0.85f;
        }

        private void HandleJudgment(JudgmentType type, int laneIndex, float signedTimeError)
        {
            _hasShownFirstJudgment = true;
            if (judgmentText == null) return;

            // Good 또는 미세하게 치우친 Perfect(|오차| > 32ms) 시 FAST/SLOW 싱크 힌트 병기
            string timingHint = "";
            if (type == JudgmentType.Good || (type == JudgmentType.Perfect && Mathf.Abs(signedTimeError) > 0.032f))
            {
                timingHint = signedTimeError > 0f
                    ? "\n<size=46%><color=#7CCEFF>FAST</color></size>"
                    : "\n<size=46%><color=#F5C96B>SLOW</color></size>";
            }

            switch (type)
            {
                case JudgmentType.Perfect:
                    judgmentText.text = "PERFECT" + timingHint;
                    judgmentText.color = perfectColor;
                    break;
                case JudgmentType.Good:
                    judgmentText.text = "GOOD" + timingHint;
                    judgmentText.color = goodColor;
                    break;
                case JudgmentType.Miss:
                    judgmentText.text = "MISS";
                    judgmentText.color = missColor;
                    break;
            }

            _popupTimer = popupDuration;
            UpdateStatsText();
        }

        private void HandleScoreUpdated(int score, int combo, int maxCombo)
        {
            if (scoreText != null)
            {
                scoreText.text = $"{score:N0}";
            }

            if (comboLabelText != null)
            {
                if (combo > 0)
                {
                    int mult = judgmentManager != null ? judgmentManager.ScoreMultiplier : 1;
                    comboLabelText.text = mult > 1 ? $"COMBO   x{mult}" : "COMBO";
                    comboLabelText.color = mult > 1
                        ? new Color(0.90f, 0.77f, 0.42f, 0.92f)
                        : new Color(0.75f, 0.82f, 0.90f, 0.72f);
                }
                else
                {
                    comboLabelText.text = "";
                }
            }

            if (comboText != null)
            {
                if (combo > 0)
                {
                    comboText.text = combo.ToString();
                    comboText.color = combo >= 20
                        ? new Color(0.93f, 0.80f, 0.46f, 1f)
                        : new Color(0.95f, 0.96f, 0.98f, 1f);
                }
                else
                {
                    comboText.text = "";
                }
            }

            UpdateStatsText();
        }

        private void UpdateStatsText()
        {
            if (statsText == null || judgmentManager == null) return;
            statsText.text =
                $"PERFECT {judgmentManager.PerfectCount}   |   GOOD {judgmentManager.GoodCount}   |   MISS {judgmentManager.MissCount}   |   MAX {judgmentManager.MaxCombo}";
        }

        private void RefreshStaticLabels()
        {
            if (songTitleText != null && conductor != null && conductor.Beatmap != null)
            {
                songTitleText.text = $"{conductor.Beatmap.songTitle}  |  {conductor.Beatmap.difficultyLabel}";
            }
        }

        public void Configure(
            JudgmentManager manager,
            RhythmConductor rhythmConductor,
            TMP_Text title,
            TMP_Text score,
            TMP_Text combo,
            TMP_Text judgment,
            TMP_Text stats,
            Button retryBtn = null,
            Button exitBtn = null,
            Image progressFill = null,
            TMP_Text progressTime = null,
            TMP_Text comboLabel = null)
        {
            judgmentManager = manager;
            conductor = rhythmConductor;
            songTitleText = title;
            scoreText = score;
            comboLabelText = comboLabel;
            comboText = combo;
            judgmentText = judgment;
            statsText = stats;
            retryButton = retryBtn;
            exitToSongSelectButton = exitBtn;
            progressFillImage = progressFill;
            timeProgressText = progressTime;
        }
    }
}
