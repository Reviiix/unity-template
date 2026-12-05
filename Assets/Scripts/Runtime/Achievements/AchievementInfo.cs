using UnityEngine.AddressableAssets;

namespace UnityTemplate.Achievements
{
    /// <summary>An achievement at runtime: its id, display texts, reward, icon and whether the player has unlocked it.</summary>
    public class AchievementInfo
    {
        /// <summary>A stable id: the Achievement name of a permanent achievement, or the weekly pool id of a weekly one.</summary>
        public string Key { get; }
        public string Title { get; }
        public string Description { get; }
        public int Reward { get; }
        public AssetReferenceSprite Icon { get; }
        public bool IsUnlocked { get; internal set; }

        /// <summary>Creates the runtime entry.</summary>
        public AchievementInfo(string key, string title, string description, int reward, AssetReferenceSprite icon)
        {
            Key = key;
            Title = title;
            Description = description;
            Reward = reward;
            Icon = icon;
        }
    }

    /// <summary>A permanent achievement at runtime; its title is the Achievement name with spaces before each capital letter.</summary>
    public sealed class PermanentAchievementInfo : AchievementInfo
    {
        public Achievement Id { get; }

        /// <summary>Creates the runtime entry from an Achievement id.</summary>
        public PermanentAchievementInfo(Achievement id, string description, int reward, AssetReferenceSprite icon)
            : base(id.ToString(), Utilities.StringUtilities.AddSpacesBeforeCapitals(id.ToString()), description, reward, icon)
        {
            Id = id;
        }
    }
}
