using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Serialization;

namespace UnityTemplate.Achievements
{
    /// <summary>Designer-editable definitions of the permanent achievements (reward, icon; their texts are the Game table's Achievement.&lt;name&gt;.Title and .Description), plus the weekly pool, how many each week takes and the weekly icon.</summary>
    [CreateAssetMenu(fileName = "AchievementCatalogue", menuName = "Unity Template/Achievement Catalogue")]
    public class AchievementCatalogue : ScriptableObject
    {
        [SerializeField] private AchievementDefinition[] permanentAchievements = Array.Empty<AchievementDefinition>();
        [Tooltip("The weekly achievements to choose from. Each week takes Weekly Count of them, by rotation or as the Remote Config schedule names them.")]
        [SerializeField] private WeeklyAchievementDefinition[] weeklyPool = Array.Empty<WeeklyAchievementDefinition>();
        [Tooltip("How many weekly achievements each week has.")]
        [SerializeField] private int weeklyCount = 3;
        [Tooltip("The icon shown on every weekly achievement.")]
        [FormerlySerializedAs("dynamicAchievementIcon")] [SerializeField] private AssetReferenceSprite weeklyAchievementIcon;

        public AchievementDefinition[] PermanentAchievements => permanentAchievements;
        public WeeklyAchievementDefinition[] WeeklyPool => weeklyPool;
        public int WeeklyCount => weeklyCount;
        public AssetReferenceSprite WeeklyAchievementIcon => weeklyAchievementIcon;
    }

    /// <summary>One permanent achievement as authored in the AchievementCatalogue asset, with its optional Google Play Games id.</summary>
    [Serializable]
    public struct AchievementDefinition
    {
        public Achievement achievement;
        public int reward;
        public AssetReferenceSprite icon;
        [Tooltip("The achievement's id in Google Play Console (Play Games Services > Achievements); leave empty to keep it in the game only.")]
        public string googlePlayId;
    }
}
