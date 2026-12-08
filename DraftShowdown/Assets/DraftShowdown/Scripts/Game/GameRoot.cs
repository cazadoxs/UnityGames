using System;
using System.Collections;
using System.IO;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>Una pantalla del juego (título, draft, batalla, resultado...).</summary>
    public abstract class GameScreen
    {
        protected GameRoot G;
        protected Transform Root;

        public void Attach(GameRoot g, string name)
        {
            G = g;
            Root = Gfx.Group(g.World, name);
        }

        public virtual void Enter() { }
        public virtual void Tick(float dt) { }

        public virtual void Exit()
        {
            if (Root != null) UnityEngine.Object.Destroy(Root.gameObject);
        }
    }

    /// <summary>
    /// Punto de entrada. Monta la pantalla virtual de 320x180 (se dibuja en una RenderTexture y se escala
    /// por un número entero de veces), el sonido y la máquina de pantallas. Todo se crea por código.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }

        public Transform World { get; private set; }
        public Camera WorldCam { get; private set; }
        public Sfx Sfx { get; private set; }

        // ajustes del menú
        public Difficulty Difficulty = Difficulty.Normal;
        public int BestOf = 3;

        // modo de prueba automática: -autotest [-autotestOut carpeta]
        public bool AutoPlay { get; private set; }
        public string AutoOut { get; private set; }
        public int Shots;

        RenderTexture _rt;
        Rect _screenRect;
        float _scale = 1;
        GameScreen _screen;
        bool _clickConsumed;
        Vector3 _camBase;
        float _shake;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameRoot>() != null) return;
            new GameObject("DraftShowdown").AddComponent<GameRoot>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;

            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autotest") AutoPlay = true;
                if (args[i] == "-autotestOut" && i + 1 < args.Length) AutoOut = args[i + 1];
            }
            if (AutoPlay)
            {
                Time.timeScale = 4f;
                if (string.IsNullOrEmpty(AutoOut)) AutoOut = Path.Combine(Application.persistentDataPath, "autotest");
                Directory.CreateDirectory(AutoOut);
                Debug.Log("[DraftShowdown] Prueba automática. Capturas en " + AutoOut);
            }

            // las cámaras de la escena por defecto sobran
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);

            Art.Load();
            SetupCameras();
            Sfx = new Sfx(gameObject);
            Go(new TitleScreen());
        }

        void SetupCameras()
        {
            _rt = new RenderTexture(V.W, V.H, 16) { filterMode = FilterMode.Point, name = "PixelScreen" };
            _rt.Create();

            World = Gfx.Group(transform, "World");

            var wc = new GameObject("WorldCam");
            wc.transform.SetParent(transform, false);
            WorldCam = wc.AddComponent<Camera>();
            WorldCam.orthographic = true;
            WorldCam.orthographicSize = V.H / 2f / V.PPU;
            _camBase = new Vector3(V.W / 2f / V.PPU, V.H / 2f / V.PPU, -10);
            WorldCam.transform.position = _camBase;
            WorldCam.clearFlags = CameraClearFlags.SolidColor;
            WorldCam.backgroundColor = V.Ink;
            WorldCam.targetTexture = _rt;
            WorldCam.depth = -10;

            var sc = new GameObject("ScreenCam");
            sc.transform.SetParent(transform, false);
            var screenCam = sc.AddComponent<Camera>();
            screenCam.clearFlags = CameraClearFlags.SolidColor;
            screenCam.backgroundColor = Color.black;
            screenCam.cullingMask = 0;
            screenCam.depth = 100;
        }

        public void Go(GameScreen s)
        {
            _screen?.Exit();
            StopAllCoroutines();
            _shake = 0;
            _screen = s;
            s.Attach(this, s.GetType().Name);
            s.Enter();
        }

        void Update()
        {
            ComputeRect();
            _clickConsumed = false;
            if (InputX.Down(K.F2)) Sfx.ToggleMute();
            _screen?.Tick(Time.deltaTime);

            if (_shake > 0)
            {
                _shake -= Time.deltaTime;
                int a = Mathf.CeilToInt(Mathf.Min(2f, _shake * 12f));
                var off = new Vector3(UnityEngine.Random.Range(-a, a + 1), UnityEngine.Random.Range(-a, a + 1), 0) / V.PPU;
                WorldCam.transform.position = _camBase + off;
            }
            else WorldCam.transform.position = _camBase;
        }

        public void Shake(float seconds) => _shake = Mathf.Max(_shake, seconds);

        void ComputeRect()
        {
            float sx = (float)Screen.width / V.W, sy = (float)Screen.height / V.H;
            float s = Mathf.Min(sx, sy);
            if (s >= 1f) s = Mathf.Floor(s); // escala entera: píxeles perfectos
            _scale = s;
            float w = V.W * s, h = V.H * s;
            _screenRect = new Rect(Mathf.Floor((Screen.width - w) / 2f), Mathf.Floor((Screen.height - h) / 2f), w, h);
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.Repaint && _rt != null)
                GUI.DrawTexture(_screenRect, _rt, ScaleMode.StretchToFill, false);
        }

        // ------------------------------------------------------------ ratón en la pantalla virtual
        /// <summary>Ratón en píxeles virtuales, con el origen arriba a la izquierda.</summary>
        public Vector2 Mouse
        {
            get
            {
                var m = InputX.MousePos;
                return new Vector2((m.x - _screenRect.x) / _scale, (Screen.height - m.y - _screenRect.y) / _scale);
            }
        }

        public bool Click => InputX.LeftDown && !_clickConsumed;
        public bool RightClick => InputX.RightDown;
        public void ConsumeClick() => _clickConsumed = true;

        // ------------------------------------------------------------ utilidades
        public void Run(IEnumerator co) => StartCoroutine(co);

        public void Capture(string name)
        {
            if (!AutoPlay) return;
            Shots++;
            var path = Path.Combine(AutoOut, $"{Shots:00}_{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[DraftShowdown] Captura " + path);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
