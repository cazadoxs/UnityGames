using System.IO;
using DraftShowdown.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DraftShowdown.EditorTools
{
    /// <summary>Importa los PNG de Resources/DraftShowdown sin filtrado, sin compresión y sin mipmaps.</summary>
    public sealed class PixelArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("Resources/DraftShowdown/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.sRGBTexture = true;
        }
    }

    /// <summary>Menú «Draft Showdown»: crear la escena principal y compilar para Windows.</summary>
    [InitializeOnLoad]
    public static class DraftShowdownMenu
    {
        const string ScenePath = "Assets/DraftShowdown/Main.unity";

        static DraftShowdownMenu()
        {
            // la primera vez que se abre el proyecto se crea la escena y se deja abierta
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
                CreateScene();
            };
        }

        [MenuItem("Draft Showdown/Crear escena principal")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("DraftShowdown").AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[DraftShowdown] Escena creada en " + ScenePath + ". Pulsa Play.");
        }

        [MenuItem("Draft Showdown/Compilar para Windows")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            PlayerSettings.productName = "Draft Showdown";
            PlayerSettings.companyName = "UnityGames";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/DraftShowdown.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            Debug.Log("[DraftShowdown] Compilación: " + report.summary.result + " -> Builds/Windows/DraftShowdown.exe");
        }
    }
}
