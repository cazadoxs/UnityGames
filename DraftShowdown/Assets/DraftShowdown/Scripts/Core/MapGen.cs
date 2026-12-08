using System.Collections.Generic;

namespace DraftShowdown.Core
{
    /// <summary>Mapas simétricos (simetría central) para que ningún lado tenga ventaja.</summary>
    public static class MapGen
    {
        public static Terrain[,] Generate(int seed)
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                var map = TryGenerate(new Rng(seed + attempt * 7919));
                if (Connected(map)) return map;
            }
            return new Terrain[Battle.W, Battle.H]; // todo hierba
        }

        static Terrain[,] TryGenerate(Rng rng)
        {
            var map = new Terrain[Battle.W, Battle.H];
            // solo se decoran las columnas 2..4 (y sus espejos 5..7); 0-1 y 8-9 son zonas de despliegue
            int rocks = rng.Range(2, 5), waters = rng.Range(0, 3), bushes = rng.Range(2, 5);
            Place(map, rng, Terrain.Rock, rocks);
            for (int i = 0; i < waters; i++)
            {
                // charcas de 2 casillas
                var p = new Pos(rng.Range(2, 5), rng.Range(0, Battle.H));
                Set(map, p, Terrain.Water);
                var q = p + Pos.Dirs[rng.Range(0, 4)];
                if (q.X >= 2 && q.X <= 4 && q.Y >= 0 && q.Y < Battle.H) Set(map, q, Terrain.Water);
            }
            Place(map, rng, Terrain.Bush, bushes);
            // algún arbusto en la zona de despliegue, lejos de las casillas de salida
            if (rng.Chance(0.5f)) Set(map, new Pos(0, rng.Chance(0.5f) ? 0 : 6), Terrain.Bush);
            return map;
        }

        static void Place(Terrain[,] map, Rng rng, Terrain t, int count)
        {
            for (int i = 0, guard = 0; i < count && guard < 100; guard++)
            {
                var p = new Pos(rng.Range(2, 5), rng.Range(0, Battle.H));
                if (map[p.X, p.Y] != Terrain.Grass) continue;
                Set(map, p, t);
                i++;
            }
        }

        static void Set(Terrain[,] map, Pos p, Terrain t)
        {
            map[p.X, p.Y] = t;
            var m = Battle.Mirror(p);
            map[m.X, m.Y] = t;
        }

        static bool Walkable(Terrain t) => t == Terrain.Grass || t == Terrain.Bush;

        /// <summary>Todas las casillas transitables conectadas entre sí.</summary>
        public static bool Connected(Terrain[,] map)
        {
            int total = 0;
            Pos start = new Pos(-1, -1);
            for (int x = 0; x < Battle.W; x++)
                for (int y = 0; y < Battle.H; y++)
                    if (Walkable(map[x, y])) { total++; if (start.X < 0) start = new Pos(x, y); }
            if (total == 0) return false;
            var seen = new HashSet<Pos> { start };
            var q = new Queue<Pos>();
            q.Enqueue(start);
            while (q.Count > 0)
            {
                var p = q.Dequeue();
                foreach (var d in Pos.Dirs)
                {
                    var n = p + d;
                    if (n.X < 0 || n.Y < 0 || n.X >= Battle.W || n.Y >= Battle.H) continue;
                    if (!Walkable(map[n.X, n.Y]) || !seen.Add(n)) continue;
                    q.Enqueue(n);
                }
            }
            return seen.Count == total;
        }
    }
}
