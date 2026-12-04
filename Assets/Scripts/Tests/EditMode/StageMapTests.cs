using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityTemplate.Progression;

namespace UnityTemplate.Tests
{
    /// <summary>Checks stage maps: unlocking along branches, dead ends and joins, areas opening in turn, walking between stages, and that the catalogue's map assets are valid.</summary>
    public class StageMapTests
    {
        private const string BranchingMapJson = "{\"areaName\":\"Test\",\"exitNode\":4,\"nodes\":[" +
            "{\"stage\":0,\"position\":{\"x\":0,\"y\":0.5},\"next\":[1,2]}," +
            "{\"stage\":1,\"position\":{\"x\":0.3,\"y\":0},\"next\":[3]}," +
            "{\"stage\":2,\"position\":{\"x\":0.3,\"y\":1},\"next\":[3,5]}," +
            "{\"stage\":3,\"position\":{\"x\":0.6,\"y\":0.5},\"next\":[4]}," +
            "{\"stage\":4,\"position\":{\"x\":1,\"y\":0.5},\"next\":[]}," +
            "{\"stage\":5,\"position\":{\"x\":0.6,\"y\":1},\"next\":[]}]}";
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

            Assert.IsTrue(map.IsUnlocked(0, completed.Contains));
            Assert.IsFalse(map.IsUnlocked(1, completed.Contains));
            completed.Add(0);
            Assert.IsTrue(map.IsUnlocked(1, completed.Contains));
            Assert.IsTrue(map.IsUnlocked(2, completed.Contains));
            Assert.IsFalse(map.IsUnlocked(3, completed.Contains));
            completed.Add(2);
            Assert.IsTrue(map.IsUnlocked(3, completed.Contains), "The join opens from the lower branch alone.");
            Assert.IsTrue(map.IsUnlocked(5, completed.Contains), "The dead end opens from its branch.");
            Assert.AreEqual(0, map.GetNext(5).Count);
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
        public void TheNextAreaOpensOnceTheExitStageIsCompleted()
        {
            var catalogue = ScriptableObject.CreateInstance<StageCatalogue>();
            created.Add(catalogue);
            JsonUtility.FromJsonOverwrite("{\"groups\":[{\"scenes\":[{},{},{},{},{},{}]},{\"scenes\":[{},{}]}]}", catalogue);
            var serialized = new SerializedObject(catalogue);
            serialized.FindProperty("groups").GetArrayElementAtIndex(0).FindPropertyRelative("map").objectReferenceValue = BranchingMap();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var saveService = folder.CreateSaveService();
            var progress = new ProgressService(saveService, catalogue);
            saveService.Register(progress);
            saveService.Load();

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
                    foreach (var next in map.GetNext(node))
                    {
                        Assert.That(next, Is.InRange(0, map.NodeCount - 1).And.Not.EqualTo(node), $"{map.name} node {node} leads to an invalid node {next}.");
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
            }
        }

        /// <summary>Returns a map with a fork (0 to 1 or 2), a join at 3, an exit at 4 and a dead end at 5 off the lower branch.</summary>
        private StageMap BranchingMap()
        {
            var map = ScriptableObject.CreateInstance<StageMap>();
            JsonUtility.FromJsonOverwrite(BranchingMapJson, map);
            created.Add(map);
            return map;
        }
    }
}
