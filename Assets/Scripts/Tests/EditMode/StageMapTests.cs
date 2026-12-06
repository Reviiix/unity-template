using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityTemplate.Progression;

namespace UnityTemplate.Tests
{
    /// <summary>Checks stage maps: unlocking along branches, dead ends, joins and secret exits, areas opening in turn, walking between stages and round bends, and that the catalogue's map assets are valid.</summary>
    public class StageMapTests
    {
        private const string BranchingMapJson = "{\"areaName\":\"Test\",\"exitNode\":4,\"nodes\":[" +
            "{\"stage\":0,\"position\":{\"x\":0,\"y\":0.5},\"next\":[1,2]}," +
            "{\"stage\":1,\"position\":{\"x\":0.3,\"y\":0},\"next\":[3],\"secretNext\":[6]}," +
            "{\"stage\":2,\"position\":{\"x\":0.3,\"y\":1},\"next\":[3,5]}," +
            "{\"stage\":3,\"position\":{\"x\":0.6,\"y\":0.5},\"next\":[4]}," +
            "{\"stage\":4,\"position\":{\"x\":1,\"y\":0.5},\"next\":[]}," +
            "{\"stage\":5,\"position\":{\"x\":0.6,\"y\":1},\"next\":[]}," +
            "{\"stage\":6,\"position\":{\"x\":0.45,\"y\":0},\"next\":[]}]," +
            "\"bends\":[{\"from\":0,\"to\":1,\"points\":[{\"x\":0,\"y\":0},{\"x\":0.1,\"y\":0}]}]}";
        private readonly List<Object> created = new();
        private TestSaveFolder folder;

        [SetUp]
        public void CreateFolder()
        {
            folder = new TestSaveFolder();
        }

        [TearDown]
        public void Clean()
        {
            foreach (var asset in created)
            {
                Object.DestroyImmediate(asset);
            }
            created.Clear();
            folder.Dispose();
        }

        [Test]
        public void BranchesUnlockFromTheirStageAndAJoinFromEitherBranch()
        {
            var map = BranchingMap();
            var completed = new HashSet<int>();
            bool FinishedNormally(int node, StageExit exit) => exit == StageExit.Normal && completed.Contains(node);

            Assert.IsTrue(map.IsUnlocked(0, FinishedNormally));
            Assert.IsFalse(map.IsUnlocked(1, FinishedNormally));
            completed.Add(0);
            Assert.IsTrue(map.IsUnlocked(1, FinishedNormally));
            Assert.IsTrue(map.IsUnlocked(2, FinishedNormally));
            Assert.IsFalse(map.IsUnlocked(3, FinishedNormally));
            completed.Add(2);
            Assert.IsTrue(map.IsUnlocked(3, FinishedNormally), "The join opens from the lower branch alone.");
            Assert.IsTrue(map.IsUnlocked(5, FinishedNormally), "The dead end opens from its branch.");
            Assert.AreEqual(0, map.GetNext(5).Count);
        }

        [Test]
        public void ASecretPathOpensOnlyThroughTheSecretExitAndTheNormalPathOnlyThroughTheNormalOne()
        {
            var map = BranchingMap();
            var exits = new HashSet<(int, StageExit)> { (0, StageExit.Normal) };
            bool HasTakenExit(int node, StageExit exit) => exits.Contains((node, exit));

            exits.Add((1, StageExit.Normal));
            Assert.IsTrue(map.IsUnlocked(3, HasTakenExit));
            Assert.IsFalse(map.IsUnlocked(6, HasTakenExit), "Finishing normally doesn't open the secret path.");
            Assert.IsFalse(map.IsPathOpen(1, 6, HasTakenExit));

            exits.Remove((1, StageExit.Normal));
            exits.Add((1, StageExit.Secret));
            Assert.IsTrue(map.IsUnlocked(6, HasTakenExit));
            Assert.IsFalse(map.IsPathOpen(1, 3, HasTakenExit), "The secret exit doesn't open the normal path.");
            CollectionAssert.AreEqual(new[] { 6 }, map.GetNext(1, StageExit.Secret));
            Assert.IsFalse(map.IsStartNode(6), "A stage behind a secret path isn't a start.");
        }

        [Test]
        public void TheMarkerWalksAlongPathsOnlyThroughAllowedStages()
        {
            var map = BranchingMap();

            CollectionAssert.AreEqual(new[] { 1, 3, 4 }, map.FindPath(0, 4, _ => true));
            CollectionAssert.AreEqual(new[] { 2, 3, 4 }, map.FindPath(0, 4, node => node != 1));
            CollectionAssert.AreEqual(new[] { 3, 2 }, map.FindPath(4, 2, _ => true), "Walking back goes against the paths too.");
            Assert.IsEmpty(map.FindPath(0, 4, node => node == 0));
        }

