using System;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace UnityTemplate.Progression
{
    /// <summary>Designer-editable list of stage groups (areas) with each stage's Addressable scene, optional name and optional StageMap; an empty scene slot shows as a locked stage.</summary>
    [CreateAssetMenu(fileName = "StageCatalogue", menuName = "Unity Template/Stage Catalogue")]
    public class StageCatalogue : ScriptableObject
    {
        [SerializeField] private StageGroup[] groups = Array.Empty<StageGroup>();
        [Tooltip("Unlock every stage from the start, for collections where nothing is rated.")]
        [SerializeField] private bool allStagesUnlocked;

        public int GroupCount => groups.Length;
        public bool AllStagesUnlocked => allStagesUnlocked;

        /// <summary>Returns how many stages a group contains.</summary>
        public int GetStageCount(int group)
        {
            return groups[group].scenes.Length;
        }

        /// <summary>Returns the total number of stages across every group.</summary>
        public int GetTotalStageCount()
        {
            var total = 0;
            foreach (var group in groups) total += group.scenes.Length;
            return total;
        }

        /// <summary>Converts a group and stage number into one index across all stages, used for ratings.</summary>
        public int GetStageIndex(int group, int stage)
        {
            var index = 0;
            for (var i = 0; i < group; i++) index += groups[i].scenes.Length;
            return index + stage;
        }

        /// <summary>Returns the stage's scene reference, which is invalid when no scene has been assigned yet.</summary>
        public AssetReference GetScene(int group, int stage)
        {
            return groups[group].scenes[stage];
        }

        /// <summary>Returns the stage's display name, or null when none is set (buttons then show group-stage).</summary>
        public string GetStageName(int group, int stage)
        {
            var names = groups[group].names;
            return names != null && stage < names.Length && !string.IsNullOrWhiteSpace(names[stage]) ? names[stage] : null;
        }

        /// <summary>Returns the group's map, or null when it has none (the stage selection screen then lays its stages out in a line).</summary>
        public StageMap GetMap(int group)
        {
            return groups[group].map;
        }

        /// <summary>Returns true when a scene is assigned to the stage, so it can be loaded.</summary>
        public bool HasScene(int group, int stage)
        {
            return GetScene(group, stage).RuntimeKeyIsValid();
        }

        /// <summary>One group of stages: the scene of each stage, in order, and optional names by the same position.</summary>
        [Serializable]
        private struct StageGroup
        {
            public AssetReference[] scenes;
            [Tooltip("Optional button labels, one per scene slot; empty entries show group-stage.")]
            public string[] names;
            [Tooltip("Optional map of this area: stage positions and the paths between them, which also decide unlocks. Without one, stages unlock in order.")]
            public StageMap map;
        }
    }
}
