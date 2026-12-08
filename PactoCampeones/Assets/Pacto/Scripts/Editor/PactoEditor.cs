using System.IO;
using Pacto.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Pacto.EditorTools
{
    /// <summary>Importa el pixel art de Resources/Pacto con filtrado de punto, sin mipmaps y sin compresión.</summary>
    public sealed class PactoArtImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("Resources/Pacto/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Default;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.alphaIsTransparency = true;
            ti.sRGBTexture = true;
            ti.maxTextureSize = 2048;
        }
    }

    /// <summary>Menú «Pacto de Campeones»: crear la escena principal y compilar para Windows.</summary>
    [InitializeOnLoad]
    public static class PactoMenu
    {
        const string ScenePath = "Assets/Pacto/Main.unity";

        static PactoMenu()
        {
            // la primera vez que se abre el proyecto se crea la escena y se deja abierta
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || File.Exists(ScenePath)) return;
                CreateScene();
            };
        }

        [MenuItem("Pacto de Campeones/Crear escena principal")]
        public static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("PactoDeCampeones").AddComponent<GameRoot>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("[Pacto] Escena creada en " + ScenePath + ". Pulsa Play.");
        }

        [MenuItem("Pacto de Campeones/Compilar para Windows")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            PlayerSettings.productName = "Pacto de Campeones";
            PlayerSettings.companyName = "UnityGames";
            PlayerSettings.defaultScreenWidth = 540;
            PlayerSettings.defaultScreenHeight = 960;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Windows/PactoDeCampeones.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            Debug.Log("[Pacto] Compilación: " + report.summary.result + " -> Builds/Windows/PactoDeCampeones.exe");
        }
    }
}
