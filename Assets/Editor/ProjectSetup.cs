using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChessMaster.EditorTools
{
    /// <summary>Membuat scene utama saat proyek pertama kali dibuka, dan menyediakan menu build.</summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        static ProjectSetup()
        {
            EditorApplication.delayCall += EnsureScene;
        }

        private static void EnsureScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
            Directory.CreateDirectory("Assets/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.productName = "CHESS MASTER 3D";
            Debug.Log("CHESS MASTER 3D siap. Tekan tombol Play untuk bermain.");
        }

        [MenuItem("Chess Master 3D/Build Game Windows (.exe)")]
        private static void BuildWindows()
        {
            EnsureScene();
            var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Build/ChessMaster3D.exe",
                                                   BuildTarget.StandaloneWindows64, BuildOptions.None);
            Debug.Log("Hasil build: " + report.summary.result);
        }
    }
}
