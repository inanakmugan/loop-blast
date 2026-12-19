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

        /// <summary>The EffectsConfig asset GameBootstrap reads (Module 22); created with its defaults when missing.</summary>
        public const string EffectsConfigPath = "Assets/Resources/EffectsConfig.asset";

        /// <summary>The SoundConfig asset GameBootstrap reads (Module 23); created with its defaults when missing.</summary>
        public const string SoundConfigPath = "Assets/Resources/SoundConfig.asset";

        /// <summary>The UiConfig asset GameBootstrap and the app root read (Module 31); created with its defaults when missing.</summary>
        public const string UiConfigPath = "Assets/Resources/UiConfig.asset";

        /// <summary>The music loop assigned to SoundConfig ("Midnight Drive", a 48-bar loop; see CREDITS.md).</summary>
        public const string MusicClipPath = AudioImportSettings.MusicFolder + "/music_midnight_drive.wav";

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
        private const string GameplaySpritesField = "gameplaySprites";
        private const string EffectsConfigField = "effectsConfig";
        private const string SoundConfigField = "soundConfig";
        private const string UiConfigField = "uiConfig";
        private const string UiIconsField = "uiIcons";
        private const string UiKitField = "uiKit";
        private const string LevelNameField = "levelName";

        // Serialized field names of SoundConfig the clips are written to.
        private const string SoundCuesField = "cues";
        private const string SoundCueClipField = "clip";
        private const string SoundMusicClipField = "musicClip";
        private const string SfxExtension = ".wav";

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

            // Check the assets first, so a missing one stops the command before the scene is touched.
            if (!AssetsExist())
            {
                return;
            }

            // The assets this command owns: created with their defaults when missing, never rewritten (only
            // SoundConfig's clips are kept assigned).
            var assetChanges = new List<string>();
            if (!EnsureEffectsConfigAsset(assetChanges) || !EnsureSoundConfigAsset(assetChanges) || !EnsureUiConfigAsset(assetChanges))
            {
                return;
            }

            var sceneChanges = new List<string>();
            var scene = OpenOrCreateScene(sceneChanges);

            // Loaded only now: opening a scene unloads assets nothing references, and an asset loaded
            // before it (GameplaySprites, the first time) is left as a destroyed object that compares
            // equal to null, so the comparison below would see "None == None" and change nothing.
            var simConfig = AssetDatabase.LoadAssetAtPath<SimConfig>(SimConfigPath);
            var spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath);
            var gameplaySprites = AssetDatabase.LoadAssetAtPath<GameplaySprites>(Art.BuildGameplaySprites.AssetPath);
            var effectsConfig = AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath);
            var soundConfig = AssetDatabase.LoadAssetAtPath<SoundConfig>(SoundConfigPath);
            var uiConfig = AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath);
            var uiIcons = AssetDatabase.LoadAssetAtPath<UiIconSet>(Art.ImportUiIcons.IconSetPath);
            var uiKit = AssetDatabase.LoadAssetAtPath<UiKitSet>(Art.ImportUiKit.KitSetPath);
            if (simConfig == null || spriteMaterial == null || gameplaySprites == null || effectsConfig == null || soundConfig == null
                || uiConfig == null || uiIcons == null || uiKit == null)
            {
                FailLoudly("An asset found before opening the scene could not be loaded after it. Nothing was saved.");
                return;
            }

            // The clips load after the scene opened too, for the same reason.
            if (!EnsureSoundClips(soundConfig, assetChanges))
            {
                return;
            }

            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(gameplaySprites, out var spritesGuid, out long _);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(effectsConfig, out var effectsGuid, out long _);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(soundConfig, out var soundGuid, out long _);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(uiConfig, out var uiGuid, out long _);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(uiIcons, out var iconsGuid, out long _);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(uiKit, out var kitGuid, out long _);
            EnsureCamera(scene, sceneChanges);
            EnsureBootstrap(scene, simConfig, spriteMaterial, gameplaySprites, effectsConfig, soundConfig, uiConfig, uiIcons, uiKit, sceneChanges);

            if (sceneChanges.Count > 0)
            {
                // Saved before the build list, so a newly created scene has an asset the list can point to.
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                {
                    FailLoudly($"Saving {ScenePath} failed; the changes below were made in memory only:\n{string.Join("\n", sceneChanges)}");
                    return;
                }
            }

            // The saved file must reference the assets; a value held only in memory passes the checks above,
            // so a file without one is saved again from the open scene, which does hold it.
            if (!EnsureSceneFileReferences(scene, GameplaySpritesField, spritesGuid, Art.BuildGameplaySprites.AssetPath, sceneChanges) ||
                !EnsureSceneFileReferences(scene, EffectsConfigField, effectsGuid, EffectsConfigPath, sceneChanges) ||
                !EnsureSceneFileReferences(scene, SoundConfigField, soundGuid, SoundConfigPath, sceneChanges) ||
                !EnsureSceneFileReferences(scene, UiConfigField, uiGuid, UiConfigPath, sceneChanges) ||
                !EnsureSceneFileReferences(scene, UiIconsField, iconsGuid, Art.ImportUiIcons.IconSetPath, sceneChanges) ||
                !EnsureSceneFileReferences(scene, UiKitField, kitGuid, Art.ImportUiKit.KitSetPath, sceneChanges))
            {
                return;
            }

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

        private static void EnsureBootstrap(
            Scene scene, SimConfig simConfig, Material spriteMaterial, GameplaySprites gameplaySprites, EffectsConfig effectsConfig,
            SoundConfig soundConfig, UiConfig uiConfig, UiIconSet uiIcons, UiKitSet uiKit, List<string> changes)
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

            var spritesProperty = RequireProperty(serialized, GameplaySpritesField);
            if (spritesProperty.objectReferenceValue != gameplaySprites)
            {
                spritesProperty.objectReferenceValue = gameplaySprites;
                changes.Add($"GameBootstrap.{GameplaySpritesField} set to {Art.BuildGameplaySprites.AssetPath}");
            }

            var effectsProperty = RequireProperty(serialized, EffectsConfigField);
            if (effectsProperty.objectReferenceValue != effectsConfig)
            {
                effectsProperty.objectReferenceValue = effectsConfig;
                changes.Add($"GameBootstrap.{EffectsConfigField} set to {EffectsConfigPath}");
            }

            var soundProperty = RequireProperty(serialized, SoundConfigField);
            if (soundProperty.objectReferenceValue != soundConfig)
            {
                soundProperty.objectReferenceValue = soundConfig;
                changes.Add($"GameBootstrap.{SoundConfigField} set to {SoundConfigPath}");
            }

            var uiProperty = RequireProperty(serialized, UiConfigField);
            if (uiProperty.objectReferenceValue != uiConfig)
            {
                uiProperty.objectReferenceValue = uiConfig;
                changes.Add($"GameBootstrap.{UiConfigField} set to {UiConfigPath}");
            }

            var iconsProperty = RequireProperty(serialized, UiIconsField);
            if (iconsProperty.objectReferenceValue != uiIcons)
            {
                iconsProperty.objectReferenceValue = uiIcons;
                changes.Add($"GameBootstrap.{UiIconsField} set to {Art.ImportUiIcons.IconSetPath}");
            }

            var kitProperty = RequireProperty(serialized, UiKitField);
            if (kitProperty.objectReferenceValue != uiKit)
            {
                kitProperty.objectReferenceValue = uiKit;
                changes.Add($"GameBootstrap.{UiKitField} set to {Art.ImportUiKit.KitSetPath}");
            }

            var levelNameProperty =RequireProperty(serialized, LevelNameField);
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

        // True when every asset the command assigns exists; otherwise says which one is missing.
        private static bool AssetsExist()
        {
            string missing = null;
            if (AssetDatabase.LoadAssetAtPath<SimConfig>(SimConfigPath) == null)
            {
                missing = SimConfigPath;
            }
            else if (AssetDatabase.LoadAssetAtPath<Material>(SpriteMaterialPath) == null)
            {
                missing = SpriteMaterialPath;
            }
            else if (AssetDatabase.LoadAssetAtPath<GameplaySprites>(Art.BuildGameplaySprites.AssetPath) == null)
            {
                missing = Art.BuildGameplaySprites.AssetPath;
            }
            else if (AssetDatabase.LoadAssetAtPath<UiIconSet>(Art.ImportUiIcons.IconSetPath) == null)
            {
                missing = Art.ImportUiIcons.IconSetPath;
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

            var hint = missing == Art.BuildGameplaySprites.AssetPath
                ? " Run Loop Blast > Art > Build Gameplay Sprites first."
                : missing == Art.ImportUiIcons.IconSetPath ? " Run Loop Blast > Art > Import UI Icons first." : string.Empty;
            EditorUtility.DisplayDialog(CommandName, $"Asset not found: {missing}. Nothing was changed.{hint}", "OK");
            return false;
        }

        // Creates EffectsConfig.asset with the spec defaults when it is missing; an existing one is never touched,
        // so tuned values survive every run. False (and a dialog) when it could not be created.
        private static bool EnsureEffectsConfigAsset(List<string> changes)
        {
            if (AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath) != null)
            {
                return true;
            }

            if (File.Exists(EffectsConfigPath))
            {
                FailLoudly($"{EffectsConfigPath} exists but is not an EffectsConfig. Nothing was changed.");
                return false;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<EffectsConfig>(), EffectsConfigPath);
            AssetDatabase.SaveAssets();
            if (AssetDatabase.LoadAssetAtPath<EffectsConfig>(EffectsConfigPath) == null || !File.Exists(EffectsConfigPath))
            {
                FailLoudly($"Creating {EffectsConfigPath} failed. Nothing else was changed.");
                return false;
            }

            changes.Add($"created {EffectsConfigPath} with the Module 22 defaults");
            return true;
        }

        // Creates SoundConfig.asset with the spec defaults when it is missing; an existing one keeps its tuned values.
        // False (and a dialog) when it could not be created.
        private static bool EnsureSoundConfigAsset(List<string> changes)
        {
            if (AssetDatabase.LoadAssetAtPath<SoundConfig>(SoundConfigPath) != null)
            {
                return true;
            }

            if (File.Exists(SoundConfigPath))
            {
                FailLoudly($"{SoundConfigPath} exists but is not a SoundConfig. Nothing was changed.");
                return false;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<SoundConfig>(), SoundConfigPath);
            AssetDatabase.SaveAssets();
            if (AssetDatabase.LoadAssetAtPath<SoundConfig>(SoundConfigPath) == null || !File.Exists(SoundConfigPath))
            {
                FailLoudly($"Creating {SoundConfigPath} failed. Nothing else was changed.");
                return false;
            }

            changes.Add($"created {SoundConfigPath} with the Module 23 defaults");
            return true;
        }

        /// <summary>
        /// Creates UiConfig.asset with the code defaults when it is missing (Module 31); an existing one keeps its
        /// tuned values. False (and a dialog) when it could not be created. Shared with Setup Menu Scene.
        /// </summary>
        public static bool EnsureUiConfigAsset(List<string> changes)
        {
            if (AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath) != null)
            {
                return true;
            }

            if (File.Exists(UiConfigPath))
            {
                FailLoudly($"{UiConfigPath} exists but is not a UiConfig. Nothing was changed.");
                return false;
            }

            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UiConfig>(), UiConfigPath);
            AssetDatabase.SaveAssets();
            if (AssetDatabase.LoadAssetAtPath<UiConfig>(UiConfigPath) == null || !File.Exists(UiConfigPath))
            {
                FailLoudly($"Creating {UiConfigPath} failed. Nothing else was changed.");
                return false;
            }

            changes.Add($"created {UiConfigPath} with the Module 31 defaults");
            return true;
        }

        // Assigns each cue its clip by file name (Assets/Audio/Sfx/<cue>.wav) and the music clip, comparing first, then
        // checks the saved asset file references every clip. Call after the scene opened (clips load here).
        // False (and a dialog) when a clip is missing, the cue table is malformed or the save did not reach the disk.
        private static bool EnsureSoundClips(SoundConfig soundConfig, List<string> changes)
        {
            var serialized = new SerializedObject(soundConfig);
            var cues = serialized.FindProperty(SoundCuesField);
            if (cues == null || !cues.isArray || cues.arraySize != SoundCues.Count)
            {
                FailLoudly($"{SoundConfigPath} has no complete cue table ({SoundCues.Count} entries). Run Loop Blast > Audio > Apply Sound Config Defaults, then this command again.");
                return false;
            }

            var guids = new List<string>();
            var clipChanges = new List<string>();
            for (var i = 0; i < SoundCues.Count; i++)
            {
                var path = $"{AudioImportSettings.SfxFolder}/{SoundCues.FileName((SoundCue)i)}{SfxExtension}";
                if (!AssignClip(cues.GetArrayElementAtIndex(i).FindPropertyRelative(SoundCueClipField), path, $"cues[{i}].clip", guids, clipChanges))
                {
                    return false;
                }
            }

            if (!AssignClip(serialized.FindProperty(SoundMusicClipField), MusicClipPath, SoundMusicClipField, guids, clipChanges))
            {
                return false;
            }

            if (clipChanges.Count > 0)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(soundConfig);
                AssetDatabase.SaveAssetIfDirty(soundConfig);
            }

            // The file on disk must hold every clip; a value held only in memory would pass the compare above.
            var text = File.Exists(SoundConfigPath) ? File.ReadAllText(SoundConfigPath) : string.Empty;
            var missing = guids.FindAll(guid => !text.Contains("guid: " + guid));
            if (missing.Count > 0)
            {
                FailLoudly($"{SoundConfigPath} on disk does not reference {missing.Count} of its clips after saving. Nothing else was changed.");
                return false;
            }

            changes.AddRange(clipChanges);
            return true;
        }

        private static bool AssignClip(SerializedProperty property, string path, string fieldName, List<string> guids, List<string> changes)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null || property == null)
            {
                FailLoudly(clip == null ? $"Audio clip not found: {path}. Nothing else was changed." : $"SoundConfig has no field {fieldName}.");
                return false;
            }

            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(clip, out var guid, out long _);
            guids.Add(guid);
            if (property.objectReferenceValue != clip)
            {
                property.objectReferenceValue = clip;
                changes.Add($"SoundConfig.{fieldName} set to {path}");
            }

            return true;
        }

        // The scene file on disk must assign the asset with this GUID to GameBootstrap's field; when it does not,
        // the open scene, which holds the value, is saved again. False (and a dialog) when even that fails.
        private static bool EnsureSceneFileReferences(Scene scene, string field, string guid, string assetPath, List<string> changes)
        {
            if (SceneFileReferences(field, guid))
            {
                return true;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath) || !SceneFileReferences(field, guid))
            {
                FailLoudly($"{ScenePath} on disk does not reference {assetPath} in {field}, even after saving the open scene again.");
                return false;
            }

            changes.Add($"{ScenePath} saved again: the file lacked GameBootstrap.{field}");
            return true;
        }

        // True when the scene file on disk assigns the asset with this GUID to GameBootstrap's field.
        private static bool SceneFileReferences(string field, string guid)
        {
            if (string.IsNullOrEmpty(guid) || !File.Exists(ScenePath))
            {
                return false;
            }

            foreach (var line in File.ReadLines(ScenePath))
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

        /// <summary>Compares two colours at 8-bit precision, as a scene file stores them.</summary>
        public static bool SameColor(Color a, Color b)
        {
            Color32 x = a;
            Color32 y = b;
            return x.r == y.r && x.g == y.g && x.b == y.b && x.a == y.a;
        }
    }
}
