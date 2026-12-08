using System.Collections.Generic;
using DraftShowdown.Core;
using UnityEngine;

namespace DraftShowdown.Game
{
    /// <summary>Presentación antes de cada batalla: los dos equipos entran en franjas y un gran "VS" cae en medio.</summary>
    public sealed class VsScreen : GameScreen
    {
        readonly Match _m;
        Scenery _bg;
        SpriteRenderer _bandBlue, _bandRed, _edgeBlue, _edgeRed;
        PixelText _labelBlue, _labelRed, _vs, _info, _hint;
        readonly List<(SpriteRenderer sr, HeroId id, Team team, float x, float y)> _heroes = new List<(SpriteRenderer, HeroId, Team, float, float)>();
        float _t;
        bool _slammed, _left;

        const float BlueY = 26, RedY = 104, BandH = 50;

        public VsScreen(Match m) { _m = m; }

        public override void Enter()
        {
            G.Sfx.Music("menu");
            _bg = new Scenery(Root, 0.45f);
            _bandBlue = Gfx.Rect(Root, -V.W, BlueY, V.W, BandH, new Color(0.12f, 0.22f, 0.45f, 0.92f), 20, "band");
            _edgeBlue = Gfx.Rect(Root, -V.W, BlueY + BandH, V.W, 2, V.Blue, 21, "edge");
            _bandRed = Gfx.Rect(Root, V.W, RedY, V.W, BandH, new Color(0.45f, 0.12f, 0.14f, 0.92f), 20, "band");
            _edgeRed = Gfx.Rect(Root, V.W, RedY - 2, V.W, 2, V.Red, 21, "edge");
            _labelBlue = new PixelText(Root, -100, BlueY + 4, "TU EQUIPO", V.White, Align.Left, 40, 2);
            _labelRed = new PixelText(Root, V.W + 100, RedY + 4, "RIVAL", V.White, Align.Right, 40, 2);

            for (int t = 0; t < 2; t++)
            {
                var team = (Team)t;
                var picks = _m.Draft.Picks[t];
                for (int i = 0; i < picks.Count; i++)
                {
                    float x = team == Team.Blue ? 196 + i * 40 : 124 - i * 40;
                    float y = team == Team.Blue ? BlueY + BandH - 2 : RedY + BandH - 2;
                    var sr = Gfx.Sprite(Root, Art.Hero(picks[i], team, 0), 0, 0, 30, "hero", 2);
                    sr.flipX = team == Team.Red;
                    _heroes.Add((sr, picks[i], team, x, y));
                }
            }

            _vs = new PixelText(Root, V.W / 2f, -60, "VS", V.Gold, Align.Center, 60, 4);
            string fmt = _m.BestOf > 1 ? $"Batalla {_m.BattleIndex + 1} - al mejor de {_m.BestOf} ({_m.Wins[0]}-{_m.Wins[1]})" : "Partida única";
            _info = new PixelText(Root, V.W / 2f, 160, fmt + " - " + TitleScreen.DiffName(_m.Difficulty), V.White, Align.Center, 40);
            _hint = new PixelText(Root, V.W / 2f, 170, "Clic para empezar", V.Grey, Align.Center, 40);
            _info.SetActive(false);
            _hint.SetActive(false);
            G.Sfx.Play(Snd.Swoosh);
        }

        static float OutBack(float k)
        {
            const float c1 = 1.70158f, c3 = c1 + 1;
            k -= 1;
            return 1 + c3 * k * k * k + c1 * k * k;
        }

