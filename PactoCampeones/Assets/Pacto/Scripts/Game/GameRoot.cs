using System;
using System.Collections;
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
            QualitySettings.vSyncCount = 1;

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
            var cg = new GameObject("Camera");
            cg.transform.SetParent(transform, false);
            Cam = cg.AddComponent<Camera>();
            Cam.orthographic = true;
            Cam.orthographicSize = D.H / 2f / D.PPU;
            _camBase = new Vector3(D.W / 2f / D.PPU, D.H / 2f / D.PPU, -10);
            Cam.transform.position = _camBase;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = Color.black;
            cg.AddComponent<AudioListener>();

            // cámara de fondo que pinta de negro las bandas
            var bg = new GameObject("Bands").AddComponent<Camera>();
            bg.transform.SetParent(transform, false);
            bg.depth = Cam.depth - 1;
            bg.cullingMask = 0;
            bg.clearFlags = CameraClearFlags.SolidColor;
            bg.backgroundColor = Color.black;

            Sfx = new Sfx(gameObject);
            Fx = new Particles(transform);
            _flash = Gfx.Rect(transform, D.W / 2, D.H / 2, D.W + 40, D.H + 40, Color.clear, 4900, false, "flash");
            _cover = Gfx.Rect(transform, D.W / 2, D.H / 2, D.W + 40, D.H + 40, Color.clear, 5000, false, "cover");
            Letterbox();
            Go(new TitleScreen(), false);
        }

        void Letterbox()
        {
            float target = D.W / D.H;
            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            if (aspect > target)
            {
                float w = target / aspect;
                Cam.rect = new Rect((1 - w) / 2, 0, w, 1);
            }
            else
            {
                float h = aspect / target;
                Cam.rect = new Rect(0, (1 - h) / 2, 1, h);
            }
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
            _fade += udt / 0.28f;
            float a = _phase == 1 ? _fade : 1 - _fade;
            _cover.color = new Color(0.05f, 0.03f, 0.1f, Ease.InOut(a));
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
                _cover.color = Color.clear;
            }
        }

        public void Flash(Color c, float time = 0.25f)
        {
            _flashColor = c;
            _flashTime = _flashLeft = time;
        }

        /// <summary>Congela la acción un instante para que el golpe pese.</summary>
        public void HitStop(float seconds) => _hitStop = Mathf.Max(_hitStop, seconds);

        public void Shake(float seconds, float amplitude = 10)
        {
            _shake = Mathf.Max(_shake, seconds);
            _shakeAmp = Mathf.Max(_shakeAmp, amplitude);
        }

        void Update()
        {
            Letterbox();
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
                float a = _shakeAmp * Mathf.Clamp01(_shake * 4) / D.PPU;
                Cam.transform.position = _camBase + new Vector3(UnityEngine.Random.Range(-a, a), UnityEngine.Random.Range(-a, a), 0);
                if (_shake <= 0) _shakeAmp = 0;
            }
            else Cam.transform.position = _camBase;
        }

        // ------------------------------------------------------------ ratón en coordenadas de diseño
        public Vector2 Mouse
        {
            get
            {
                var w = Cam.ScreenToWorldPoint(new Vector3(InputX.MousePos.x, InputX.MousePos.y, 10));
                w -= Cam.transform.position - _camBase;
                return D.FromWorld(w);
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
