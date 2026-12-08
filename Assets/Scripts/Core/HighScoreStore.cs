using UnityEngine;

namespace VRRhythmBeat.Core
{
    /// <summary>
    /// 곡·난이도별 최고 점수, 최고 랭크(S+/S/A/B/C), 최대 콤보 및
    /// 유저 오디오 싱크 오프셋(ms)을 PlayerPrefs에 영구 저장하는 로컬 세이브 매니저.
    /// </summary>
    public static class HighScoreStore
    {
        private const string AudioOffsetKey = "VRRhythmBeat_UserAudioOffsetSec";
        private const string MasterVolumeKey = "VRRhythmBeat_MasterVolume";

        public struct Record
        {
            public bool hasPlayed;
            public int bestScore;
            public int bestMaxCombo;
            public float bestAccuracy;
            public string bestGrade;
        }

        public static string GetChartKey(BeatmapData data)
        {
            if (data == null) return "Unknown";
            return $"{data.songTitle}_{data.difficultyLabel}";
        }

        public static string GetChartKey(string songTitle, string difficultyLabel)
        {
            return $"{songTitle}_{difficultyLabel}";
        }

        public static Record LoadRecord(string chartKey)
        {
            string prefix = "VRBeat_Rec_" + chartKey + "_";
            bool played = PlayerPrefs.GetInt(prefix + "Played", 0) == 1;
            return new Record
            {
                hasPlayed = played,
                bestScore = PlayerPrefs.GetInt(prefix + "Score", 0),
                bestMaxCombo = PlayerPrefs.GetInt(prefix + "Combo", 0),
                bestAccuracy = PlayerPrefs.GetFloat(prefix + "Acc", 0f),
                bestGrade = PlayerPrefs.GetString(prefix + "Grade", "-")
            };
        }

        /// <summary>
        /// 플레이 결과를 저장하고 신기록(New High Score) 여부를 반환합니다.
        /// </summary>
        public static bool SaveResult(PlayResultData result)
        {
            string key = GetChartKey(result.songTitle, result.difficultyLabel);
            string prefix = "VRBeat_Rec_" + key + "_";

            Record prev = LoadRecord(key);
            bool isNewBest = !prev.hasPlayed || result.score > prev.bestScore;

            PlayerPrefs.SetInt(prefix + "Played", 1);

            if (isNewBest)
            {
                PlayerPrefs.SetInt(prefix + "Score", result.score);
                PlayerPrefs.SetString(prefix + "Grade", result.Grade);
            }

            if (result.maxCombo > prev.bestMaxCombo)
            {
                PlayerPrefs.SetInt(prefix + "Combo", result.maxCombo);
            }

            if (result.AccuracyPercent > prev.bestAccuracy)
            {
                PlayerPrefs.SetFloat(prefix + "Acc", result.AccuracyPercent);
            }

            PlayerPrefs.Save();
            return isNewBest;
        }

        public static double GetUserAudioOffsetSeconds()
        {
            return PlayerPrefs.GetFloat(AudioOffsetKey, 0f);
        }

        public static void SetUserAudioOffsetSeconds(double offsetSeconds)
        {
            float clamped = Mathf.Clamp((float)offsetSeconds, -0.30f, 0.30f);
            PlayerPrefs.SetFloat(AudioOffsetKey, clamped);
            PlayerPrefs.Save();
        }

        public static float GetMasterVolume()
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(MasterVolumeKey, 1.0f));
        }

        public static void SetMasterVolume(float volume01)
        {
            float clamped = Mathf.Clamp01(volume01);
            PlayerPrefs.SetFloat(MasterVolumeKey, clamped);
            PlayerPrefs.Save();
            AudioListener.volume = clamped;
        }

        public static void ApplyMasterVolumeToAudioListener()
        {
            AudioListener.pause = false;
            AudioListener.volume = GetMasterVolume();
        }
    }
}
