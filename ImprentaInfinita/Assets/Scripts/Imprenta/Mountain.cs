using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Imprenta
{
    /// <summary>
    /// La Montaña (TORRES_v1): un almacén de torres de folios ordenadas, de distintas alturas, que juntas dibujan
    /// el perfil de la montaña. Se agrupan en celdas de 4 m: cada celda es UNA malla (cerca, torres hechas de resmas
    /// algo descuadradas; a media distancia, una caja por torre; lejos, bloques de 1 m con textura).
    /// Al tocar una torre se sueltan los 10 folios de arriba como objetos con física y la torre baja.
    /// Colisión: cajas reales solo para las torres que rodean al jugador (un grupo reutilizable de colisores).
    /// </summary>
    public class Mountain : MonoBehaviour
    {
        public const float FrontZ = 22f;
        const float XMin = -WorldBuilder.MountHalf + 2f, XMax = WorldBuilder.MountHalf - 2f, ZMax = WorldBuilder.ZEnd - 2f;

        // Torres: huella A4 con ~5 cm de pasillo entre ellas
        const float TX = 0.265f, TZ = 0.355f;
        public const float SheetT = 0.002f;     // grosor de un folio en el juego (10 folios = 2 cm, se nota al quitarlos)
        const int Peel = 10;
        const float CellSize = 4f;
        const float NearD = 7f, MidD = 42f, MidShadowD = 26f, FreeD = 70f;

        public float Radius => radius;
        public float Band => band;
        Vector2 CenterNow => new Vector2(0, FrontZ + band);
        float radius, band, builtRadius = -1f, builtBand = -1f, lastRebuild = -10f;

        // ---------------------------------------------------------------- datos de celdas y torres
        class Cell
        {
            public int cx, cz, i0, i1, j0, j1;
            public Bounds bounds;
            public int count;                // torres con altura
            public float[] h, x, z, yaw; public byte[] kind; public uint[] id;
            public long sheets;
            public bool dataDirty = true, meshDirty = true;
            public Mesh near, mid, far;
            public GameObject go; public MeshFilter mf; public MeshRenderer mr;
            public int lod = -2;
        }
        Cell[] cells;
        int ncx, ncz;
        readonly Dictionary<uint, int> removed = new Dictionary<uint, int>();
        Material sideMat, farTopMat;
        Material[] nearMats, farMats;
        // interruptores para medir (la prueba automática apaga las torres)
        public static bool DbgStacks = true, DbgSingles = true, DbgBatch = true;

        public long SheetTotalLong { get; private set; }
        public long SheetTotal => SheetTotalLong;
        public long SheetsDrawn { get; private set; }
        public int SheetsActivated { get; private set; }
        public int SheetsReturned { get; private set; }

        void Awake()
        {
            sideMat = MakeSideMat();
            farTopMat = MakeFarTopMat();
            nearMats = new[] { Paper.BlankMat, Paper.WrittenMat, Paper.KraftMat, sideMat };
            farMats = new[] { farTopMat, farTopMat, farTopMat, sideMat };
            ncx = Mathf.CeilToInt((XMax - XMin) / CellSize);
            ncz = Mathf.CeilToInt((ZMax - FrontZ) / CellSize);
            int imax = Mathf.FloorToInt((XMax - XMin) / TX), jmax = Mathf.FloorToInt((ZMax - FrontZ) / TZ);
            cells = new Cell[ncx * ncz];
            for (int cz = 0; cz < ncz; cz++)
                for (int cx = 0; cx < ncx; cx++)
                {
                    var c = new Cell { cx = cx, cz = cz };
                    float x0 = XMin + cx * CellSize, z0 = FrontZ + cz * CellSize;
                    c.i0 = Mathf.CeilToInt(cx * CellSize / TX - 0.5f); c.i1 = Mathf.Min(Mathf.CeilToInt((cx + 1) * CellSize / TX - 0.5f), imax);
                    c.j0 = Mathf.CeilToInt(cz * CellSize / TZ - 0.5f); c.j1 = Mathf.Min(Mathf.CeilToInt((cz + 1) * CellSize / TZ - 0.5f), jmax);
                    c.bounds = new Bounds(new Vector3(x0 + CellSize / 2, 12f, z0 + CellSize / 2), new Vector3(CellSize + 0.4f, 24f, CellSize + 0.4f));
                    cells[cz * ncx + cx] = c;
                }
        }

        public static float RadiusFor(double freeArea)
        {
            Progress.Shape(freeArea, out float r, out _);
            return r;
        }

        public void SetArea(double freeArea)
        {
            Progress.Shape(freeArea, out radius, out band);
            bool changed = Mathf.Abs(radius - builtRadius) > 0.04f || Mathf.Abs(band - builtBand) > 0.04f;
            if (changed && (builtRadius < 0 || Time.time - lastRebuild > 1f || Mathf.Abs(radius - builtRadius) > 0.6f && Time.time - lastRebuild > 0.1f)) Rebuild();
        }

        static float BaseHeight(float x, float z)
        {
            if (z < FrontZ || z > ZMax || x < XMin || x > XMax) return 0;
            float d = z - FrontZ;
            float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(d / 30f));
            float back = Mathf.SmoothStep(0, 1, Mathf.Clamp01((ZMax - z) / 20f));
            float side = Mathf.SmoothStep(0, 1, Mathf.Clamp01((XMax - Mathf.Abs(x)) / 9f));
            float n = Mathf.PerlinNoise(x * 0.05f + 13f, z * 0.04f + 7f) * 5f + Mathf.PerlinNoise(x * 0.2f, z * 0.2f) * 1.2f;
            return 1.0f + 19f * rise * back * (0.5f + 0.5f * side) + n * (0.3f + rise);
        }

        /// <summary>Perfil de la montaña (sin el detalle de cada torre), ya con el hueco ganado.</summary>
        float Envelope(float x, float z)
        {
            float h = BaseHeight(x, z);
            if (h <= 0) return 0;
            if (band > 0 && z < FrontZ + band) return 0;
            float dist = Vector2.Distance(new Vector2(x, z), CenterNow);
            if (dist < radius) return 0;
            // escalera de torres: las del borde, bajas; detrás, cada vez más altas
            return h * Mathf.SmoothStep(0, 1, Mathf.Clamp01((dist - radius) / 4.5f));
        }

        static uint TowerId(int i, int j) => (uint)(i * 4096 + j);

        /// <summary>Centro, giro y altura de la torre (i, j). Altura 0 = no hay torre.</summary>
        float Tower(int i, int j, out float x, out float z, out float yaw, out byte kind, out uint id)
        {
            id = TowerId(i, j);
            uint hk = Phrases.Hash(id * 2654435761u ^ 0x9e3779b9u);
            x = XMin + (i + 0.5f) * TX + (((hk & 255) / 255f) - 0.5f) * 0.03f;
            z = FrontZ + (j + 0.5f) * TZ + ((((hk >> 8) & 255) / 255f) - 0.5f) * 0.03f;
            yaw = ((((hk >> 16) & 255) / 255f) - 0.5f) * 7f;
            int k = (int)((hk >> 24) % 13);
            kind = 0;   // folios en blanco: son para escribir (k queda para variar otras cosas)
            float e = Envelope(x, z);
            if (e < 0.06f) return 0;
            // cada torre a su altura: unas más bajas que sus vecinas
            float h = e * (1f - 0.05f * (((hk >> 4) & 15) / 15f)) - 0.3f * (((hk >> 12) & 15) / 15f);
            int sheets = Mathf.FloorToInt(h / SheetT);
            if (removed.TryGetValue(id, out int rm)) sheets -= rm;
            if (sheets < 15) return 0;
            return sheets * SheetT;
        }

        /// <summary>Altura de la torre que hay en (x, z) (la parte de arriba es lo que se ve y se coge).</summary>
        public float HeightAt(float x, float z)
        {
            if (x < XMin || x >= XMax || z < FrontZ || z >= ZMax) return 0;
            int i = Mathf.FloorToInt((x - XMin) / TX), j = Mathf.FloorToInt((z - FrontZ) / TZ);
            return Tower(i, j, out _, out _, out _, out _, out _);
        }

        public bool Empty => band >= (float)Progress.MountainDepth - 0.5f;

        void Rebuild()
        {
            builtRadius = radius; builtBand = band; lastRebuild = Time.time;
            var cn = CenterNow;
            foreach (var c in cells)
            {
                if (!c.dataDirty)
                {
                    // solo cambian las celdas que toca el hueco (el borde de la escalera mide 4,5 m)
                    float dx = Mathf.Max(0, Mathf.Abs(c.bounds.center.x - cn.x) - CellSize / 2), dz = Mathf.Max(0, Mathf.Abs(c.bounds.center.z - cn.y) - CellSize / 2);
                    bool near = Mathf.Sqrt(dx * dx + dz * dz) < radius + 5f || c.bounds.min.z < FrontZ + band + 5f;
                    if (!near) continue;
                    if (c.count == 0 && c.h != null) continue;   // ya vacía
                }
                GenCell(c);
            }
            SheetTotalLong = 0;
            foreach (var c in cells) SheetTotalLong += c.sheets;
        }

        void GenCell(Cell c)
        {
            int n = Mathf.Max(0, (c.i1 - c.i0) * (c.j1 - c.j0));
            if (c.h == null || c.h.Length != n) { c.h = new float[n]; c.x = new float[n]; c.z = new float[n]; c.yaw = new float[n]; c.kind = new byte[n]; c.id = new uint[n]; }
            int k = 0; long sh = 0; float maxH = 0;
            for (int j = c.j0; j < c.j1; j++)
                for (int i = c.i0; i < c.i1; i++)
                {
                    float h = Tower(i, j, out float x, out float z, out float yaw, out byte kind, out uint id);
                    if (h <= 0) continue;
                    c.h[k] = h; c.x[k] = x; c.z[k] = z; c.yaw[k] = yaw; c.kind[k] = kind; c.id[k] = id;
                    sh += Mathf.RoundToInt(h / SheetT); if (h > maxH) maxH = h;
                    k++;
                }
            c.count = k; c.sheets = sh; c.dataDirty = false; c.meshDirty = true;
            c.bounds = new Bounds(new Vector3(c.bounds.center.x, maxH / 2, c.bounds.center.z), new Vector3(CellSize + 0.4f, maxH + 0.2f, CellSize + 0.4f));
        }

        // ---------------------------------------------------------------- mallas
        class MeshData
        {
            public readonly List<Vector3> v = new List<Vector3>(4096);
            public readonly List<Vector3> n = new List<Vector3>(4096);
            public readonly List<Vector2> uv = new List<Vector2>(4096);
            public readonly List<int>[] t = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
            public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 nr, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d); n.Add(nr); n.Add(nr); n.Add(nr); n.Add(nr);
                uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
                var l = t[sub]; l.Add(i); l.Add(i + 2); l.Add(i + 1); l.Add(i + 1); l.Add(i + 2); l.Add(i + 3);
            }
            public Mesh ToMesh(string name)
            {
                var m = new Mesh { name = name };
                if (v.Count > 65000) m.indexFormat = IndexFormat.UInt32;
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv);
                m.subMeshCount = 4;
                for (int s = 0; s < 4; s++) m.SetTriangles(t[s], s, false);
                m.RecalculateBounds();
                return m;
            }
        }

        const float SideV = 0.5f;   // la textura de cantos se repite cada 50 cm de altura

        /// <summary>Caja con tapa (hoja de arriba) y cuatro cantos de papel apilado.</summary>
        static void Block(MeshData md, Vector3 c, float yaw, float hw, float hl, float y0, float y1, int topSub, bool top = true)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 P(float x, float y, float z) => c + q * new Vector3(x, 0, z) + Vector3.up * y;
            Vector3 fwd = q * Vector3.forward, right = q * Vector3.right;
            float v0 = y0 / SideV, v1 = y1 / SideV;
            float uw = hw * 2 / SideV, ul = hl * 2 / SideV;
            // un desplazamiento de textura por torre para que no se vean todas las rayas alineadas
            float o = Mathf.Abs(c.x * 3.7f + c.z * 1.3f) % 1f;
            if (top) md.Quad(topSub, P(-hw, y1, -hl), P(hw, y1, -hl), P(-hw, y1, hl), P(hw, y1, hl), Vector3.up, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1));
            md.Quad(3, P(-hw, y0, -hl), P(hw, y0, -hl), P(-hw, y1, -hl), P(hw, y1, -hl), -fwd, new Vector2(o, v0 + o), new Vector2(o + uw, v0 + o), new Vector2(o, v1 + o), new Vector2(o + uw, v1 + o));
            md.Quad(3, P(hw, y0, hl), P(-hw, y0, hl), P(hw, y1, hl), P(-hw, y1, hl), fwd, new Vector2(o, v0 + o), new Vector2(o + uw, v0 + o), new Vector2(o, v1 + o), new Vector2(o + uw, v1 + o));
            md.Quad(3, P(-hw, y0, hl), P(-hw, y0, -hl), P(-hw, y1, hl), P(-hw, y1, -hl), -right, new Vector2(o, v0 + o), new Vector2(o + ul, v0 + o), new Vector2(o, v1 + o), new Vector2(o + ul, v1 + o));
            md.Quad(3, P(hw, y0, -hl), P(hw, y0, hl), P(hw, y1, -hl), P(hw, y1, hl), right, new Vector2(o, v0 + o), new Vector2(o + ul, v0 + o), new Vector2(o, v1 + o), new Vector2(o + ul, v1 + o));
        }

        const float HW = Paper.W / 2, HL = Paper.L / 2;

        Mesh BuildMid(Cell c)
        {
            var md = new MeshData();
            for (int k = 0; k < c.count; k++)
                Block(md, new Vector3(c.x[k], 0, c.z[k]), c.yaw[k], HW, HL, 0, c.h[k], c.kind[k]);
            return md.ToMesh("Torres_" + c.cx + "_" + c.cz);
        }

        /// <summary>De cerca: la parte alta de cada torre son resmas algo descuadradas y, arriba del todo, unos folios sueltos.</summary>
        Mesh BuildNear(Cell c)
        {
            var md = new MeshData();
            for (int k = 0; k < c.count; k++)
            {
                float h = c.h[k];
                var basePos = new Vector3(c.x[k], 0, c.z[k]);
                uint hk = Phrases.Hash(c.id[k] ^ 0x5bd1e995u);
                float topLoose = Mathf.Max(0.01f, h - 0.03f);
                float detail = Mathf.Max(0, topLoose - 3.2f);
                if (detail > 0) Block(md, basePos, c.yaw[k], HW, HL, 0, detail, c.kind[k], false);
                float y = detail;
                int s = 0;
                while (y < topLoose - 0.001f)
                {
                    uint r = Phrases.Hash(hk + (uint)s * 7919u);
                    float seg = Mathf.Min(topLoose - y, 0.18f + ((r & 255) / 255f) * 0.35f);
                    var off = new Vector3((((r >> 8) & 255) / 255f - 0.5f) * 0.018f, 0, (((r >> 16) & 255) / 255f - 0.5f) * 0.018f);
                    Block(md, basePos + off, c.yaw[k] + (((r >> 24) & 255) / 255f - 0.5f) * 3f, HW, HL, y, y + seg, c.kind[k], true);
                    y += seg; s++;
                }
                // los últimos folios, cada uno a su aire (son los que salen volando al tocar la torre)
                for (int p = 0; p < 5; p++)
                {
                    uint r = Phrases.Hash(hk + 999u + (uint)p * 31u);
                    var off = new Vector3((((r >> 8) & 255) / 255f - 0.5f) * 0.03f, 0, (((r >> 16) & 255) / 255f - 0.5f) * 0.03f);
                    float y0 = topLoose + p * 0.006f;
                    Block(md, basePos + off, c.yaw[k] + (((r >> 24) & 255) / 255f - 0.5f) * 9f, HW, HL, y0, Mathf.Min(h, y0 + 0.006f), c.kind[k], true);
                }
            }
            return md.ToMesh("TorresCerca_" + c.cx + "_" + c.cz);
        }

        /// <summary>De lejos: bloques de 1 m con textura de cantos y una tapa con la cuadrícula de torres.</summary>
        Mesh BuildFar(Cell c)
        {
            var md = new MeshData();
            float x0 = XMin + c.cx * CellSize, z0 = FrontZ + c.cz * CellSize;
            for (int b = 0; b < 16; b++)
            {
                float bx = x0 + (b % 4 + 0.5f), bz = z0 + (b / 4 + 0.5f);
                // altura media de las torres que caen dentro del bloque
                float sum = 0; int cnt = 0;
                for (int k = 0; k < c.count; k++)
                    if (Mathf.Abs(c.x[k] - bx) < 0.5f && Mathf.Abs(c.z[k] - bz) < 0.5f) { sum += c.h[k]; cnt++; }
                if (cnt == 0) continue;
                float h = sum / cnt;
                // tapa con UV en metros: la textura dibuja la cuadrícula de torres
                Vector2 U(float x, float z) => new Vector2((x - XMin) / (TX * 2), (z - FrontZ) / (TZ * 2));
                md.Quad(0, new Vector3(bx - 0.5f, h, bz - 0.5f), new Vector3(bx + 0.5f, h, bz - 0.5f), new Vector3(bx - 0.5f, h, bz + 0.5f), new Vector3(bx + 0.5f, h, bz + 0.5f), Vector3.up,
                    U(bx - 0.5f, bz - 0.5f), U(bx + 0.5f, bz - 0.5f), U(bx - 0.5f, bz + 0.5f), U(bx + 0.5f, bz + 0.5f));
                Block(md, new Vector3(bx, 0, bz), 0, 0.5f, 0.5f, 0, h, 0, false);
            }
            return md.ToMesh("Bloques_" + c.cx + "_" + c.cz);
        }

        // ---------------------------------------------------------------- materiales
        static Material MakeSideMat()
        {
            // cantos de folios apilados: rayitas horizontales finas, resmas cada pocos cm y algo de suciedad
            const int W = 64, H = 256;
            var px = new Color[W * H];
            var rnd = new System.Random(12);
            var paper = new Color(0.93f, 0.92f, 0.88f);
            float ream = 0;
            for (int y = 0; y < H; y++)
            {
                float line = (y % 2 == 0) ? 0.93f : 1f;
                if (rnd.NextDouble() < 0.06) ream = (float)rnd.NextDouble() * 0.12f;
                float tint = 1f - ream;
                bool gap = rnd.NextDouble() < 0.035;
                for (int x = 0; x < W; x++)
                {
                    float noise = 0.97f + (float)rnd.NextDouble() * 0.05f;
                    float v = line * noise * tint * (gap ? 0.72f : 1f);
                    px[y * W + x] = new Color(paper.r * v, paper.g * v, paper.b * v * 0.99f, 1);
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true, false) { name = "CantosFolios", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, filterMode = FilterMode.Trilinear };
            tex.SetPixels(px); tex.Apply(true, false);
            var m = new Material(Build.Mat(Color.white, 0.12f));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            return m;
        }

        static Material MakeFarTopMat()
        {
            // 2×2 torres vistas desde arriba, con el pasillo oscuro entre ellas
            const int W = 128, H = 128;
            var px = new Color[W * H];
            var rnd = new System.Random(5);
            float fx = Paper.W / TX, fz = Paper.L / TZ;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x / (float)W * 2f) % 1f, v = (y / (float)H * 2f) % 1f;
                    bool inside = Mathf.Abs(u - 0.5f) < fx / 2 && Mathf.Abs(v - 0.5f) < fz / 2;
                    float n = 0.96f + (float)rnd.NextDouble() * 0.04f;
                    px[y * W + x] = inside ? new Color(0.93f * n, 0.92f * n, 0.88f * n) : new Color(0.16f, 0.15f, 0.14f);
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true, false) { name = "TorresDesdeArriba", wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            tex.SetPixels(px); tex.Apply(true, false);
            var m = new Material(Build.Mat(Color.white, 0.12f));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            return m;
        }

        // ---------------------------------------------------------------- cada frame
        float lodTimer, colTimer, activateTimer, returnTimer;

        void Update()
        {
            if (cells == null) return;
            if (builtRadius < 0 || (Mathf.Abs(radius - builtRadius) > 0.04f || Mathf.Abs(band - builtBand) > 0.04f) && Time.time - lastRebuild > 1f) Rebuild();
            var cam = Camera.main;
            if (cam == null) return;
            var cp = cam.transform.position;
            colTimer -= Time.deltaTime;
            if (colTimer <= 0f) { colTimer = 0.08f; UpdateColliders(cp); }
            activateTimer -= Time.deltaTime;
            if (activateTimer <= 0f) { activateTimer = 0.15f; ActivateNear(cp, 0.75f, 40, true); }
            returnTimer -= Time.deltaTime;
            if (returnTimer <= 0f) { returnTimer = 0.5f; ReturnFar(cp); }
            lodTimer -= Time.deltaTime;
            if (lodTimer <= 0f) { lodTimer = 0.12f; UpdateLods(cp); }
        }

        void UpdateLods(Vector3 cp)
        {
            int nearBudget = 4, midBudget = 25;
            long drawn = 0;
            foreach (var c in cells)
            {
                if (c.dataDirty) GenCell(c);
                if (c.count == 0 || !DbgStacks) { if (c.go != null && c.go.activeSelf) c.go.SetActive(false); continue; }
                float d = Mathf.Sqrt(c.bounds.SqrDistance(cp));
                if (c.meshDirty)
                {
                    // datos nuevos: las mallas viejas se cambian cuando la nueva esté lista (sin parpadeo)
                    if (c.near != null && d < NearD) { var o = c.near; c.near = BuildNear(c); if (c.mf != null && c.mf.sharedMesh == o) c.mf.sharedMesh = c.near; Destroy(o); }
                    else if (c.near != null) { Destroy(c.near); c.near = null; }
                    if (c.mid != null) { var o = c.mid; c.mid = BuildMid(c); if (c.mf != null && c.mf.sharedMesh == o) c.mf.sharedMesh = c.mid; Destroy(o); }
                    if (c.far != null) { var o = c.far; c.far = BuildFar(c); if (c.mf != null && c.mf.sharedMesh == o) c.mf.sharedMesh = c.far; Destroy(o); }
                    c.meshDirty = false;
                }
                int want = d < NearD ? 0 : d < MidD ? 1 : 2;
                // construir lo que falte, con un límite por pasada para no dar tirones
                if (want == 0 && c.near == null) { if (nearBudget-- > 0) c.near = BuildNear(c); else want = 1; }
                if (want == 1 && c.mid == null) { if (midBudget-- > 0) c.mid = BuildMid(c); else want = 2; }
                if (want == 2 && c.far == null) c.far = BuildFar(c);
                if (c.go == null)
                {
                    c.go = new GameObject("Celda_" + c.cx + "_" + c.cz);
                    c.go.transform.SetParent(transform, false);
                    c.mf = c.go.AddComponent<MeshFilter>();
                    c.mr = c.go.AddComponent<MeshRenderer>();
                }
                if (!c.go.activeSelf) c.go.SetActive(true);
                var mesh = want == 0 ? c.near : want == 1 ? c.mid : c.far;
                if (c.mf.sharedMesh != mesh) c.mf.sharedMesh = mesh;
                if (c.lod != want)
                {
                    c.mr.sharedMaterials = want == 2 ? farMats : nearMats;
                    c.lod = want;
                }
                // liberar memoria de lo que ya no se usa
                if (want != 1 && d > FreeD && c.mid != null) { Destroy(c.mid); c.mid = null; }
                if (want != 0 && d > NearD + 6f && c.near != null) { Destroy(c.near); c.near = null; }
                bool shadows = want == 0 || (want == 1 && d < MidShadowD);
                var sc = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (c.mr.shadowCastingMode != sc) c.mr.shadowCastingMode = sc;
                drawn += c.sheets;
            }
            SheetsDrawn = drawn;
        }

        // ---------------------------------------------------------------- colisión: cajas solo alrededor del jugador
        readonly List<BoxCollider> colPool = new List<BoxCollider>();
        void UpdateColliders(Vector3 p)
        {
            const float R = 3.2f;
            int used = 0;
            if (p.z + R > FrontZ && p.x + R > XMin && p.x - R < XMax)
            {
                int i0 = Mathf.Max(0, Mathf.FloorToInt((p.x - R - XMin) / TX)), i1 = Mathf.FloorToInt((p.x + R - XMin) / TX);
                int j0 = Mathf.Max(0, Mathf.FloorToInt((p.z - R - FrontZ) / TZ)), j1 = Mathf.FloorToInt((p.z + R - FrontZ) / TZ);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        float h = Tower(i, j, out float x, out float z, out float yaw, out _, out _);
                        if (h <= 0) continue;
                        if ((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z) > R * R) continue;
                        if (used == colPool.Count)
                        {
                            var go = new GameObject("TorreColision");
                            go.transform.SetParent(transform, false);
                            colPool.Add(go.AddComponent<BoxCollider>());
                        }
                        var bc = colPool[used++];
                        bc.transform.SetPositionAndRotation(new Vector3(x, h / 2, z), Quaternion.Euler(0, yaw, 0));
                        bc.size = new Vector3(Paper.W, h, Paper.L);
                        if (!bc.enabled) bc.enabled = true;
                    }
            }
            for (int k = used; k < colPool.Count; k++) if (colPool[k].enabled) colPool[k].enabled = false;
        }

        // ---------------------------------------------------------------- tocar torres
        class Taken { public uint id; public float x, z; public LooseSheet[] sheets; public Vector3[] at; public int[] gen; }
        readonly List<Taken> taken = new List<Taken>();
        readonly Dictionary<uint, Vector3> touched = new Dictionary<uint, Vector3>();

        void MarkDirty(float x, float z)
        {
            int cx = Mathf.FloorToInt((x - XMin) / CellSize), cz = Mathf.FloorToInt((z - FrontZ) / CellSize);
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int ax = cx + dx, az = cz + dz;
                    if (ax < 0 || az < 0 || ax >= ncx || az >= ncz) continue;
                    var c = cells[az * ncx + ax];
                    // la torre puede caer justo en el borde: se regeneran las celdas que la contengan
                    if (c.bounds.min.x - 0.3f <= x && x <= c.bounds.max.x + 0.3f && c.bounds.min.z - 0.3f <= z && z <= c.bounds.max.z + 0.3f) c.dataDirty = true;
                }
        }

        /// <summary>
        /// Torres que toca el jugador (o una patada): se sueltan los 10 folios de arriba como objetos con física y la torre
        /// baja. Una torre no vuelve a soltar folios hasta que el jugador se aleja de ella.
        /// </summary>
        public void ActivateNear(Vector3 p, float r, int max) => ActivateNear(p, r, max, false);

        void ActivateNear(Vector3 p, float r, int max, bool byBody)
        {
            int made = 0;
            int i0 = Mathf.Max(0, Mathf.FloorToInt((p.x - r - XMin) / TX)), i1 = Mathf.FloorToInt((p.x + r - XMin) / TX);
            int j0 = Mathf.Max(0, Mathf.FloorToInt((p.z - r - FrontZ) / TZ)), j1 = Mathf.FloorToInt((p.z + r - FrontZ) / TZ);
            for (int j = j0; j <= j1 && made < max; j++)
                for (int i = i0; i <= i1 && made < max; i++)
                {
                    float h = Tower(i, j, out float x, out float z, out float yaw, out byte kind, out uint id);
                    if (h <= 0) continue;
                    if ((x - p.x) * (x - p.x) + (z - p.z) * (z - p.z) > r * r) continue;
                    // con el cuerpo solo se alcanza la parte de arriba de las torres bajas (hasta el pecho)
                    if (byBody && h > p.y - 0.2f) continue;
                    if (!byBody && (h > p.y + 1.2f || h < p.y - 2.4f)) continue;
                    if (touched.ContainsKey(id)) continue;
                    touched[id] = new Vector3(x, h, z);
                    int n = Mathf.Min(Peel, Mathf.RoundToInt(h / SheetT) - 15);
                    if (n <= 0) continue;
                    var tk = new Taken { id = id, x = x, z = z, sheets = new LooseSheet[n], at = new Vector3[n], gen = new int[n] };
                    for (int s = 0; s < n; s++)
                    {
                        uint rr = Phrases.Hash(id * 31u + (uint)s * 7919u + (uint)SheetsActivated);
                        var pos = new Vector3(x + (((rr & 255) / 255f) - 0.5f) * 0.02f, h - s * 0.0045f + 0.003f, z + ((((rr >> 8) & 255) / 255f) - 0.5f) * 0.02f);
                        var rot = Quaternion.Euler(0, yaw + ((((rr >> 16) & 255) / 255f) - 0.5f) * 10f, 0);
                        PageData page = null;
                        if (kind > 0) page = new PageData { text = Phrases.Get((id * 13u + (uint)s) % 2000000, 91u, 0, out _), quality = 1, value = Econ.RecycleValue * 4 };
                        var ls = Paper.Spawn(pos, rot, Vector3.zero, page, kind == 2);
                        ls.Sleep();
                        tk.sheets[s] = ls; tk.at[s] = ls.transform.position; tk.gen[s] = ls.Gen;
                    }
                    taken.Add(tk);
                    removed.TryGetValue(id, out int rm); removed[id] = rm + n;
                    MarkDirty(x, z);
                    made += n;
                }
            SheetsActivated += made;
        }

        /// <summary>Se ha cogido una hoja de la torre que hay en ese punto: baja un folio.</summary>
        public void TakeAt(Vector3 p, int n = 1)
        {
            if (p.x < XMin || p.x >= XMax || p.z < FrontZ || p.z >= ZMax) return;
            int i = Mathf.FloorToInt((p.x - XMin) / TX), j = Mathf.FloorToInt((p.z - FrontZ) / TZ);
            uint id = TowerId(i, j);
            removed.TryGetValue(id, out int rm); removed[id] = rm + n;
            MarkDirty(p.x, p.z);
        }

        /// <summary>
        /// Los folios sueltos que nadie ha cogido, ya quietos y lejos del jugador, vuelven a su torre (dejan de gastar física).
        /// </summary>
        void ReturnFar(Vector3 cam)
        {
            // las torres tocadas se pueden volver a tocar cuando el jugador se aleja 2 m
            if (touched.Count > 0)
            {
                var drop = new List<uint>();
                foreach (var kv in touched) { float dx = kv.Value.x - cam.x, dz = kv.Value.z - cam.z; if (dx * dx + dz * dz > 4f) drop.Add(kv.Key); }
                foreach (var k in drop) touched.Remove(k);
            }
            for (int t = taken.Count - 1; t >= 0; t--)
            {
                var tk = taken[t];
                Vector3 p0 = Vector3.zero; int ours = 0; bool still = true, resting = true;
                for (int s = 0; s < tk.sheets.Length; s++)
                {
                    if (!Ours(tk, s)) continue;
                    var ls = tk.sheets[s];
                    if (ours == 0) p0 = ls.transform.position;
                    ours++;
                    if ((ls.transform.position - tk.at[s]).sqrMagnitude > 0.0004f) still = false;
                    if (!ls.Resting) resting = false;
                }
                if (ours == 0) { taken.RemoveAt(t); continue; }
                float ddx = p0.x - cam.x, ddz = p0.z - cam.z, d2 = ddx * ddx + ddz * ddz;
                if (d2 < 9f * 9f || !resting || (!still && d2 < 20f * 20f)) continue;
                for (int s = 0; s < tk.sheets.Length; s++) if (Ours(tk, s)) Paper.Recycle(tk.sheets[s]);
                if (removed.TryGetValue(tk.id, out int rm))
                {
                    rm -= ours;
                    if (rm <= 0) removed.Remove(tk.id); else removed[tk.id] = rm;
                    MarkDirty(tk.x, tk.z);
                }
                SheetsReturned += ours;
                taken.RemoveAt(t);
            }
        }

        static bool Ours(Taken tk, int s)
        {
            var ls = tk.sheets[s];
            return ls && ls.gameObject.activeSelf && ls.Gen == tk.gen[s] && !ls.Collected;
        }

        /// <summary>Marcha a lo largo del rayo hasta tocar una torre.</summary>
        public bool Raycast(Vector3 origin, Vector3 dir, float maxDist, out Vector3 hit)
        {
            for (float t = 0.2f; t < maxDist; t += 0.04f)
            {
                var p = origin + dir * t;
                if (p.y < HeightAt(p.x, p.z)) { hit = p; return true; }
            }
            hit = Vector3.zero;
            return false;
        }
    }
}
