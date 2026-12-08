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
        public Particles Fx { get; private set; }
        public Art.CursorKind CursorKind = Art.CursorKind.Pointer;
        public float BaseTimeScale = 1f;
        public bool Transitioning => _pending != null;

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

        // transición, cursor, destello y parón de impacto
        GameScreen _pending;
        float _trans = -1;
        bool _covering;
        SpriteRenderer[,] _wipe;
        SpriteRenderer _cursor, _flash;
        Color _flashColor;
        float _flashTime, _flashLeft, _hitStop;
        const int WipeCols = 20, WipeRows = 12;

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
                BaseTimeScale = 4f;
                Time.timeScale = BaseTimeScale;
                if (string.IsNullOrEmpty(AutoOut)) AutoOut = Path.Combine(Application.persistentDataPath, "autotest");
                Directory.CreateDirectory(AutoOut);
                Debug.Log("[DraftShowdown] Prueba automática. Capturas en " + AutoOut);
            }

            // las cámaras de la escena por defecto sobran
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);

            Art.Load();
            SetupCameras();
            Sfx = new Sfx(gameObject);
            Fx = new Particles(transform);
            BuildOverlays();
            Go(new TitleScreen(), false);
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

        void BuildOverlays()
        {
            _wipe = new SpriteRenderer[WipeCols, WipeRows];
            var g = Gfx.Group(transform, "Wipe");
            for (int x = 0; x < WipeCols; x++)
                for (int y = 0; y < WipeRows; y++)
                {
                    _wipe[x, y] = Gfx.Rect(g, x * 16, y * 16, 16, 16, V.C(12, 8, 22), 2000);
                    _wipe[x, y].enabled = false;
                }
            _flash = Gfx.Rect(transform, 0, 0, V.W, V.H, Color.clear, 1900, "flash");
            _cursor = Gfx.Sprite(transform, Art.CursorSprite(Art.CursorKind.Pointer), 0, 0, 3000, "cursor");
        }

        /// <summary>Cambia de pantalla. Con barrido, la pantalla nueva aparece tras cubrirse con cuadros.</summary>
        public void Go(GameScreen s, bool wipe = true)
        {
            if (!wipe || _screen == null) { Swap(s); return; }
            if (_pending != null) { _pending = s; return; }
            _pending = s;
            _covering = true;
            _trans = 0;
            Sfx.Play(Snd.Swoosh, 0.6f);
        }

        void Swap(GameScreen s)
        {
            _screen?.Exit();
            StopAllCoroutines();
            Fx.Clear();
            _shake = 0;
            _hitStop = 0;
            _flashLeft = 0;
            Time.timeScale = BaseTimeScale;
            _screen = s;
            s.Attach(this, s.GetType().Name);
            s.Enter();
        }

        void UpdateWipe(float dt)
        {
            if (_trans < 0) return;
            _trans += dt / 0.32f;
            float p = _covering ? _trans : 1 - _trans;
            for (int x = 0; x < WipeCols; x++)
                for (int y = 0; y < WipeRows; y++)
                {
                    float delay = (x + y) / (float)(WipeCols + WipeRows) * 0.6f;
                    float local = Mathf.Clamp01((p - delay) / 0.4f);
                    int size = Mathf.RoundToInt(local * 8) * 2;
                    var sr = _wipe[x, y];
                    sr.enabled = size > 0;
                    if (size > 0) Gfx.SetRect(sr, x * 16 + 8 - size / 2, y * 16 + 8 - size / 2, size, size);
                }
            if (_trans < 1) return;
            if (_covering)
            {
                var next = _pending;
                _pending = null;
                Swap(next);
                _covering = false;
                _trans = 0;
            }
            else
            {
                _trans = -1;
                foreach (var sr in _wipe) sr.enabled = false;
            }
        }

        /// <summary>Destello de pantalla completa que se apaga solo.</summary>
        public void Flash(Color c, float time = 0.2f)
        {
            _flashColor = c;
            _flashTime = _flashLeft = time;
        }

        /// <summary>Congela la acción un instante para que el golpe pese (tiempo real).</summary>
        public void HitStop(float seconds) => _hitStop = Mathf.Max(_hitStop, seconds);

        void Update()
        {
            ComputeRect();
            _clickConsumed = false;
            CursorKind = Art.CursorKind.Pointer;
            if (InputX.Down(K.F2)) Sfx.ToggleMute();

            float udt = Time.unscaledDeltaTime;
            if (_hitStop > 0)
            {
                _hitStop -= udt;
                Time.timeScale = _hitStop > 0 ? BaseTimeScale * 0.04f : BaseTimeScale;
            }

            if (!_covering) _screen?.Tick(Time.deltaTime);
            Fx.Update(Time.deltaTime);
            UpdateWipe(udt);

            if (_flashLeft > 0)
            {
                _flashLeft -= udt;
                var c = _flashColor;
                c.a *= Mathf.Clamp01(_flashLeft / _flashTime);
                // por pasos, para que parezca de 8 bits
                c.a = Mathf.Round(c.a * 4) / 4f;
                _flash.color = c;
            }
            else _flash.color = Color.clear;

            var m = Mouse;
            bool inside = m.x >= 0 && m.y >= 0 && m.x < V.W && m.y < V.H;
            _cursor.enabled = inside && !AutoPlay && Application.isFocused;
            Cursor.visible = !_cursor.enabled;
            _cursor.sprite = Art.CursorSprite(CursorKind);
            _cursor.transform.position = V.Point(Mathf.Round(m.x), Mathf.Round(m.y));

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
