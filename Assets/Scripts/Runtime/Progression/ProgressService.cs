using System;
using UnityTemplate.Core;

namespace UnityTemplate.Progression
{
    /// <summary>Owns stage ratings, the exits each stage was finished through and the high score, and derives which stages are unlocked and which one CONTINUE loads.</summary>
    public class ProgressService : ISaveable
    {
        private readonly SaveService saveService;
        private readonly StageCatalogue catalogue;
        private int[] stageRatings;
        private int[] stageExits;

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
            stageExits = new int[stageRatings.Length];
        }

        /// <summary>Returns whether a stage can be played: on an area with a map, an area's start stage once the previous area is finished (always for the first area) and any other stage once a path into it is open (its stage finished through the path's exit); on an area without one, its first stage once the previous area is finished and every other stage once the stage before it is rated; or every stage when the catalogue unlocks them all.</summary>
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
                return map.IsUnlocked(node, (from, exit) => HasTakenExit(group, map.GetStage(from), exit));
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

        /// <summary>Returns the stage CONTINUE should load: the first unlocked, unrated stage; failing that (all open stages done, but a stage was only finished through its secret exit), the first unlocked stage with a path still to open; or the last stage when everything is done.</summary>
        public (int Group, int Stage) GetContinueStage()
        {
            (int, int) lastStage = (0, 0);
            (int, int)? stageWithClosedPath = null;
            for (var group = 0; group < catalogue.GroupCount; group++)
            {
                for (var stage = 0; stage < catalogue.GetStageCount(group); stage++)
                {
                    lastStage = (group, stage);
                    if (!IsUnlocked(group, stage))
                    {
                        continue;
                    }
                    if (stageRatings[catalogue.GetStageIndex(group, stage)] == 0)
                    {
                        return lastStage;
                    }
                    if (stageWithClosedPath == null && HasClosedPath(group, stage))
                    {
                        stageWithClosedPath = lastStage;
                    }
                }
            }
            return stageWithClosedPath ?? lastStage;
        }

        /// <summary>True when a stage on a map leads somewhere through an exit it hasn't been finished through yet.</summary>
        private bool HasClosedPath(int group, int stage)
        {
            var map = catalogue.GetMap(group);
            if (map == null || !map.TryGetNodeForStage(stage, out var node))
            {
                return false;
            }
            return (map.GetNext(node, StageExit.Normal).Count > 0 && !HasTakenExit(group, stage, StageExit.Normal))
                || (map.GetNext(node, StageExit.Secret).Count > 0 && !HasTakenExit(group, stage, StageExit.Secret));
        }

        /// <summary>Returns a stage's best rating (0 = not completed).</summary>
        public int GetRating(int group, int stage)
        {
            return stageRatings[catalogue.GetStageIndex(group, stage)];
        }

        /// <summary>True once a stage has been finished through the given exit.</summary>
        public bool HasTakenExit(int group, int stage, StageExit exit)
        {
            return (stageExits[catalogue.GetStageIndex(group, stage)] & ExitBit(exit)) != 0;
        }

        /// <summary>Keeps the best rating for a stage finished normally, and saves when it improves.</summary>
        public void RecordRating(int group, int stage, int rating)
        {
            RecordRating(group, stage, rating, StageExit.Normal);
        }

        /// <summary>Keeps the best rating for a stage and, when it was completed, the exit it was finished through (which opens that exit's paths on the map); saves when either changes.</summary>
        public void RecordRating(int group, int stage, int rating, StageExit exit)
        {
            if (rating > 0) StageCompleted?.Invoke();
            var index = catalogue.GetStageIndex(group, stage);
            var hasChanged = false;
            if (rating > 0 && (stageExits[index] & ExitBit(exit)) == 0)
            {
                stageExits[index] |= ExitBit(exit);
                hasChanged = true;
            }
            if (rating > stageRatings[index])
            {
                stageRatings[index] = rating;
                hasChanged = true;
            }
            if (hasChanged)
            {
                saveService.Save();
            }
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

        /// <summary>Restores ratings and exits (resized to the current catalogue) and the high score. Stages with no saved exits (a save from before exits, or stages added since) are worked out from the ratings: see MigrateExits.</summary>
        public void Load(SaveData data)
        {
            stageRatings = new int[catalogue.GetTotalStageCount()];
            Array.Copy(data.stageRatings, stageRatings, Math.Min(data.stageRatings.Length, stageRatings.Length));
            var savedExits = data.stageExits ?? Array.Empty<int>();
            stageExits = new int[stageRatings.Length];
            Array.Copy(savedExits, stageExits, Math.Min(savedExits.Length, stageExits.Length));
            MigrateExits(savedExits.Length);
            HighScore = data.highScore;
        }

        /// <summary>For stages from the given index on, which have no saved exits: a completed stage counts as finished normally, and also through its secret exit when a stage that exit leads to is completed too, so paths an older save had open stay open.</summary>
        private void MigrateExits(int firstUnsavedIndex)
        {
            for (var group = 0; group < catalogue.GroupCount; group++)
            {
                var map = catalogue.GetMap(group);
                for (var stage = 0; stage < catalogue.GetStageCount(group); stage++)
                {
                    var index = catalogue.GetStageIndex(group, stage);
                    if (index < firstUnsavedIndex || stageRatings[index] == 0)
                    {
                        continue;
                    }
                    stageExits[index] = ExitBit(StageExit.Normal);
                    if (map != null && map.TryGetNodeForStage(stage, out var node) && LeadsToCompletedStage(group, map, node, StageExit.Secret))
                    {
                        stageExits[index] |= ExitBit(StageExit.Secret);
                    }
                }
            }
        }

        /// <summary>True when a node's exit leads to a stage that is completed.</summary>
        private bool LeadsToCompletedStage(int group, StageMap map, int node, StageExit exit)
        {
            foreach (var next in map.GetNext(node, exit))
            {
                if (GetRating(group, map.GetStage(next)) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Writes ratings, exits and the high score to the save file.</summary>
        public void Save(SaveData data)
        {
            data.stageRatings = (int[])stageRatings.Clone();
            data.stageExits = (int[])stageExits.Clone();
            data.highScore = HighScore;
        }

        /// <summary>Returns the bit that marks an exit in a stage's saved exits (bit 0 normal, bit 1 secret).</summary>
        private static int ExitBit(StageExit exit)
        {
            return 1 << (int)exit;
        }
    }
}