        [Test]
        public void TheMarkerOnlyCrossesOpenPathsInEitherDirection()
        {
            var map = BranchingMap();
            var open = new HashSet<(int, int)> { (0, 1), (1, 6), (0, 2) };

            CollectionAssert.AreEqual(new[] { 1, 6 }, map.FindPath(0, 6, (from, to) => open.Contains((from, to))), "The secret path can be walked once open.");
            CollectionAssert.AreEqual(new[] { 1, 0, 2 }, map.FindPath(6, 2, (from, to) => open.Contains((from, to))), "Walking back is given the path the map's way round.");
            Assert.IsEmpty(map.FindPath(0, 3, (from, to) => open.Contains((from, to))), "Closed paths can't be walked.");
        }

        [Test]
        public void BendsBelongToTheirOwnPath()
        {
            var map = BranchingMap();

            CollectionAssert.AreEqual(new[] { new Vector2(0, 0), new Vector2(0.1f, 0) }, map.GetBends(0, 1));
            Assert.IsEmpty(map.GetBends(1, 0), "Bends are listed the map's way round.");
            Assert.IsEmpty(map.GetBends(0, 2));
        }

        [Test]
        public void FinishingThroughTheSecretExitOpensItsPathAndIsSaved()
        {
            var progress = ProgressWithBranchingMap(out var saveService);

            progress.RecordRating(0, 0, 1);
            progress.RecordRating(0, 1, 2, StageExit.Secret);
            Assert.IsTrue(progress.IsUnlocked(0, 6));
            Assert.IsFalse(progress.IsUnlocked(0, 3), "Only the secret path opened.");
            Assert.IsTrue(progress.HasTakenExit(0, 1, StageExit.Secret));
            Assert.IsFalse(progress.HasTakenExit(0, 1, StageExit.Normal));

            var data = new Core.SaveData();
            progress.Save(data);
            var reloaded = new ProgressService(saveService, progress.Catalogue);
            reloaded.Load(data);
            Assert.IsTrue(reloaded.IsUnlocked(0, 6), "The secret exit survives a save and load.");
            Assert.IsFalse(reloaded.IsUnlocked(0, 3));
        }

        [Test]
        public void ASecretFinishThatDoesNotImproveTheRatingIsStillSaved()
        {
            var progress = ProgressWithBranchingMap(out _);
            progress.RecordRating(0, 0, 3);
            progress.RecordRating(0, 1, 3);

            progress.RecordRating(0, 1, 1, StageExit.Secret);

            var reloadedSave = folder.CreateSaveService();
            var reloaded = new ProgressService(reloadedSave, progress.Catalogue);
            reloadedSave.Register(reloaded);
            reloadedSave.Load();
            Assert.IsTrue(reloaded.HasTakenExit(0, 1, StageExit.Secret), "The secret exit reached the save file.");
            Assert.AreEqual(3, reloaded.GetRating(0, 1), "The better rating is kept.");
        }

        [Test]
        public void ASaveFromBeforeExitsCountsCompletedStagesAsFinishedNormally()
        {
            var progress = ProgressWithBranchingMap(out _);
            var oldSave = JsonUtility.FromJson<Core.SaveData>("{\"version\":1,\"stageRatings\":[3,1,0,0,0,0,0]}");

            progress.Load(oldSave);

            Assert.IsTrue(progress.HasTakenExit(0, 1, StageExit.Normal));
            Assert.IsFalse(progress.HasTakenExit(0, 1, StageExit.Secret));
            Assert.IsFalse(progress.HasTakenExit(0, 2, StageExit.Normal), "An uncompleted stage has taken no exit.");
            Assert.IsTrue(progress.IsUnlocked(0, 3));
            Assert.IsFalse(progress.IsUnlocked(0, 6));
        }

        [Test]
        public void ASaveFromBeforeExitsKeepsAStageThatNowSitsBehindASecretExitOpen()
        {
            var progress = ProgressWithBranchingMap(out _);
            var oldSave = JsonUtility.FromJson<Core.SaveData>("{\"version\":1,\"stageRatings\":[3,1,0,0,0,0,2]}");

            progress.Load(oldSave);

            Assert.IsTrue(progress.HasTakenExit(0, 1, StageExit.Secret), "Stage 6 was completed, so the secret exit leading to it counts as taken.");
            Assert.IsTrue(progress.IsUnlocked(0, 6));
            Assert.IsTrue(progress.HasTakenExit(0, 1, StageExit.Normal));
        }

        [Test]
        public void ContinueGoesBackToAStageWithAPathStillToOpenAfterASecretOnlyFinish()
        {
            var progress = ProgressWithBranchingMap(out _);
            progress.RecordRating(0, 0, 1);
            progress.RecordRating(0, 2, 1);
            progress.RecordRating(0, 3, 1);
            progress.RecordRating(0, 4, 1);
            progress.RecordRating(0, 5, 1);
            progress.RecordRating(0, 1, 1, StageExit.Secret);
            progress.RecordRating(0, 6, 1);

            Assert.IsTrue(progress.IsUnlocked(1, 0), "The next area is open.");
            Assert.AreEqual((1, 0), progress.GetContinueStage(), "An open, unplayed stage still comes first.");

            progress.RecordRating(1, 0, 1);
            progress.RecordRating(1, 1, 1);
            Assert.AreEqual((0, 1), progress.GetContinueStage(), "With every open stage done, CONTINUE goes back to the stage whose normal exit is still closed, not to the last stage.");
        }

