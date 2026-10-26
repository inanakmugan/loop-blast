using System;
using System.Collections.Generic;
using System.IO;
using LoopBlast.Runtime;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LoopBlast.EditorTools
{
    /// <summary>
    /// Builds or repairs the Game scene with one re-runnable command: the camera,
    /// the GameBootstrap object with its asset references, and the build scene
    /// list. Every value is compared before it is set, so a second run changes
    /// nothing and saves nothing.
    /// </summary>
    public static class SceneSetup
    {
        /// <summary>The gameplay scene this command owns.</summary>
        public const string ScenePath = "Assets/Scenes/Game.unity";

        /// <summary>The template scene; kept in the build list if present, but disabled.</summary>
        public const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        /// <summary>The SimConfig asset GameBootstrap and the dev commands read.</summary>
        public const string SimConfigPath = "Assets/Resources/SimConfig.asset";

        /// <summary>URP 17.3.0 ships this material in its Runtime/Materials folder.</summary>
        public const string SpriteMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

        /// <summary>Level written into an empty GameBootstrap level name.</summary>
        public const string DefaultLevelName = "level_001";

        private const string CameraObjectName = "Main Camera";
        private const string CameraTag = "MainCamera";
        private const float CameraZ = -10f;
        private const string BootstrapObjectName = "GameBootstrap";

        // Serialized field names of GameBootstrap; set through SerializedProperty so they stay private.
        private const string SimConfigField = "simConfig";
        private const string SpriteMaterialField = "spriteMaterial";
        private const string LevelNameField = "levelName";

        private const string CommandName = "Setup Game Scene";
        private const string ExitPlayModeMessage = "Exit Play mode first.";

        private static readonly Vector3 CameraPosition = new Vector3(0f, 0f, CameraZ);

        [MenuItem("Loop Blast/Setup Game Scene")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, ExitPlayModeMessage, "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // Load the assets first, so a missing one stops the command before the scene is touched.
            var simConfig = AssetDatabase.LoadAssetAtPath<SimConfig>(SimConfigPath);
            var spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            if (simConfig == null || spriteMaterial == null)
            {
                var missing = simConfig == null ? SimConfigPath : SpriteMaterialPath;
                EditorUtility.DisplayDialog(CommandName, $"Asset not found: {missing}. Nothing was changed.", "OK");
                return;
            }

            var sceneChanges = new List<string>();
            var scene = OpenOrCreateScene(sceneChanges);
            EnsureCamera(scene, sceneChanges);
            EnsureBootstrap(scene, simConfig, spriteMaterial, sceneChanges);

            if (sceneChanges.Count > 0)
            {
                // Saved before the build list, so a newly created scene has an asset the list can point to.
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            var buildChanges = new List<string>();
            EnsureBuildScenes(buildChanges);
            if (buildChanges.Count > 0)
            {
                AssetDatabase.SaveAssets();
            }

            if (sceneChanges.Count == 0 && buildChanges.Count == 0)
            {
                Debug.Log($"{CommandName}: already up to date.");
                return;
            }

            foreach (var change in sceneChanges)
            {
                Debug.Log($"{CommandName}: {change}");
            }

            foreach (var change in buildChanges)
            {
                Debug.Log($"{CommandName}: {change}");
            }
        }

        /// <summary>
        /// Makes Game.unity the active scene, asking to save modified scenes first.
        /// Returns false when the user cancels or the scene does not exist yet.
        /// Used by the Play Level window.
        /// </summary>
        public static bool OpenGameSceneIfNotActive()
        {
            if (SceneManager.GetActiveScene().path == ScenePath)
            {
                return true;
            }

            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog(CommandName, $"{ScenePath} does not exist. Run Loop Blast > Setup Game Scene first.", "OK");
                return false;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            return true;
        }

        private static Scene OpenOrCreateScene(List<string> changes)
        {
            if (File.Exists(ScenePath))
            {
                return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            var folder = Path.GetDirectoryName(ScenePath);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            changes.Add($"created {ScenePath}");
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static void EnsureCamera(Scene scene, List<string> changes)
        {
            var camera = FindTaggedCamera(scene);
            if (camera == null)
            {
                var created = new GameObject(CameraObjectName) { tag = CameraTag };
                camera = created.AddComponent<Camera>();
                created.AddComponent<AudioListener>();
                changes.Add($"created camera '{CameraObjectName}' with an AudioListener");
            }

            var cameraObject = camera.gameObject;
            if (cameraObject.name != CameraObjectName)
            {
                changes.Add($"renamed camera '{cameraObject.name}' to '{CameraObjectName}'");
                cameraObject.name = CameraObjectName;
            }

            if (!camera.orthographic)
            {
                camera.orthographic = true;
                changes.Add("camera projection set to orthographic");
            }

            if (camera.clearFlags != CameraClearFlags.SolidColor)
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                changes.Add("camera clear flags set to solid color");
            }

            if (!SameColor(camera.backgroundColor, Layout.BackgroundColor))
            {
                camera.backgroundColor = Layout.BackgroundColor;
                changes.Add("camera background set to Layout.BackgroundColor");
            }

            var cameraTransform = camera.transform;
            if (cameraTransform.position != CameraPosition)
            {
                cameraTransform.position = CameraPosition;
                changes.Add($"camera position set to {CameraPosition}");
            }

            if (cameraObject.GetComponent<UniversalAdditionalCameraData>() == null)
            {
                cameraObject.AddComponent<UniversalAdditionalCameraData>();
                changes.Add("added UniversalAdditionalCameraData to the camera");
            }
        }

        private static Camera FindTaggedCamera(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var camera in root.GetComponentsInChildren<Camera>(true))
                {
                    if (camera.CompareTag(CameraTag))
                    {
                        return camera;
                    }
                }
            }

            return null;
        }

        private static void EnsureBootstrap(Scene scene, SimConfig simConfig, Material spriteMaterial, List<string> changes)
        {
            var bootstrapObject = FindBootstrapObject(scene);
            if (bootstrapObject == null)
            {
                bootstrapObject = new GameObject(BootstrapObjectName);
                changes.Add($"created '{BootstrapObjectName}'");
            }

            if (bootstrapObject.name != BootstrapObjectName)
            {
                changes.Add($"renamed '{bootstrapObject.name}' to '{BootstrapObjectName}'");
                bootstrapObject.name = BootstrapObjectName;
            }

            var components = bootstrapObject.GetComponents<GameBootstrap>();
            GameBootstrap bootstrap;
            if (components.Length == 0)
            {
                bootstrap = bootstrapObject.AddComponent<GameBootstrap>();
                changes.Add($"added the GameBootstrap component to '{BootstrapObjectName}'");
            }
            else
            {
                bootstrap = components[0];
                for (var i = 1; i < components.Length; i++)
                {
                    UnityEngine.Object.DestroyImmediate(components[i]);
                    changes.Add($"removed a second GameBootstrap component from '{BootstrapObjectName}'");
                }
            }

            var serialized = new SerializedObject(bootstrap);
            var simConfigProperty = RequireProperty(serialized, SimConfigField);
            if (simConfigProperty.objectReferenceValue != simConfig)
            {
                simConfigProperty.objectReferenceValue = simConfig;
                changes.Add($"GameBootstrap.{SimConfigField} set to {SimConfigPath}");
            }

            var materialProperty = RequireProperty(serialized, SpriteMaterialField);
            if (materialProperty.objectReferenceValue != spriteMaterial)
            {
                materialProperty.objectReferenceValue = spriteMaterial;
                changes.Add($"GameBootstrap.{SpriteMaterialField} set to {SpriteMaterialPath}");
            }

            var levelNameProperty = RequireProperty(serialized, LevelNameField);
            if (string.IsNullOrWhiteSpace(levelNameProperty.stringValue))
            {
                levelNameProperty.stringValue = DefaultLevelName;
                changes.Add($"GameBootstrap.{LevelNameField} was empty, set to {DefaultLevelName}");
            }

            if (serialized.hasModifiedProperties)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>
        /// The first root object carrying a GameBootstrap, else the root object
        /// named GameBootstrap, else null. Any other object carrying a GameBootstrap
        /// is reported and left untouched.
        /// </summary>
        private static GameObject FindBootstrapObject(Scene scene)
        {
            var roots = scene.GetRootGameObjects();
            GameObject found = null;
            foreach (var root in roots)
            {
                if (found == null && root.GetComponent<GameBootstrap>() != null)
                {
                    found = root;
                }
            }

            if (found == null)
            {
                foreach (var root in roots)
                {
                    if (root.name == BootstrapObjectName)
                    {
                        found = root;
                        break;
                    }
                }
            }

            var others = new List<string>();
            foreach (var root in roots)
            {
                foreach (var component in root.GetComponentsInChildren<GameBootstrap>(true))
                {
                    var owner = component.gameObject;
                    if (owner != found && !others.Contains(owner.name))
                    {
                        others.Add(owner.name);
                    }
                }
            }

            if (others.Count > 0)
            {
                Debug.LogWarning(
                    $"{CommandName}: other objects also carry a GameBootstrap and were left untouched: {string.Join(", ", others)}");
            }

            return found;
        }

        private static SerializedProperty RequireProperty(SerializedObject serialized, string fieldName) =>
            serialized.FindProperty(fieldName)
            ?? throw new InvalidOperationException($"GameBootstrap has no serialized field '{fieldName}'.");

        private static void EnsureBuildScenes(List<string> changes)
        {
            var current = EditorBuildSettings.scenes;
            var result = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };

            var gameIndex = Array.FindIndex(current, s => s.path == ScenePath);
            if (gameIndex < 0)
            {
                changes.Add($"added {ScenePath} to the build scene list at index 0");
            }
            else
            {
                if (gameIndex != 0)
                {
                    changes.Add($"moved {ScenePath} to index 0 of the build scene list");
                }

                if (!current[gameIndex].enabled)
                {
                    changes.Add($"enabled {ScenePath} in the build scene list");
                }
            }

            for (var i = 0; i < current.Length; i++)
            {
                var entry = current[i];
                if (entry.path == ScenePath)
                {
                    if (i != gameIndex)
                    {
                        changes.Add($"removed a duplicate {ScenePath} entry from the build scene list");
                    }

                    continue;
                }

                if (entry.path == SampleScenePath && entry.enabled)
                {
                    result.Add(new EditorBuildSettingsScene(entry.path, false));
                    changes.Add($"disabled {SampleScenePath} in the build scene list");
                    continue;
                }

                result.Add(entry);
            }

            if (changes.Count > 0)
            {
                EditorBuildSettings.scenes = result.ToArray();
            }
        }

        private static bool SameColor(Color a, Color b)
        {
            Color32 x = a;
            Color32 y = b;
            return x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
        }
    }
}
