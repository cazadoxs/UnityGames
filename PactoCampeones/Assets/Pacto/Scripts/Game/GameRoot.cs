using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Pacto.Core;
using UnityEngine;

namespace Pacto.Game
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

        protected Coroutine Run(IEnumerator co) => G.StartCoroutine(co);
    }

    /// <summary>Ligas de la clasificación: cada una sube la dificultad del rival.</summary>
    public static class Leagues
    {
        public static readonly string[] Names = { "Bronce", "Plata", "Oro", "Diamante", "Maestro" };
        public static readonly int[] Min = { 0, 200, 500, 900, 1400 };
        public static readonly Color[] Colors = { D.C("d8915a"), D.C("cfd6e6"), D.C("ffd24a"), D.C("7fe6ff"), D.C("d48aff") };

        public static int Of(int trophies)
        {
            int l = 0;
            for (int i = 0; i < Min.Length; i++) if (trophies >= Min[i]) l = i;
            return l;
        }

        public static Difficulty DifficultyOf(int league) => league <= 0 ? Difficulty.Facil : league <= 2 ? Difficulty.Normal : Difficulty.Dificil;

        /// <summary>Progreso (0..1) dentro de la liga actual.</summary>
        public static float Progress(int trophies)
        {
            int l = Of(trophies);
            if (l >= Min.Length - 1) return 1;
            return Mathf.Clamp01((trophies - Min[l]) / (float)(Min[l + 1] - Min[l]));
        }

        /// <summary>Trofeos por partida: más por ganar con vidas de sobra, menos al perder en ligas bajas.</summary>
        public static int Delta(bool won, int livesLeft, int league)
        {
            if (won) return 26 + livesLeft * 4;
            return -(10 + league * 4);
        }

        static readonly string[] Rivals =
        {
            "Lord Ceniza", "Mirella", "El Barón Gris", "Tovar", "Sabela", "Kaelen", "Doña Urraca", "Brannoc", "Ysolde", "Maese Oriol",
        };

        public static string RandomRival(System.Random r) => Rivals[r.Next(Rivals.Length)];
    }

    /// <summary>
    /// Punto de entrada. Monta la cámara (1920x1080 con bandas negras si hace falta), el sonido, las partículas
    /// y la máquina de pantallas. Todo se crea por código: basta con darle a Play en cualquier escena.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot Instance { get; private set; }

        public Transform World { get; private set; }
        public Camera Cam { get; private set; }
        public Sfx Sfx { get; private set; }
        public Particles Fx { get; private set; }
        public float BaseTimeScale = 1f;
        public bool Transitioning => _phase != 0;

        public int Trophies
        {
            get => PlayerPrefs.GetInt("pacto.trofeos", 0);
            set { PlayerPrefs.SetInt("pacto.trofeos", Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        /// <summary>Récord de trofeos: desbloquea líderes y arenas para siempre aunque luego bajes.</summary>
        public int Best
        {
            get => Mathf.Max(PlayerPrefs.GetInt("pacto.record", 0), Trophies);
            set { PlayerPrefs.SetInt("pacto.record", Mathf.Max(Best, value)); PlayerPrefs.Save(); }
        }

        /// <summary>Líder elegido para jugar.</summary>
        public LeaderId Leader
        {
            get
            {
                var l = (LeaderId)Mathf.Clamp(PlayerPrefs.GetInt("pacto.lider", 0), 0, Atlas.Leaders.Length - 1);
                return Unlocked(l) ? l : LeaderId.Ayla;
            }
            set { PlayerPrefs.SetInt("pacto.lider", (int)value); PlayerPrefs.Save(); }
        }

        public bool Unlocked(LeaderId l) => Best >= Atlas.Leader(l).Unlock;

        /// <summary>Nombre para las partidas en red.</summary>
        public string PlayerName
        {
            get => PlayerPrefs.GetString("pacto.nombre", "Campeón");
            set { PlayerPrefs.SetString("pacto.nombre", value); PlayerPrefs.Save(); }
        }

        public string LastIp
        {
            get => PlayerPrefs.GetString("pacto.ip", "192.168.1.");
            set { PlayerPrefs.SetString("pacto.ip", value); PlayerPrefs.Save(); }
        }

        public int Played
        {
            get => PlayerPrefs.GetInt("pacto.partidas", 0);
            set { PlayerPrefs.SetInt("pacto.partidas", value); PlayerPrefs.Save(); }
        }

        public int Won
        {
            get => PlayerPrefs.GetInt("pacto.victorias", 0);
            set { PlayerPrefs.SetInt("pacto.victorias", value); PlayerPrefs.Save(); }
        }

        public bool FastBattles
        {
            get => PlayerPrefs.GetInt("pacto.rapido", 0) == 1;
            set { PlayerPrefs.SetInt("pacto.rapido", value ? 1 : 0); PlayerPrefs.Save(); }
        }

        // modo de prueba automática: -autotest [-autotestOut carpeta]
        public bool AutoPlay { get; private set; }
        public string AutoOut { get; private set; }
        int _shots;

        GameScreen _screen, _pending;
        int _phase;       // 0 nada, 1 tapando, 2 destapando
        float _fade;
        SpriteRenderer _cover, _flash;
        float _flashTime, _flashLeft, _hitStop, _shake, _shakeAmp;
        Color _flashColor;
        Vector3 _camBase;
        RenderTexture _rt;
        Rect _screenRect;
        float _scale = 1;
        bool _clickConsumed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindFirstObjectByType<GameRoot>() != null) return;
            new GameObject("PactoDeCampeones").AddComponent<GameRoot>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = Application.isMobilePlatform ? 0 : 1;   // en Android, sin esto va a 30 fps
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.Portrait;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;   // que no se apague la pantalla en mitad de un combate
                Input.multiTouchEnabled = false;
            }

            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-autotest") AutoPlay = true;
                if (args[i] == "-autotestOut" && i + 1 < args.Length) AutoOut = args[i + 1];
            }
            if (AutoPlay)
            {
                BaseTimeScale = 3f;
                if (string.IsNullOrEmpty(AutoOut)) AutoOut = Path.Combine(Application.persistentDataPath, "autotest");
                Directory.CreateDirectory(AutoOut);
                Debug.Log("[Pacto] Prueba automática. Capturas en " + AutoOut);
            }
            Time.timeScale = BaseTimeScale;

            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);

            World = Gfx.Group(transform, "World");
            _rt = new RenderTexture(D.W, D.H, 16) { filterMode = FilterMode.Point, name = "PantallaPixel" };
            _rt.Create();
            var cg = new GameObject("Camera");
            cg.transform.SetParent(transform, false);
            Cam = cg.AddComponent<Camera>();
            Cam.orthographic = true;
            Cam.orthographicSize = D.H / 2f;
            _camBase = new Vector3(D.W / 2f, D.H / 2f, -10);
            Cam.transform.position = _camBase;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = D.Ink;
            Cam.targetTexture = _rt;
            Cam.depth = -10;
            cg.AddComponent<AudioListener>();

            // cámara de pantalla: solo pinta de negro; la imagen se dibuja escalada en OnGUI
            var sc = new GameObject("ScreenCam").AddComponent<Camera>();
            sc.transform.SetParent(transform, false);
            sc.cullingMask = 0;
            sc.clearFlags = CameraClearFlags.SolidColor;
            sc.backgroundColor = Color.black;
            sc.depth = 100;

            Sfx = new Sfx(gameObject);
            Fx = new Particles(transform);
            _flash = Gfx.Rect(transform, -20, -20, D.W + 40, D.H + 40, Color.clear, 4900, false, "flash");
            _cover = Gfx.Rect(transform, -20, -20, D.W + 40, D.H + 40, Color.clear, 5000, false, "cover");
            ComputeRect();
            Go(new TitleScreen(), false);
        }

        /// <summary>Escala entera si cabe (píxeles nítidos); si la ventana es más pequeña, la que quepa.</summary>
        /// <summary>
        /// Escala la pantalla virtual de 270×480 a la del dispositivo, dentro de la zona segura (sin muesca ni barras
        /// del sistema). En PC usa escala entera para píxeles nítidos; en el móvil, la mayor que quepa para llenar la pantalla.
        /// </summary>
        void ComputeRect()
        {
            var safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(0, 0, Screen.width, Screen.height);
            float sx = safe.width / D.W, sy = safe.height / D.H;
            float k = Mathf.Min(sx, sy);
            if (k >= 1f && !Application.isMobilePlatform) k = Mathf.Floor(k);
            _scale = k;
            float w = D.W * k, h = D.H * k;
            // safeArea tiene el origen abajo; el rectángulo de OnGUI, arriba
            float top = Screen.height - safe.yMax;
            _screenRect = new Rect(Mathf.Floor(safe.x + (safe.width - w) / 2f), Mathf.Floor(top + (safe.height - h) / 2f), w, h);
        }

        void OnGUI()
        {
            if (Event.current.type == EventType.Repaint && _rt != null)
                GUI.DrawTexture(_screenRect, _rt, ScaleMode.StretchToFill, false);
        }

        /// <summary>Cambia de pantalla con un fundido a oscuro.</summary>
        public void Go(GameScreen s, bool fade = true)
        {
            if (!fade || _screen == null) { Swap(s); return; }
            _pending = s;
            if (_phase == 0) { _phase = 1; _fade = 0; Sfx.Play(Snd.Whoosh, 0.5f); }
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

        void UpdateFade(float udt)
        {
            if (_phase == 0) return;
            _fade += udt / 0.36f;
            float a = Mathf.Clamp01(_phase == 1 ? _fade : 1 - _fade);
            Wipe(a, _phase == 1);
            if (_fade < 1) return;
            if (_phase == 1)
            {
                var next = _pending;
                _pending = null;
                Swap(next);
                _phase = 2;
                _fade = 0;
            }
            else
            {
                _phase = 0;
                Wipe(0, false);
            }
        }

        // cortinilla de rombos de pixel art: se cierra en diagonal y se abre igual
        const int Cell = 16;
        readonly List<(SpriteRenderer sr, float delay)> _cells = new List<(SpriteRenderer, float)>();

        void Wipe(float a, bool closing)
        {
            if (_cells.Count == 0)
            {
                var root = Gfx.Group(transform, "cortinilla");
                int cols = D.W / Cell + 2, rows = D.H / Cell + 2;
                float maxD = cols + rows;
                for (int y = 0; y < rows; y++)
                    for (int x = 0; x < cols; x++)
                    {
                        var sr = Gfx.Spr(root, Art.Pixel, x * Cell, y * Cell, 5000, 1, "rombo");
                        sr.color = D.C("1a1030");
                        sr.transform.rotation = Quaternion.Euler(0, 0, 45);
                        sr.transform.localScale = Vector3.zero;
                        _cells.Add((sr, (x + y) / maxD));
                    }
            }
            foreach (var (sr, delay) in _cells)
            {
                float d = closing ? delay : 1 - delay;
                float k = Mathf.Clamp01(a * 2f - d);
                float size = Mathf.Round(k * Cell * 1.5f);
                sr.transform.localScale = new Vector3(size, size, 1);
                sr.enabled = size > 0;
            }
        }

        public void Flash(Color c, float time = 0.25f)
        {
            _flashColor = c;
            _flashTime = _flashLeft = time;
        }

        /// <summary>Congela la acción un instante para que el golpe pese.</summary>
        public void HitStop(float seconds) => _hitStop = Mathf.Max(_hitStop, seconds);

        public void Shake(float seconds, float amplitude = 2)
        {
            _shake = Mathf.Max(_shake, seconds);
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
        }

        void Update()
        {
            ComputeRect();
            _clickConsumed = false;
            if (InputX.Down(K.F2)) Sfx.ToggleMute();

            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (_hitStop > 0)
            {
                _hitStop -= udt;
                Time.timeScale = _hitStop > 0 ? BaseTimeScale * 0.05f : BaseTimeScale;
            }

            if (_phase != 1) _screen?.Tick(Time.deltaTime);
            Fx.Update(Time.deltaTime);
            UpdateFade(udt);

            if (_flashLeft > 0)
            {
                _flashLeft -= udt;
                var c = _flashColor;
                c.a *= Mathf.Clamp01(_flashLeft / _flashTime);
                _flash.color = c;
            }
            else _flash.color = Color.clear;

            if (_shake > 0)
            {
                _shake -= udt;
                int a = Mathf.CeilToInt(_shakeAmp * Mathf.Clamp01(_shake * 4));
                Cam.transform.position = _camBase + new Vector3(UnityEngine.Random.Range(-a, a + 1), UnityEngine.Random.Range(-a, a + 1), 0);
                if (_shake <= 0) _shakeAmp = 0;
            }
            else Cam.transform.position = _camBase;
        }

        // ------------------------------------------------------------ ratón en coordenadas de diseño
        public Vector2 Mouse
        {
            get
            {
                var m = InputX.MousePos;
                return new Vector2((m.x - _screenRect.x) / _scale, (Screen.height - m.y - _screenRect.y) / _scale);
            }
        }

        public bool Click => InputX.LeftDown && !_clickConsumed && _phase == 0;
        public bool RightClick => InputX.RightDown && _phase == 0;
        public void ConsumeClick() => _clickConsumed = true;

        public void Capture(string name)
        {
            if (!AutoPlay) return;
            _shots++;
            var path = Path.Combine(AutoOut, $"{_shots:00}_{name}.png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[Pacto] Captura " + path);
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
