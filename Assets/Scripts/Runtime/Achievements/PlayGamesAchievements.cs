using System;
using System.Collections.Generic;
using UnityEngine;
using UnityTemplate.Core;
#if UNITY_ANDROID
using GooglePlayGames;
using GooglePlayGames.BasicApi;
#endif

namespace UnityTemplate.Achievements
{
    /// <summary>Mirrors the achievements to Google Play Games on Android: signs in at start-up, reports every achievement already unlocked and then each new unlock, for achievements with a Google Play id in the AchievementCatalogue. Off until Play Games is enabled on GameInitialiser.</summary>
    public sealed class PlayGamesAchievements : IDisposable
    {
        private readonly AchievementService achievements;
        private readonly bool isEnabled;
        private readonly Dictionary<Achievement, string> playIds = new();
        private bool isListening;

        public bool IsActive => isEnabled && Application.platform == RuntimePlatform.Android;
        public bool IsSignedIn { get; private set; }

        /// <summary>Creates the service and looks up each achievement's Google Play id once.</summary>
        public PlayGamesAchievements(AchievementService achievements, AchievementCatalogue catalogue, bool isEnabled)
        {
            this.achievements = achievements;
            this.isEnabled = isEnabled;
            foreach (var definition in catalogue.PermanentAchievements)
            {
                if (!string.IsNullOrWhiteSpace(definition.googlePlayId))
                {
                    playIds[definition.achievement] = definition.googlePlayId;
                }
            }
        }

        /// <summary>Signs in to Play Games (silently, as Play Games v2 does); called once from GameInitialiser.Start, and does nothing off Android or while disabled.</summary>
        public void Initialise()
        {
            if (!IsActive)
            {
                return;
            }
#if UNITY_ANDROID
            PlayGamesPlatform.Activate();
            PlayGamesPlatform.Instance.Authenticate(OnSignedIn);
#endif
        }

        /// <summary>Stops reporting unlocks.</summary>
        public void Dispose()
        {
            if (isListening)
            {
                achievements.AchievementUnlocked -= Report;
            }
        }

#if UNITY_ANDROID
        /// <summary>Once signed in, reports every achievement already unlocked (Play ignores repeats) and listens for new ones.</summary>
        private void OnSignedIn(SignInStatus status)
        {
            if (status != SignInStatus.Success)
            {
                GameLog.Info("Play Games sign-in did not succeed: " + status);
                return;
            }
            IsSignedIn = true;
            foreach (var achievement in achievements.PermanentAchievements)
            {
                if (achievement.IsUnlocked)
                {
                    Report(achievement);
                }
            }
            achievements.AchievementUnlocked += Report;
            isListening = true;
        }
#endif

        /// <summary>Unlocks a permanent achievement on Play Games if it has a Google Play id; weekly ones stay in the game, because Play Games achievements can't be reset or rotated.</summary>
        private void Report(AchievementInfo achievement)
        {
            if (!IsSignedIn || achievement is not PermanentAchievementInfo permanent || !playIds.TryGetValue(permanent.Id, out var playId))
            {
                return;
            }
#if UNITY_ANDROID
            PlayGamesPlatform.Instance.UnlockAchievement(playId, isSuccess =>
            {
                if (!isSuccess)
                {
                    Debug.LogWarning("Play Games did not accept the unlock of " + achievement.Key);
                }
            });
#endif
        }
    }
}