        public override void Tick(float dt)
        {
            _t += dt;
            _bg.Tick(dt);

            // franjas entrando desde los lados
            float kb = OutBack(Mathf.Clamp01(_t / 0.45f));
            float kr = OutBack(Mathf.Clamp01((_t - 0.15f) / 0.45f));
            float bx = Mathf.Round(Mathf.Lerp(-V.W, 0, kb)), rx = Mathf.Round(Mathf.Lerp(V.W, 0, kr));
            Gfx.SetRect(_bandBlue, bx, BlueY, V.W, BandH);
            Gfx.SetRect(_edgeBlue, bx, BlueY + BandH, V.W, 2);
            Gfx.SetRect(_bandRed, rx, RedY, V.W, BandH);
            Gfx.SetRect(_edgeRed, rx, RedY - 2, V.W, 2);
            _labelBlue.SetPos(bx + 10, BlueY + 6);
            _labelRed.SetPos(rx + V.W - 10, RedY + 6);

            for (int i = 0; i < _heroes.Count; i++)
            {
                var (sr, id, team, x, y) = _heroes[i];
                float delay = 0.25f + (i % 3) * 0.08f + (team == Team.Red ? 0.15f : 0);
                float k = Mathf.Clamp01((_t - delay) / 0.4f);
                float off = (1 - OutBack(k)) * (team == Team.Blue ? -V.W : V.W);
                float px = Mathf.Round(x + off);
                bool moving = k > 0 && k < 1;
                bool pose = _slammed && ((int)((_t + i * 0.3f) * 1.5f)) % 3 == 0;
                sr.sprite = moving ? Art.HeroPose(id, Art.Pose.Step, team)
                          : pose ? Art.HeroPose(id, Art.Pose.Attack, team)
                          : Art.Hero(id, team, ((int)(_t * 2 + i)) % 2);
                sr.transform.position = V.Point(px, y);
                if (moving && ((int)(_t * 60)) % 3 == 0)
                    G.Run(Vfx.Afterimage(Root, sr.sprite, new Vector2(px, y), sr.flipX, new Color(V.TeamColor(team).r, V.TeamColor(team).g, V.TeamColor(team).b, 0.6f), 0.25f, 29));
                if (k >= 1 && Random.value < dt * 1.5f)
                    G.Fx.Burst(new Vector2(px, y - 16), 1, PS.Magic(V.TeamColor(team)));
            }

            // VS cae y golpea
            float kv = Mathf.Clamp01((_t - 0.9f) / 0.14f);
            _vs.SetPos(V.W / 2f, Mathf.Round(Mathf.Lerp(-60, 74, kv * kv)));
            if (kv >= 1 && !_slammed)
            {
                _slammed = true;
                var c = new Vector2(V.W / 2f, 88);
                G.Sfx.Play(Snd.Boom);
                G.Sfx.Play(Snd.Slam, 0.8f);
                G.Shake(0.35f);
                G.HitStop(0.06f);
                G.Flash(new Color(1, 1, 1, 0.8f), 0.25f);
                G.Run(Vfx.Fx32(Root, 1, c, 0.05f, 55, 3));
                G.Fx.Burst(c, 50, PS.Sparks.With(Color.white, V.Gold).Faster(1.6f));
                G.Fx.Burst(c, 20, PS.Fire);
                Vfx.Flare(c, new Color(1, 0.85f, 0.4f, 0.9f), 64, 0.5f);
                _info.SetActive(true);
            }
            if (_slammed)
            {
                float s = (_t * 4) % 6;
                _vs.SetGlyphColors(i => Mathf.Abs(i - s) < 0.7f ? Color.white : V.Gold);
                if (Random.value < dt * 10) G.Fx.Burst(new Vector2(V.W / 2f + Random.Range(-16, 16), Random.Range(76, 104)), 1, PS.Embers);
            }
            _hint.SetActive(_t > 1.6f && ((int)(_t * 2)) % 2 == 0);

            if (_left) return;
            bool go = _t > 3.6f || (_t > 1.2f && (G.Click || InputX.Down(K.Enter) || InputX.Down(K.Space)));
            if (G.AutoPlay) go = _t > 1.4f;
            if (_t > 1.3f && _t - dt <= 1.3f) G.Capture("vs");
            if (go) { _left = true; G.Go(new BattleScreen(_m)); }
        }
    }
}
