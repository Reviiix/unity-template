using UnityEngine.AddressableAssets;
using UnityTemplate.Localisation;

namespace UnityTemplate.Achievements
{
    /// <summary>An achievement at runtime: its id, the Game table keys of its texts, reward, icon and whether the player has unlocked it.</summary>
    public class AchievementInfo
    {
        /// <summary>A stable id: the Achievement name of a permanent achievement, or the weekly pool id of a weekly one.</summary>
        public string Key { get; }
        public string TitleKey { get; }
        public string DescriptionKey { get; }

        /// <summary>The number the description names, such as a weekly goal's target; its {0}.</summary>
        public int DescriptionValue { get; }
        public int Reward { get; }
        public AssetReferenceSprite Icon { get; }
        public bool IsUnlocked { get; internal set; }

        /// <summary>Creates the runtime entry.</summary>
        public AchievementInfo(string key, string titleKey, string descriptionKey, int descriptionValue, int reward, AssetReferenceSprite icon)
        {
            Key = key;
            TitleKey = titleKey;
            DescriptionKey = descriptionKey;
            DescriptionValue = descriptionValue;
            Reward = reward;
            Icon = icon;
        }

        /// <summary>Returns the title in the selected language.</summary>
        public string GetTitle(ITextSource texts)
        {
            return texts.Get(TitleKey);
        }

        /// <summary>Returns the description in the selected language.</summary>
        public string GetDescription(ITextSource texts)
        {
            return texts.Get(DescriptionKey, DescriptionValue);
        }
    }

    /// <summary>A permanent achievement at runtime; its texts are the Game table's Achievement.&lt;name&gt;.Title and .Description.</summary>
    public sealed class PermanentAchievementInfo : AchievementInfo
    {
        public Achievement Id { get; }

        /// <summary>Creates the runtime entry from an Achievement id.</summary>
        public PermanentAchievementInfo(Achievement id, int reward, AssetReferenceSprite icon)
            : base(id.ToString(), TextKeys.AchievementTitle(id.ToString()), TextKeys.AchievementDescription(id.ToString()), 0, reward, icon)
        {
            Id = id;
        }
    }
}
