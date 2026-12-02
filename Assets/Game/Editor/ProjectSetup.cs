using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace StudioTemplate.EditorTools
{
    /// <summary>
    /// The studio's mobile project settings in one place, because a repo made from the template has no ProjectSettings
    /// of its own yet and Unity's defaults are wrong for a phone game (Mono, ARMv7, landscape allowed, no render
    /// pipeline asset, Android capped at 30 fps by default).
    /// <c>Tools/StudioTemplate/Project/Apply Mobile Settings</c> sets them; <see cref="Problems"/> lists what is still
    /// off and an EditMode test fails while the list is not empty. Commit ProjectSettings/ after applying.
    /// Per-game values (company, product name, package id, version) stay manual: see templates/new-game-checklist.md.
    /// </summary>
    public static class ProjectSetup
    {
        public const AndroidSdkVersions MinSdk = AndroidSdkVersions.AndroidApiLevel24;
        /// <summary>0 = old Input Manager, 1 = Input System, 2 = both. Game code uses the Input System; "both" keeps
        /// editor tools and packages that still read UnityEngine.Input working.</summary>
        public const int InputHandling = 2;

        [MenuItem("Tools/StudioTemplate/Project/Apply Mobile Settings")]
        public static void Apply()
        {
            var android = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetApiCompatibilityLevel(android, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = MinSdk;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gcIncremental = true;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            SetInputHandling(InputHandling);
            AssignRenderPipeline();
            AssetDatabase.SaveAssets();

            var left = Problems();
            if (left.Count == 0) Debug.Log("[ProjectSetup] mobile settings applied. Restart the Editor if the input handling changed, then commit ProjectSettings/.");
            else Debug.LogWarning("[ProjectSetup] still to do:\n- " + string.Join("\n- ", left));
        }

        /// <summary>What still differs from the studio settings. Empty when the project is set up.</summary>
        public static List<string> Problems()
        {
            var list = new List<string>();
            var android = NamedBuildTarget.Android;
            if (PlayerSettings.GetScriptingBackend(android) != ScriptingImplementation.IL2CPP) list.Add("Android scripting backend is not IL2CPP");
            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0) list.Add("Android ARM64 is off (Play requires 64-bit)");
            if (PlayerSettings.Android.minSdkVersion < MinSdk) list.Add("Android minimum API level is below " + (int)MinSdk);
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait) list.Add("default orientation is not Portrait");
            if (PlayerSettings.colorSpace != ColorSpace.Linear) list.Add("colour space is not Linear");
            if (EditorSettings.serializationMode != SerializationMode.ForceText) list.Add("asset serialization is not Force Text");
            if (GetInputHandling() == 0) list.Add("active input handling is the old Input Manager only (the game uses the Input System)");
            if (GraphicsSettings.defaultRenderPipeline == null)
                list.Add("no render pipeline asset: Assets > Create > Rendering > URP Asset (with 2D Renderer), save it in Assets/Game/Settings, then run Apply Mobile Settings again");
            return list;
        }

        static void AssignRenderPipeline()
        {
            var asset = GraphicsSettings.defaultRenderPipeline;
            if (asset == null)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset"))
                {
                    asset = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                    if (asset != null) break;
                }
            }
            if (asset == null) return;
            GraphicsSettings.defaultRenderPipeline = asset;
            int keep = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
            }
            QualitySettings.SetQualityLevel(keep, false);
        }

        static SerializedObject PlayerSettingsObject()
        {
            var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            return all != null && all.Length > 0 ? new SerializedObject(all[0]) : null;
        }

        static int GetInputHandling()
        {
            var prop = PlayerSettingsObject()?.FindProperty("activeInputHandler");
            return prop != null ? prop.intValue : -1;
        }

        static void SetInputHandling(int value)
        {
            var so = PlayerSettingsObject();
            var prop = so?.FindProperty("activeInputHandler");
            if (prop == null || prop.intValue == value) return;
            prop.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
