using System;

namespace UnityTemplate.Core
{
    /// <summary>Everything that is persisted between sessions, as plain JsonUtility-friendly fields; bump version when the layout changes.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;

        public long credits;
        public long premiumCredits;
        public int lastDailyCreditsDay = -1;
        public long lastHourlyCreditsTicks;
        public bool adsRemoved;

        public long totalExperience;

        public int[] stageRatings = Array.Empty<int>();
        public int highScore;

        public int timesOpened;
        public long totalPlayTimeTicks;
        public long firstOpenDateTicks;
        public int anniversariesClaimed;
        public int lastDailyBonusDay = -1;
        public int dailyBonusStreak;
        public int pendingWheelSegment = -1;
        public bool welcomeRewardPending;

        public float volume = 1f;
        public bool muted;
        public bool darkMode;

        public bool accessibilitySaved;
        public int textSize;
        public bool boldText;
        public bool highContrast;
        public bool reduceMotion;
        public bool effectsOff;

        public bool usageDataAnswered;
        public bool usageDataAllowed;

        public string[] unlockedAchievements = Array.Empty<string>();

        /// <summary>The week the weekly fields below belong to; int.MinValue, which never matches a real week, until the first save.</summary>
        public int weeklyAchievementsWeek = int.MinValue;
        public string[] unlockedWeeklyAchievements = Array.Empty<string>();
        public long weeklyExperienceGained;
        public int weeklyStagesCompleted;
        public long weeklyPlayTimeStartTicks;
    }
}
