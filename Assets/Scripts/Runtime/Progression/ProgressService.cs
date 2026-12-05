using System;
using UnityTemplate.Core;

namespace UnityTemplate.Progression
{
    /// <summary>Owns stage ratings and the high score, and derives which stages are unlocked and which one CONTINUE loads.</summary>
    public class ProgressService : ISaveable
    {
        private readonly SaveService saveService;
        private readonly StageCatalogue catalogue;
        private int[] stageRatings;

        public StageCatalogue Catalogue => catalogue;
        public int HighScore { get; private set; }
        public bool HasProgress => Array.Exists(stageRatings, rating => rating > 0);

        /// <summary>Raised with every rating recorded above zero, a completed stage, even when it doesn't beat the best.</summary>
        public event Action StageCompleted;
        /// <summary>Raised with every score submitted, whether or not it is a high score.</summary>
        public event Action<int> ScoreSubmitted;

        /// <summary>Creates the service for the given stage catalogue.</summary>
        public ProgressService(SaveService saveService, StageCatalogue catalogue)
        {
            this.saveService = saveService;
            this.catalogue = catalogue;
            stageRatings = new int[catalogue.GetTotalStageCount()];
        }

        /// <summary>Returns whether a stage can be played: on an area with a map, an area's start stage once the previous area is finished (always for the first area) and any other stage once a completed stage leads to it; on an area without one, its first stage once the previous area is finished and every other stage once the stage before it is rated; or every stage when the catalogue unlocks them all.</summary>
        public bool IsUnlocked(int group, int stage)
        {
            if (catalogue.AllStagesUnlocked)
            {
                return true;
            }
            var map = catalogue.GetMap(group);
            if (map != null && map.TryGetNodeForStage(stage, out var node))
            {
                if (map.IsStartNode(node))
                {
                    return group == 0 || IsAreaFinished(group - 1);
                }
                return map.IsUnlocked(node, completed => GetRating(group, map.GetStage(completed)) > 0);
            }
            if (stage == 0)
            {
                return group == 0 || IsAreaFinished(group - 1);
            }
            return stageRatings[catalogue.GetStageIndex(group, stage) - 1] > 0;
        }

        /// <summary>True once an area's exit stage is completed: its map's exit node, or its last stage when it has no map.</summary>
        public bool IsAreaFinished(int group)
        {
            var map = catalogue.GetMap(group);
            var exitStage = map != null && map.NodeCount > 0 ? map.GetStage(map.ExitNode) : catalogue.GetStageCount(group) - 1;
            return exitStage >= 0 && GetRating(group, exitStage) > 0;
        }

        /// <summary>Returns the stage CONTINUE should load: the first unlocked, unrated stage, or the last stage when all are rated.</summary>
        public (int Group, int Stage) GetContinueStage()
        {
            (int, int) lastStage = (0, 0);
            for (var group = 0; group < catalogue.GroupCount; group++)
            {
                for (var stage = 0; stage < catalogue.GetStageCount(group); stage++)
                {
                    lastStage = (group, stage);
                    if (stageRatings[catalogue.GetStageIndex(group, stage)] == 0 && IsUnlocked(group, stage))
                    {
                        return lastStage;
                    }
                }
            }
            return lastStage;
        }

        /// <summary>Returns a stage's best rating (0 = not completed).</summary>
        public int GetRating(int group, int stage)
        {
            return stageRatings[catalogue.GetStageIndex(group, stage)];
        }

        /// <summary>Keeps the best rating for a stage and saves when it improves.</summary>
        public void RecordRating(int group, int stage, int rating)
        {
            if (rating > 0) StageCompleted?.Invoke();
            var index = catalogue.GetStageIndex(group, stage);
            if (rating <= stageRatings[index]) return;

            stageRatings[index] = rating;
            saveService.Save();
        }

        /// <summary>Stores the score if it beats the high score and returns true when it did.</summary>
        public bool SubmitScore(int score)
        {
            ScoreSubmitted?.Invoke(score);
            if (score <= HighScore) return false;

            HighScore = score;
            saveService.Save();
            return true;
        }

        /// <summary>Restores ratings (resized to the current catalogue) and the high score.</summary>
        public void Load(SaveData data)
        {
            stageRatings = new int[catalogue.GetTotalStageCount()];
            Array.Copy(data.stageRatings, stageRatings, Math.Min(data.stageRatings.Length, stageRatings.Length));
            HighScore = data.highScore;
        }

        /// <summary>Writes ratings and the high score to the save file.</summary>
        public void Save(SaveData data)
        {
            data.stageRatings = (int[])stageRatings.Clone();
            data.highScore = HighScore;
        }
    }
}
