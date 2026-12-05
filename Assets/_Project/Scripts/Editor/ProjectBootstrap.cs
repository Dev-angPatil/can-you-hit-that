using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CanYouHitThat.EditorTools
{
    /// <summary>
    /// First-open setup, done in code so it's reproducible on any machine:
    /// creates Assets/_Project/Scenes/Main.unity (empty: GameRoot builds everything at runtime),
    /// adds it to the build, and sets kiosk-friendly player settings. Safe to run repeatedly.
    /// Commit the generated scene + ProjectSettings afterwards.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectBootstrap
    {
        public const string MainScenePath = "Assets/_Project/Scenes/Main.unity";

        static ProjectBootstrap()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(MainScenePath) || !InBuildSettings()) Run();
            };
        }

        [MenuItem("Can You Hit That/Setup Project (scene + build settings)")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            if (!File.Exists(MainScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                Directory.CreateDirectory(Path.GetDirectoryName(MainScenePath));
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, MainScenePath);
                AssetDatabase.Refresh();
                Debug.Log($"[CanYouHitThat] Created {MainScenePath}");
            }

            if (!InBuildSettings())
            {
                var scenes = EditorBuildSettings.scenes.ToList();
                scenes.Insert(0, new EditorBuildSettingsScene(MainScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                Debug.Log("[CanYouHitThat] Added Main scene to build settings");
            }

            PlayerSettings.companyName = "CanYouHitThat";
            PlayerSettings.productName = "Can You Hit That";
            PlayerSettings.fullScreenMode = FullScreenMode.ExclusiveFullScreen;
            PlayerSettings.runInBackground = false;
            PlayerSettings.visibleInBackground = false;
        }

        static bool InBuildSettings() => EditorBuildSettings.scenes.Any(s => s.path == MainScenePath);
    }
}
