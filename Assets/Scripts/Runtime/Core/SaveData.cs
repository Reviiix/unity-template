using System;

namespace UnityTemplate.Core
{
    /// <summary>Everything that is persisted between sessions, as plain JsonUtility-friendly fields; bump version when the layout changes. Version 2 added stageExits.</summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 2;

        public int version = CurrentVersion;

        public long credits;
        public long premiumCredits;
        public int lastDailyCreditsDay = -1;
        public long lastHourlyCreditsTicks;
        public bool adsRemoved;

        public long totalExperience;

        public int[] stageRatings = Array.Empty<int>();
        /// <summary>Per stage, one bit per StageExit it has been finished through (bit 0 normal, bit 1 secret), same order as stageRatings. Older saves lack it.</summary>
        public int[] stageExits = Array.Empty<int>();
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

        /// <summary>The locale code of the language the player chose in Settings, such as "fr"; empty to follow the device language.</summary>
        public string languageCode = string.Empty;
    }
}
