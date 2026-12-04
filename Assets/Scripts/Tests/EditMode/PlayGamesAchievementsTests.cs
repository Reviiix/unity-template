using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityTemplate.Achievements;
using UnityTemplate.Core;

namespace UnityTemplate.Tests
{
    /// <summary>Checks that Google Play Games reporting ships switched off and stays inactive outside Android devices.</summary>
    public class PlayGamesAchievementsTests
    {
        [Test]
        public void PlayGamesShipsOffAndIsInactiveInTheEditor()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Initialisation.unity", UnityEditor.SceneManagement.OpenSceneMode.Additive);
            try
            {
                var initialiser = Object.FindFirstObjectByType<GameInitialiser>(FindObjectsInactive.Include);
                Assert.IsFalse(new SerializedObject(initialiser).FindProperty("playGamesEnabled").boolValue, "Play Games should be off in the template; a game switches it on.");
            }
            finally
            {
                UnityEditor.SceneManagement.EditorSceneManager.CloseScene(scene, true);
            }

            var catalogue = AssetDatabase.LoadAssetAtPath<AchievementCatalogue>("Assets/Settings/AchievementCatalogue.asset");
            var playGames = new PlayGamesAchievements(null, catalogue, true);
            playGames.Initialise();
            Assert.IsFalse(playGames.IsActive, "Play Games only runs on Android devices.");
            Assert.IsFalse(playGames.IsSignedIn);
            playGames.Dispose();
        }
    }
}
