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

    /// <summary>Menú «Pacto de Campeones»: crear la escena principal y compilar para Android (APK o AAB) o Windows.</summary>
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
                // el juego es para Android: se deja configurado desde el primer momento
                ConfigureAndroid();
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

        /// <summary>Ajustes de móvil: vertical, ARM64 con IL2CPP (lo que pide Google Play) y permiso de red para jugar por wifi.</summary>
        [MenuItem("Pacto de Campeones/Configurar Android")]
        public static void ConfigureAndroid()
        {
#if UNITY_2021_2_OR_NEWER
            var android = UnityEditor.Build.NamedBuildTarget.Android;
#else
            var android = BuildTargetGroup.Android;
#endif
            PlayerSettings.productName = "Pacto de Campeones";
            PlayerSettings.companyName = "UnityGames";
            PlayerSettings.SetApplicationIdentifier(android, "com.unitygames.pactodecampeones");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.forceInternetPermission = true;   // red local (wifi)
            PlayerSettings.Android.renderOutsideSafeArea = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            Debug.Log("[Pacto] Ajustes de Android listos (vertical, ARM64, IL2CPP, permiso de red).");
        }

        static void BuildAndroid(bool bundle)
        {
            if (!File.Exists(ScenePath)) CreateScene();
            ConfigureAndroid();
            EditorUserBuildSettings.buildAppBundle = bundle;
            string path = bundle ? "Builds/Android/PactoDeCampeones.aab" : "Builds/Android/PactoDeCampeones.apk";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            Debug.Log("[Pacto] Compilación Android: " + report.summary.result + " -> " + path);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
        }

        /// <summary>APK para instalar directamente en el móvil.</summary>
        [MenuItem("Pacto de Campeones/Compilar APK (Android)")]
        public static void BuildApk() => BuildAndroid(false);

        /// <summary>AAB para subir a Google Play (hay que firmarlo con tu keystore en Player Settings).</summary>
        [MenuItem("Pacto de Campeones/Compilar AAB para Google Play")]
        public static void BuildAab() => BuildAndroid(true);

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
