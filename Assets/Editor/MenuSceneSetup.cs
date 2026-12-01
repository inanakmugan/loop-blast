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
    /// Loop Blast > Setup Menu Scene (Module 31): builds or repairs
    /// Assets/Scenes/Menu.unity, the first scene of a build. It holds the menu
    /// camera (orthographic, not tagged MainCamera so the Game scene's camera
    /// stays Camera.main, with an AudioListener that the app root switches off
    /// with the camera while the Game scene and its own listener are loaded) and
    /// the AppRoot object with its asset references. Creates UiConfig.asset with its defaults when missing and sets
    /// the build scene list through <see cref="BuildSceneList"/>. Every value is
    /// compared before it is set, so a second run changes and saves nothing.
    /// </summary>
    public static class MenuSceneSetup
    {
        private const string CommandName = "Setup Menu Scene";
        private const string CameraObjectName = "Menu Camera";
        private const string UntaggedTag = "Untagged";
        private const string AppRootObjectName = "AppRoot";
        private const float CameraZ = -10f;

        // Serialized field names of AppRoot; set through SerializedProperty so they stay private.
        private const string UiConfigField = "uiConfig";
        private const string EffectsConfigField = "effectsConfig";
        private const string SoundConfigField = "soundConfig";
        private const string SpriteMaterialField = "spriteMaterial";
        private const string GameplaySpritesField = "gameplaySprites";
        private const string UiIconsField = "uiIcons";
        private const string UiKitField = "uiKit";
        private const string MenuCameraField = "menuCamera";

        private static readonly Vector3 CameraPosition = new Vector3(0f, 0f, CameraZ);

        [MenuItem("Loop Blast/Setup Menu Scene")]
        private static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(CommandName, "Exit Play mode first.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (!AssetsExist())
            {
                return;
            }

            var assetChanges = new List<string>();
            if (!SceneSetup.EnsureUiConfigAsset(assetChanges))
            {
                return;
            }

            var sceneChanges = new List<string>();
            var scene = OpenOrCreateScene(sceneChanges);

            // Loaded only after the scene opened: opening a scene unloads assets nothing references (see Setup Game Scene).
            var uiConfig = AssetDatabase.LoadAssetAtPath<UiConfig>(SceneSetup.UiConfigPath);
            var effectsConfig = AssetDatabase.LoadAssetAtPath<EffectsConfig>(SceneSetup.EffectsConfigPath);
            var soundConfig = AssetDatabase.LoadAssetAtPath<SoundConfig>(SceneSetup.SoundConfigPath);
            var spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(SceneSetup.SpriteMaterialPath);
            var gameplaySprites = AssetDatabase.LoadAssetAtPath<GameplaySprites>(Art.BuildGameplaySprites.AssetPath);
            var uiIcons = AssetDatabase.LoadAssetAtPath<UiIconSet>(Art.ImportUiIcons.IconSetPath);
            var uiKit = AssetDatabase.LoadAssetAtPath<UiKitSet>(Art.ImportUiKit.KitSetPath);
            if (uiConfig == null || effectsConfig == null || soundConfig == null || spriteMaterial == null || gameplaySprites == null || uiIcons == null
                || uiKit == null)
            {
                FailLoudly("An asset found before opening the scene could not be loaded after it. Nothing was saved.");
                return;
            }

            var camera = EnsureCamera(scene, sceneChanges);
            EnsureAppRoot(scene, uiConfig, effectsConfig, soundConfig, spriteMaterial, gameplaySprites, uiIcons, uiKit, camera, sceneChanges);

            if (sceneChanges.Count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, BuildSceneList.MenuScenePath))
                {
                    FailLoudly($"Saving {BuildSceneList.MenuScenePath} failed; the changes below were made in memory only:\n{string.Join("\n", sceneChanges)}");
                    return;
                }
            }

            // The saved file must reference the assets; a value held only in memory would pass the compare above.
            if (!EnsureFileReferences(scene, UiConfigField, uiConfig, sceneChanges)
                || !EnsureFileReferences(scene, EffectsConfigField, effectsConfig, sceneChanges)
                || !EnsureFileReferences(scene, SoundConfigField, soundConfig, sceneChanges)
                || !EnsureFileReferences(scene, GameplaySpritesField, gameplaySprites, sceneChanges)
                || !EnsureFileReferences(scene, UiIconsField, uiIcons, sceneChanges)
                || !EnsureFileReferences(scene, UiKitField, uiKit, sceneChanges))
            {
                return;
            }

            // A newly created Menu.unity becomes the Editor's Play start scene now (Module 31 follow-up).
            PlayStartScene.ReloadMenuAndRefresh();

            var buildChanges = new List<string>();
            BuildSceneList.Ensure(buildChanges);
            if (buildChanges.Count > 0)
            {
                AssetDatabase.SaveAssets();
            }

            if (assetChanges.Count == 0 && sceneChanges.Count == 0 && buildChanges.Count == 0)
            {
                Debug.Log($"{CommandName}: already up to date.");
                return;
            }

            foreach (var change in assetChanges)
            {
                Debug.Log($"{CommandName}: {change}");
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

        // True when every asset the command assigns (except UiConfig, which it creates) exists.
        private static bool AssetsExist()
        {
            string missing = null;
            if (AssetDatabase.LoadAssetAtPath<EffectsConfig>(SceneSetup.EffectsConfigPath) == null)
            {
                missing = SceneSetup.EffectsConfigPath + " (run Loop Blast > Setup Game Scene first)";
            }
            else if (AssetDatabase.LoadAssetAtPath<SoundConfig>(SceneSetup.SoundConfigPath) == null)
            {
                missing = SceneSetup.SoundConfigPath + " (run Loop Blast > Setup Game Scene first)";
            }
            else if (AssetDatabase.LoadAssetAtPath<Material>(SceneSetup.SpriteMaterialPath) == null)
            {
                missing = SceneSetup.SpriteMaterialPath;
            }
            else if (AssetDatabase.LoadAssetAtPath<GameplaySprites>(Art.BuildGameplaySprites.AssetPath) == null)
            {
                missing = Art.BuildGameplaySprites.AssetPath + " (run Loop Blast > Art > Build Gameplay Sprites first)";
            }
            else if (AssetDatabase.LoadAssetAtPath<UiIconSet>(Art.ImportUiIcons.IconSetPath) == null)
            {
                missing = Art.ImportUiIcons.IconSetPath + " (run Loop Blast > Art > Import UI Icons first)";
            }
            else
            {
                var kit = AssetDatabase.LoadAssetAtPath<UiKitSet>(Art.ImportUiKit.KitSetPath);
                if (kit == null || kit.MissingEntries().Count > 0)
                {
                    missing = Art.ImportUiKit.KitSetPath + ", complete (run Loop Blast > Art > Import UI Kit and Build Display Font first)";
                }
            }

            if (missing == null)
            {
                return true;
            }

            EditorUtility.DisplayDialog(CommandName, $"Asset not found: {missing}. Nothing was changed.", "OK");
            return false;
        }

        private static Scene OpenOrCreateScene(List<string> changes)
        {
            var path = BuildSceneList.MenuScenePath;
            if (File.Exists(path))
            {
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }

            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            changes.Add($"created {path}");
            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static Camera EnsureCamera(Scene scene, List<string> changes)
        {
            Camera camera = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == CameraObjectName && root.TryGetComponent(out camera))
                {
                    break;
                }
            }

            if (camera == null)
            {
                camera = new GameObject(CameraObjectName).AddComponent<Camera>();
                changes.Add($"created camera '{CameraObjectName}'");
            }

            var cameraObject = camera.gameObject;
            if (!cameraObject.CompareTag(UntaggedTag))
            {
                cameraObject.tag = UntaggedTag;
                changes.Add($"camera '{CameraObjectName}' untagged, so the Game scene's camera stays Camera.main");
            }

            if (cameraObject.GetComponent<AudioListener>() == null)
            {
                cameraObject.AddComponent<AudioListener>();
                changes.Add($"added an AudioListener to '{CameraObjectName}' (off with the camera while a level runs)");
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

            if (!SceneSetup.SameColor(camera.backgroundColor, Layout.BackgroundColor))
            {
                camera.backgroundColor = Layout.BackgroundColor;
                changes.Add("camera background set to Layout.BackgroundColor");
            }

            if (camera.transform.position != CameraPosition)
            {
                camera.transform.position = CameraPosition;
                changes.Add($"camera position set to {CameraPosition}");
            }

            if (cameraObject.GetComponent<UniversalAdditionalCameraData>() == null)
            {
                cameraObject.AddComponent<UniversalAdditionalCameraData>();
                changes.Add("added UniversalAdditionalCameraData to the camera");
            }

            return camera;
        }

        private static void EnsureAppRoot(Scene scene, UiConfig uiConfig, EffectsConfig effectsConfig, SoundConfig soundConfig,
            Material spriteMaterial, GameplaySprites gameplaySprites, UiIconSet uiIcons, UiKitSet uiKit, Camera camera, List<string> changes)
        {
            GameObject rootObject = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponent<AppRoot>() != null || (rootObject == null && root.name == AppRootObjectName))
                {
                    rootObject = root;
                    if (root.GetComponent<AppRoot>() != null)
                    {
                        break;
                    }
                }
            }

            if (rootObject == null)
            {
                rootObject = new GameObject(AppRootObjectName);
                changes.Add($"created '{AppRootObjectName}'");
            }

            if (rootObject.name != AppRootObjectName)
            {
                changes.Add($"renamed '{rootObject.name}' to '{AppRootObjectName}'");
                rootObject.name = AppRootObjectName;
            }

            var appRoot = rootObject.GetComponent<AppRoot>();
            if (appRoot == null)
            {
                appRoot = rootObject.AddComponent<AppRoot>();
                changes.Add($"added the AppRoot component to '{AppRootObjectName}'");
            }

            var serialized = new SerializedObject(appRoot);
            Assign(serialized, UiConfigField, uiConfig, SceneSetup.UiConfigPath, changes);
            Assign(serialized, EffectsConfigField, effectsConfig, SceneSetup.EffectsConfigPath, changes);
            Assign(serialized, SoundConfigField, soundConfig, SceneSetup.SoundConfigPath, changes);
            Assign(serialized, SpriteMaterialField, spriteMaterial, SceneSetup.SpriteMaterialPath, changes);
            Assign(serialized, GameplaySpritesField, gameplaySprites, Art.BuildGameplaySprites.AssetPath, changes);
            Assign(serialized, UiIconsField, uiIcons, Art.ImportUiIcons.IconSetPath, changes);
            Assign(serialized, UiKitField, uiKit, Art.ImportUiKit.KitSetPath, changes);
            Assign(serialized, MenuCameraField, camera, CameraObjectName, changes);
            if (serialized.hasModifiedProperties)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void Assign(SerializedObject serialized, string field, UnityEngine.Object value, string description, List<string> changes)
        {
            var property = serialized.FindProperty(field)
                ?? throw new InvalidOperationException($"AppRoot has no serialized field '{field}'.");
            if (property.objectReferenceValue != value)
            {
                property.objectReferenceValue = value;
                changes.Add($"AppRoot.{field} set to {description}");
            }
        }

        // The scene file on disk must reference the asset in AppRoot's field; when it does not, the open scene is
        // saved again. False (and a dialog) when even that fails.
        private static bool EnsureFileReferences(Scene scene, string field, UnityEngine.Object asset, List<string> changes)
        {
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out var guid, out long _);
            if (FileReferences(field, guid))
            {
                return true;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BuildSceneList.MenuScenePath) || !FileReferences(field, guid))
            {
                FailLoudly($"{BuildSceneList.MenuScenePath} on disk does not reference {AssetDatabase.GetAssetPath(asset)} in {field}, even after saving again.");
                return false;
            }

            changes.Add($"{BuildSceneList.MenuScenePath} saved again: the file lacked AppRoot.{field}");
            return true;
        }

        private static bool FileReferences(string field, string guid)
        {
            var path = BuildSceneList.MenuScenePath;
            if (string.IsNullOrEmpty(guid) || !File.Exists(path))
            {
                return false;
            }

            foreach (var line in File.ReadLines(path))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith(field + ":", StringComparison.Ordinal))
                {
                    return trimmed.Contains("guid: " + guid);
                }
            }

            return false;
        }

        private static void FailLoudly(string message)
        {
            Debug.LogError($"{CommandName}: {message}");
            EditorUtility.DisplayDialog(CommandName, message, "OK");
        }
    }
}
