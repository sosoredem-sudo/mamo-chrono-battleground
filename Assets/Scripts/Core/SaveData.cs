using System;

namespace MAMO.Core
{
    public enum GraphicsQualityPreset
    {
        Low = 0,
        Balanced = 1,
        High = 2
    }

    /// <summary>
    /// Local player progress and device settings serialized to JSON via Unity JsonUtility.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public int saveVersion = 1;
        public int bestKills;
        public int totalKills;
        public int matchesPlayed;
        public int matchesWon;
        public float bestSurvivalSeconds;
        public int graphicsPreset = (int)GraphicsQualityPreset.Balanced;
        public float masterVolume = 0.85f;
        public float aimSensitivity = 1.0f;
        public bool invertY;
        public int targetFps = 60;
        public string lastSavedUtc = "";

        public void Sanitize()
        {
            if (saveVersion < 1) saveVersion = 1;
            bestKills = Math.Max(0, bestKills);
            totalKills = Math.Max(bestKills, totalKills);
            matchesPlayed = Math.Max(0, matchesPlayed);
            matchesWon = Math.Clamp(matchesWon, 0, Math.Max(matchesPlayed, matchesWon));
            bestSurvivalSeconds = Math.Max(0f, bestSurvivalSeconds);
            graphicsPreset = Math.Clamp(graphicsPreset, (int)GraphicsQualityPreset.Low, (int)GraphicsQualityPreset.High);
            masterVolume = Math.Clamp(masterVolume, 0f, 1f);
            aimSensitivity = Math.Clamp(aimSensitivity, 0.25f, 3.0f);
            targetFps = targetFps <= 30 ? 30 : (targetFps >= 90 ? 90 : 60);
        }

        public void RecordMatchResult(int kills, float survivalSeconds, bool won)
        {
            matchesPlayed++;
            totalKills += Math.Max(0, kills);
            if (kills > bestKills) bestKills = kills;
            if (survivalSeconds > bestSurvivalSeconds) bestSurvivalSeconds = survivalSeconds;
            if (won) matchesWon++;
            lastSavedUtc = DateTime.UtcNow.ToString("o");
            Sanitize();
        }
    }
}
