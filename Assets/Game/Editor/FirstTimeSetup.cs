using System;
using System.IO;
using UnityEditor;
using UnityEditor.ProjectWindowCallback;
using UnityEngine;
using UnityEngine.Rendering;

namespace KraftForm.EditorTools
{
    /// <summary>
    /// Day-1 setup that the template leaves manual: the URP asset with the 2D renderer and the game's identity in
    /// Player Settings. Runs from the menu or headless:
    /// <c>Unity.exe -batchmode -quit -projectPath . -executeMethod KraftForm.EditorTools.FirstTimeSetup.RunBatch</c>.
    /// Safe to run again: an existing URP asset is reused and the values are only set.
    /// </summary>
    public static class FirstTimeSetup
    {
        public const string SettingsFolder = "Assets/Game/Settings";
        public const string PipelineAssetPath = SettingsFolder + "/URP-2D.asset";

        public const string CompanyName = "zyerkun";
        public const string ProductName = "KraftForm: Puzzle";
        public const string PackageId = "com.zyerkun.kraftform";
        public const string Version = "0.1.0";
        public const int BundleVersionCode = 1;

        [MenuItem("Tools/KraftForm/Project/Create URP 2D Asset")]
        public static void CreatePipelineAsset()
        {
            if (AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(PipelineAssetPath) != null) return;
            if (!AssetDatabase.IsValidFolder(SettingsFolder))
                AssetDatabase.CreateFolder(Path.GetDirectoryName(SettingsFolder).Replace('\\', '/'), Path.GetFileName(SettingsFolder));

            // URP keeps its "URP Asset (with 2D Renderer)" create action internal; call the same action the menu uses,
            // so the renderer gets its default shaders and post-process data exactly as when made by hand.
            var actionType = Type.GetType("UnityEditor.Rendering.Universal.Renderer2DMenus+CreateUniversalPipelineAsset, Unity.RenderPipelines.Universal.Editor");
            if (actionType == null)
                throw new InvalidOperationException("URP 2D create action not found; create the asset by hand: Assets > Create > Rendering > URP Asset (with 2D Renderer).");
            var action = (EndNameEditAction)ScriptableObject.CreateInstance(actionType);
            action.Action(0, PipelineAssetPath, null);
            UnityEngine.Object.DestroyImmediate(action);
            AssetDatabase.SaveAssets();
            Debug.Log("[FirstTimeSetup] created " + PipelineAssetPath);
        }

        [MenuItem("Tools/KraftForm/Project/Apply Game Identity")]
        public static void ApplyIdentity()
        {
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = ProductName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, PackageId);
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = BundleVersionCode;
            AssetDatabase.SaveAssets();
        }

        /// <summary>Headless entry: URP asset, studio mobile settings, game identity.</summary>
        public static void RunBatch()
        {
            try
            {
                CreatePipelineAsset();
                ProjectSetup.Apply();
                ApplyIdentity();
                var left = ProjectSetup.Problems();
                if (left.Count > 0) throw new InvalidOperationException("Still to do:\n- " + string.Join("\n- ", left));
                if (Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                else throw;
            }
        }
    }
}