        [Test]
        public void TheNextAreaOpensOnceTheExitStageIsCompleted()
        {
            var progress = ProgressWithBranchingMap(out _);

            progress.RecordRating(0, 0, 1);
            progress.RecordRating(0, 2, 1);
            progress.RecordRating(0, 5, 1);
            Assert.IsFalse(progress.IsUnlocked(1, 0), "Finishing a dead end doesn't open the next area.");
            Assert.AreEqual((0, 1), progress.GetContinueStage(), "CONTINUE picks the first open, uncompleted stage.");

            progress.RecordRating(0, 3, 1);
            progress.RecordRating(0, 4, 1);
            Assert.IsTrue(progress.IsAreaFinished(0));
            Assert.IsTrue(progress.IsUnlocked(1, 0));
        }

        [Test]
        public void AreasWithoutAMapGetAStraightLine()
        {
            var map = StageMap.CreateStraightLine("Line", 4);
            created.Add(map);

            Assert.AreEqual(4, map.NodeCount);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, map.FindPath(0, 3, _ => true));
            Assert.AreEqual(3, map.ExitNode);
        }

        [Test]
        public void TheCatalogueMapsAreValid()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<StageCatalogue>("Assets/Settings/StageCatalogue.asset");
            for (var group = 0; group < catalogue.GroupCount; group++)
            {
                var map = catalogue.GetMap(group);
                if (map == null)
                {
                    continue;
                }
                var stages = new HashSet<int>();
                var starts = 0;
                for (var node = 0; node < map.NodeCount; node++)
                {
                    var stage = map.GetStage(node);
                    Assert.That(stage, Is.InRange(0, catalogue.GetStageCount(group) - 1), $"{map.name} node {node} shows stage {stage}, which group {group} doesn't have.");
                    Assert.IsTrue(stages.Add(stage), $"{map.name} shows stage {stage} twice.");
                    foreach (var exit in new[] { StageExit.Normal, StageExit.Secret })
                    {
                        foreach (var next in map.GetNext(node, exit))
                        {
                            Assert.That(next, Is.InRange(0, map.NodeCount - 1).And.Not.EqualTo(node), $"{map.name} node {node} leads to an invalid node {next}.");
                        }
                    }
                    var position = map.GetPosition(node);
                    Assert.That(position.x, Is.InRange(0f, 1f), $"{map.name} node {node} is off the map.");
                    Assert.That(position.y, Is.InRange(0f, 1f), $"{map.name} node {node} is off the map.");
                    if (map.IsStartNode(node))
                    {
                        starts++;
                    }
                }
                Assert.AreEqual(1, starts, $"{map.name} should have exactly one start stage.");
                for (var bend = 0; bend < map.BendCount; bend++)
                {
                    var (from, to) = map.GetBendEnds(bend);
                    Assert.IsTrue(from >= 0 && from < map.NodeCount && to >= 0 && to < map.NodeCount && map.Leads(from, to), $"{map.name} bend {bend} is for a path from {from} to {to}, which the map doesn't have.");
                    foreach (var point in map.GetBends(from, to))
                    {
                        Assert.That(point.x, Is.InRange(0f, 1f), $"{map.name} bend {bend} is off the map.");
                        Assert.That(point.y, Is.InRange(0f, 1f), $"{map.name} bend {bend} is off the map.");
                    }
                }
            }
        }

        /// <summary>Returns a progress service on a catalogue whose first area uses the branching map, with a second area after it.</summary>
        private ProgressService ProgressWithBranchingMap(out Core.SaveService saveService)
        {
            var catalogue = ScriptableObject.CreateInstance<StageCatalogue>();
            created.Add(catalogue);
            JsonUtility.FromJsonOverwrite("{\"groups\":[{\"scenes\":[{},{},{},{},{},{},{}]},{\"scenes\":[{},{}]}]}", catalogue);
            var serialized = new SerializedObject(catalogue);
            serialized.FindProperty("groups").GetArrayElementAtIndex(0).FindPropertyRelative("map").objectReferenceValue = BranchingMap();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            saveService = folder.CreateSaveService();
            var progress = new ProgressService(saveService, catalogue);
            saveService.Register(progress);
            saveService.Load();
            return progress;
        }

        /// <summary>Returns a map with a fork (0 to 1 or 2), a join at 3, an exit at 4, a dead end at 5 off the lower branch, a secret dead end at 6 off stage 1, and a bent path from 0 to 1.</summary>
        private StageMap BranchingMap()
        {
            var map = ScriptableObject.CreateInstance<StageMap>();
            JsonUtility.FromJsonOverwrite(BranchingMapJson, map);
            created.Add(map);
            return map;
        }
    }
}
