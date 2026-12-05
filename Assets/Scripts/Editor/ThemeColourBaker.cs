using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Theming;

namespace UnityTemplate.EditorTools
{
    /// <summary>Sets every ThemedGraphic in the prefabs and scenes to its light-theme colour, so the Editor and the first frame show the theme after LightTheme.asset changes. Nested prefab instances drop a colour override their source already matches.</summary>
    public static class ThemeColourBaker
    {
        /// <summary>Graphic keeps its colour in m_Color; TextMeshPro text reads m_fontColor and also stores m_fontColor32.</summary>
        private static readonly string[] ColourProperties = { "m_Color", "m_fontColor", "m_fontColor32" };
        public const string LightThemePath = "Assets/Settings/Themes/LightTheme.asset";
        private const int MaximumPasses = 8;

        /// <summary>Bakes the light theme into every prefab and scene under Assets and logs how many graphics changed.</summary>
        [MenuItem("Tools/Theme/Apply Light Theme To Prefabs And Scenes")]
        public static void BakeAll()
        {
            var light = AssetDatabase.LoadAssetAtPath<ThemePalette>(LightThemePath);
            if (light == null)
            {
                Debug.LogError($"{LightThemePath} is missing.");
                return;
            }
            var changed = BakePrefabs(light) + BakeScenes(light);
            Debug.Log($"ThemeColourBaker: {changed} graphic colours updated to the light theme.");
        }

        /// <summary>For -executeMethod: bakes the light theme, then quits.</summary>
        public static void BakeFromCommandLine()
        {
            BakeAll();
            EditorApplication.Exit(0);
        }

        /// <summary>Bakes the prefabs, repeating until nothing changes so that bases are fixed before the prefabs that nest or vary them.</summary>
        private static int BakePrefabs(ThemePalette light)
        {
            var paths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => path.StartsWith("Assets/")).ToList();
            var total = 0;
            for (var pass = 0; pass < MaximumPasses; pass++)
            {
                var changedThisPass = 0;
                foreach (var path in paths)
                {
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentInChildren<ThemedGraphic>(true) == null)
                    {
                        continue;
                    }
                    var root = PrefabUtility.LoadPrefabContents(path);
                    var changed = Bake(root.GetComponentsInChildren<ThemedGraphic>(true), light);
                    if (changed > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }
                    PrefabUtility.UnloadPrefabContents(root);
                    changedThisPass += changed;
                }
                total += changedThisPass;
                if (changedThisPass == 0)
                {
                    break;
                }
            }
            return total;
        }

        /// <summary>Bakes every scene under Assets/Scenes, saving the ones that changed.</summary>
        private static int BakeScenes(ThemePalette light)
        {
            var total = 0;
            foreach (var path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var changed = Bake(scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ThemedGraphic>(true)), light);
                if (changed > 0)
                {
                    EditorSceneManager.SaveScene(scene);
                }
                total += changed;
            }
            return total;
        }

        /// <summary>Sets each graphic to its light colour; returns how many changed.</summary>
        private static int Bake(IEnumerable<ThemedGraphic> themedGraphics, ThemePalette light)
        {
            var changed = 0;
            foreach (var themed in themedGraphics)
            {
                var graphic = themed.GetComponent<Graphic>();
                if (graphic == null)
                {
                    continue;
                }
                var colour = light.Get(themed.Colour);
                var source = PrefabUtility.GetCorrespondingObjectFromSource(graphic);
                var serializedGraphic = new SerializedObject(graphic);
                var properties = ColourProperties.Select(serializedGraphic.FindProperty).Where(property => property != null && property.propertyType == SerializedPropertyType.Color).ToList();
                if (source != null && source.color == colour && properties.Any(property => property.prefabOverride))
                {
                    foreach (var property in properties.Where(property => property.prefabOverride))
                    {
                        PrefabUtility.RevertPropertyOverride(property, InteractionMode.AutomatedAction);
                    }
                    changed++;
                }
                else if (graphic.color != colour)
                {
                    foreach (var property in properties)
                    {
                        property.colorValue = colour;
                    }
                    serializedGraphic.ApplyModifiedPropertiesWithoutUndo();
                    changed++;
                }
            }
            return changed;
        }
    }
}
