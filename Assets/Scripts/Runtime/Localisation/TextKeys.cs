namespace UnityTemplate.Localisation
{
    /// <summary>The Game string table keys that code looks up through LocalisationService.Get; a test checks every one has a text in every language. Texts set in the Inspector use a LocalizeStringEvent instead.</summary>
    public static class TextKeys
    {
        public const string Claim = "Common.Claim";
        public const string Loading = "Common.Loading";
        public const string Yes = "Common.Yes";
        public const string No = "Common.No";
        public const string Start = "MainMenu.Start";
        public const string Continue = "MainMenu.Continue";
        public const string StageSelectionTitle = "StageSelection.Title";
        public const string PlayStage = "StageSelection.Play";
        public const string AreaNumber = "StageSelection.Area";
        public const string StageSpoken = "StageSelection.StageSpoken";
        public const string TimePlayed = "Statistics.TimePlayed";
        public const string TimesOpened = "Statistics.TimesOpened";
        public const string LongestSession = "Statistics.LongestSession";
        public const string TotalRewards = "Statistics.TotalRewards";
        public const string TotalAchievements = "Statistics.TotalAchievements";
        public const string ExperienceSpoken = "Experience.Spoken";
        public const string Watch = "Store.Watch";
        public const string Buy = "Store.Buy";
        public const string WatchAdDescription = "Store.WatchAdDescription";
        public const string DailyCreditsDescription = "Store.DailyCreditsDescription";
        public const string HourlyCreditsEveryHour = "Store.HourlyCreditsEveryHour";
        public const string HourlyCreditsEveryHours = "Store.HourlyCreditsEveryHours";
        public const string RestoreSucceeded = "Store.RestoreSucceeded";
        public const string RestoreFailed = "Store.RestoreFailed";
        public const string ConfirmationTitle = "Confirmation.Title";
        public const string ResetAllMessage = "Confirmation.ResetAllMessage";
        public const string UsageDataTitle = "UsageData.Title";
        public const string UsageDataMessage = "UsageData.Message";
        public const string UsageDataNoThanks = "UsageData.NoThanks";
        public const string WelcomeTitle = "FirstOpen.Title";
        public const string AnniversaryMessage = "Anniversary.Message";
        public const string SpinWheel = "DailyBonus.SpinWheel";
        public const string WheelWin = "DailyBonus.WheelWin";
        public const string ConsecutiveBonus = "DailyBonus.ConsecutiveBonus";
        public const string WheelWinSpoken = "DailyBonus.WheelWinSpoken";
        public const string LinkOpening = "Notice.LinkOpening";
        public const string CheatsWeeklyAchievement = "Cheats.WeeklyAchievement";
        public const string CheatsAchievementsOff = "Cheats.AchievementsOff";
        public const string CheatsAllUnlocked = "Cheats.AllUnlocked";

        /// <summary>Returns the title key of a permanent achievement.</summary>
        public static string AchievementTitle(string achievementName)
        {
            return "Achievement." + achievementName + ".Title";
        }

        /// <summary>Returns the description key of a permanent achievement.</summary>
        public static string AchievementDescription(string achievementName)
        {
            return "Achievement." + achievementName + ".Description";
        }

        /// <summary>Returns the description key of a weekly achievement goal.</summary>
        public static string WeeklyGoal(string goalName)
        {
            return "WeeklyGoal." + goalName;
        }
    }
}
