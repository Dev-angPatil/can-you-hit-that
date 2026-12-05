using System.Globalization;
using System.Linq;
using CanYouHitThat.Core;
using UnityEngine;

namespace CanYouHitThat.Game
{
    /// <summary>
    /// Prototype HUD drawn with IMGUI (zero assets). Will be replaced by a proper UI later;
    /// keep game logic out of here.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        static readonly Color CrosshairColor = new Color(0.35f, 1f, 0.75f);
        static readonly Color Panel = new Color(0.06f, 0.07f, 0.09f, 0.88f);
        static readonly Color Good = new Color(0.35f, 1f, 0.6f);
        static readonly Color Bad = new Color(1f, 0.4f, 0.4f);
        static readonly Color Dim = new Color(1f, 1f, 1f, 0.6f);

        ChallengeRunner _r;
        Texture2D _scope;
        GUIStyle _huge, _big, _mid, _small;
        float _s;
        float _fps;
        bool _settingsWasOpen;
        string _dpiText, _sensText, _scopedText;

        public bool ShowDebug = true;

        public void Init(ChallengeRunner runner)
        {
            _r = runner;
            _scope = MakeScopeTexture(512);
        }

        void Update()
        {
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-5f);
            _fps = Mathf.Lerp(_fps, 1f / dt, 0.05f);
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f3Key.wasPressedThisFrame) ShowDebug = !ShowDebug;
        }

        void OnGUI()
        {
            if (_r == null) return;
            _s = Screen.height / 1080f;
            EnsureStyles();

            var phase = _r.Phase;
            bool scoped = _r.Look.Zoom > 1f;

            if (phase != Phase.Final)
            {
                bool overlay = scoped && (phase == Phase.Calibration || phase == Phase.Practice
                    ? _r.Look.Zoom >= 2.5f
                    : _r.Current.Weapon.ScopeOverlay);
                if (overlay) DrawScope();
                DrawCrosshair(overlay);
            }

            switch (phase)
            {
                case Phase.Intro: DrawIntro(); break;
                case Phase.Countdown: DrawHeader(); DrawCountdown(); break;
                case Phase.Live: DrawHeader(); DrawLive(); break;
                case Phase.Feedback: DrawHeader(); DrawFeedback(); break;
                case Phase.Summary: DrawHeader(); DrawSummary(); break;
                case Phase.Final: DrawFinal(); break;
                case Phase.Calibration: DrawCalibration(); break;
                case Phase.Practice: DrawPractice(); break;
            }

            if (ShowDebug) DrawDebug();
            DrawSettings();
        }

        // ───────────────────────────── Phases ─────────────────────────────

        void DrawHeader()
        {
            var c = _r.Current;
            string scope = c.startScoped ? $"  ·  scoped {c.Weapon.Zoom:0.##}x" : "";
            Text(new Rect(30 * _s, 24 * _s, 1200 * _s, 40 * _s),
                $"CHALLENGE {_r.ChallengeIndex + 1}/{_r.Records.Count}  ·  {c.title.ToUpperInvariant()}", _mid, Color.white, TextAnchor.UpperLeft);
            Text(new Rect(30 * _s, 62 * _s, 1200 * _s, 30 * _s),
                $"{c.Weapon.DisplayName}{scope}  ·  Attempt {_r.AttemptIndex + 1}/{ChallengeRunner.AttemptsPerChallenge}", _small, Dim, TextAnchor.UpperLeft);
        }

        void DrawIntro()
        {
            var c = _r.Current;
            Fill(new Rect(0, Screen.height * 0.30f, Screen.width, Screen.height * 0.34f), Panel);
            Centered(Screen.height * 0.33f, $"CHALLENGE {_r.ChallengeIndex + 1} / {_r.Records.Count}", _mid, Dim);
            Centered(Screen.height * 0.39f, c.title.ToUpperInvariant(), _huge, Color.white);
            string stars = new string('●', c.difficulty) + new string('○', 5 - c.difficulty);
            Centered(Screen.height * 0.51f, $"{c.Weapon.DisplayName}{(c.startScoped ? " (scoped)" : "")}   ·   Difficulty {stars}", _small, Color.white);
            Centered(Screen.height * 0.56f, c.reference, _small, Dim);
            // TODO: reference clip / reconstructed reference presentation goes here.
        }

        void DrawCountdown()
        {
            int n = Mathf.CeilToInt(ChallengeRunner.CountdownSeconds - (float)_r.PhaseElapsed);
            Centered(Screen.height * 0.22f, Mathf.Max(1, n).ToString(), _huge, Color.white);
            Centered(Screen.height * 0.34f, "Find the target. Flick on GO.", _small, Dim);
        }

        void DrawLive()
        {
            if (_r.LiveElapsed < ChallengeRunner.GoFlashSeconds)
                Centered(Screen.height * 0.22f, "GO", _huge, Good);
        }

        void DrawFeedback()
        {
            var a = _r.LastAttempt;
            if (a == null) return;
            DrawAttemptLine(Screen.height * 0.62f, a, null);
        }

        void DrawAttemptLine(float y, AttemptRecord a, string prefix)
        {
            string verdict = !a.Shot.Fired ? "TOO SLOW" : a.Shot.Hit ? "HEADSHOT" : "MISS";
            Color col = a.Shot.Hit ? Good : Bad;
            Centered(y, (prefix ?? "") + verdict, _big, col);
            if (a.Shot.Fired)
                Centered(y + 56 * _s, $"{a.Shot.ReactionSeconds * 1000:0} ms   ·   {a.Shot.DeviationDegrees:0.00}° off   ·   {a.Score.Total} pts", _mid, Color.white);
        }

        void DrawSummary()
        {
            var rec = _r.CurrentRecord;
            float w = 900 * _s, h = 330 * _s;
            var box = new Rect((Screen.width - w) / 2, Screen.height * 0.55f, w, h);
            Fill(box, Panel);
            Text(new Rect(box.x, box.y + 14 * _s, w, 40 * _s), "ATTEMPT COMPARISON", _mid, Dim, TextAnchor.UpperCenter);

            var best = rec.Best;
            for (int i = 0; i < ChallengeRunner.AttemptsPerChallenge; i++)
            {
                var a = rec.Attempts[i];
                float cx = box.x + w * (i == 0 ? 0.25f : 0.75f);
                var col = new Rect(cx - w * 0.22f, box.y + 64 * _s, w * 0.44f, h - 80 * _s);
                bool isBest = a != null && a == best;
                Text(new Rect(col.x, col.y, col.width, 36 * _s), $"ATTEMPT {i + 1}{(isBest ? "  (BEST)" : "")}", _mid, isBest ? Good : Color.white, TextAnchor.UpperCenter);
                if (a == null) continue;
                string verdict = !a.Shot.Fired ? "No shot" : a.Shot.Hit ? "Headshot" : "Miss";
                string body = $"{verdict}\n" +
                              (a.Shot.Fired ? $"{a.Shot.ReactionSeconds * 1000:0} ms\n{a.Shot.DeviationDegrees:0.00}° off\n" : "—\n—\n") +
                              $"Hit {a.Score.Execution} · Speed {a.Score.Speed} · Aim {a.Score.Precision}";
                Text(new Rect(col.x, col.y + 44 * _s, col.width, 150 * _s), body, _small, Color.white, TextAnchor.UpperCenter);
                Text(new Rect(col.x, col.y + 190 * _s, col.width, 50 * _s), $"{a.Score.Total}", _big, isBest ? Good : Color.white, TextAnchor.UpperCenter);
            }
            Text(new Rect(box.x, box.yMax - 34 * _s, w, 30 * _s), "click to continue", _small, Dim, TextAnchor.UpperCenter);
        }

        void DrawFinal()
        {
            var recs = _r.Records;
            var attempts = recs.SelectMany(r => r.Attempts).Where(a => a != null).ToList();
            var hits = attempts.Where(a => a.Shot.Hit).ToList();
            int total = recs.Sum(r => r.BestScore);
            int max = recs.Count * 1000;
            string avg = hits.Count > 0 ? $"{hits.Average(a => a.Shot.ReactionSeconds) * 1000:0} ms" : "—";
            string fastest = hits.Count > 0 ? $"{hits.Min(a => a.Shot.ReactionSeconds) * 1000:0} ms" : "—";
            var bestRec = recs.OrderByDescending(r => r.BestScore).FirstOrDefault();

            Fill(new Rect(0, 0, Screen.width, Screen.height), Panel);
            Centered(Screen.height * 0.07f, "FINAL SCORE", _mid, Dim);
            Centered(Screen.height * 0.11f, $"{total} / {max}", _huge, Color.white);
            Centered(Screen.height * 0.25f,
                $"Hits {hits.Count}/{attempts.Count}   ·   Avg time to hit {avg}   ·   Fastest hit {fastest}   ·   Best flick: {bestRec?.Def.title}",
                _small, Color.white);

            float w = 1100 * _s, rowH = 44 * _s, x = (Screen.width - w) / 2, y = Screen.height * 0.34f;
            string[] headers = { "#", "CHALLENGE", "WEAPON", "ATTEMPT 1", "ATTEMPT 2", "BEST" };
            float[] cols = { 0f, 0.06f, 0.42f, 0.60f, 0.75f, 0.90f };
            for (int c = 0; c < headers.Length; c++)
                Text(new Rect(x + cols[c] * w, y, 300 * _s, rowH), headers[c], _small, Dim, TextAnchor.UpperLeft);
            for (int i = 0; i < recs.Count; i++)
            {
                var r = recs[i];
                float ry = y + (i + 1) * rowH;
                string[] cells =
                {
                    $"{i + 1}", r.Def.title, r.Def.Weapon.DisplayName,
                    Cell(r.Attempts[0]), Cell(r.Attempts[1]), $"{r.BestScore}",
                };
                for (int c = 0; c < cells.Length; c++)
                    Text(new Rect(x + cols[c] * w, ry, 400 * _s, rowH), cells[c], _mid, c == 5 ? Good : Color.white, TextAnchor.UpperLeft);
            }
            Centered(Screen.height * 0.88f, "Click to play again   ·   R restart   ·   Esc settings", _small, Dim);
        }

        static string Cell(AttemptRecord a)
        {
            if (a == null) return "—";
            string mark = !a.Shot.Fired ? "○" : a.Shot.Hit ? "●" : "×";
            return $"{mark} {a.Score.Total}";
        }

        void DrawCalibration()
        {
            var look = _r.Look;
            float w = 980 * _s;
            var box = new Rect((Screen.width - w) / 2, Screen.height * 0.62f, w, 300 * _s);
            Fill(box, Panel);
            Text(new Rect(box.x, box.y + 14 * _s, w, 40 * _s), "CALIBRATION", _mid, Dim, TextAnchor.UpperCenter);
            Text(new Rect(box.x, box.y + 56 * _s, w, 70 * _s), $"{_r.CalibrationYaw:0.0}°", _big, Color.white, TextAnchor.UpperCenter);
            string body =
                $"Zoom {look.Zoom:0.##}x   ·   {look.CmPer360:0.0} cm/360   ·   {look.DegreesPerCount:0.#####}°/count\n" +
                $"Put the mouse on a ruler mark, press SPACE to zero, then move it {look.CmPer360:0.0} cm to the right.\n" +
                "The reading should be 360°. Z cycles zoom levels. C to exit.";
            Text(new Rect(box.x, box.y + 140 * _s, w, 140 * _s), body, _small, Color.white, TextAnchor.UpperCenter);
        }

        void DrawPractice()
        {
            var look = _r.Look;
            var p = _r.Practice;
            Text(new Rect(30 * _s, 24 * _s, 1400 * _s, 40 * _s), "PRACTICE  ·  FREE FLICKS", _mid, Color.white, TextAnchor.UpperLeft);
            Text(new Rect(30 * _s, 62 * _s, 1400 * _s, 30 * _s),
                $"Zoom {look.Zoom:0.##}x (Z)   ·   {look.CmPer360:0.0} cm/360   ·   P to exit",
                _small, Dim, TextAnchor.UpperLeft);

            string acc = p.Shots > 0 ? $"{100.0 * p.Hits / p.Shots:0}%" : "—";
            string avg = p.Hits > 0 ? $"{p.AvgHitMs:0} ms" : "—";
            Text(new Rect(30 * _s, 100 * _s, 1400 * _s, 30 * _s),
                $"Headshots {p.Hits}/{p.Shots} ({acc})   ·   Avg time to hit {avg}   ·   Avg deviation {p.AvgDeviation:0.00}°",
                _small, Color.white, TextAnchor.UpperLeft);

            // Expected hand movement for the current flick: same angle in the reference game needs the same cm.
            if (_r.PracticeTargetLive)
            {
                double cm = _r.PracticeFlickAngle / 360.0 * look.CmPer360;
                Centered(Screen.height * 0.70f, $"flick {_r.PracticeFlickAngle:0.0}°  ≈  {cm:0.0} cm of mouse travel", _small, Dim);
            }

            if (p.HasLast)
            {
                var s = p.Last;
                string verdict = !s.Fired ? "TOO SLOW" : s.Hit ? "HEADSHOT" : "MISS";
                string detail = s.Fired
                    ? $"{s.ReactionSeconds * 1000:0} ms   ·   {s.DeviationDegrees:0.00}° off   ·   flick {p.LastFlickAngle:0.0}°"
                    : $"flick {p.LastFlickAngle:0.0}°";
                Centered(Screen.height * 0.76f, verdict, _mid, s.Hit ? Good : Bad);
                Centered(Screen.height * 0.80f, detail, _small, Color.white);
            }
        }

        void DrawDebug()
        {
            var look = _r.Look;
            string s = $"{_fps:0} fps   ·   {Screen.width}x{Screen.height}   ·   DPI {_r.Settings.Dpi}  sens {_r.Settings.Sensitivity:0.###}  scoped {_r.Settings.ScopedMultiplier:0.##}\n" +
                       $"zoom {look.Zoom:0.##}x   ·   vFOV {look.Camera.fieldOfView:0.0}°   ·   {look.CmPer360:0.0} cm/360   ·   F3 hide";
            Text(new Rect(16 * _s, Screen.height - 64 * _s, 1400 * _s, 60 * _s), s, _small, Dim, TextAnchor.UpperLeft);
        }

        // ───────────────────────────── Settings panel ─────────────────────────────

        void DrawSettings()
        {
            if (!_r.SettingsOpen) { _settingsWasOpen = false; return; }
            var st = _r.Settings;
            if (!_settingsWasOpen)
            {
                _settingsWasOpen = true;
                _dpiText = st.Dpi.ToString(CultureInfo.InvariantCulture);
                _sensText = st.Sensitivity.ToString("0.###", CultureInfo.InvariantCulture);
                _scopedText = st.ScopedMultiplier.ToString("0.###", CultureInfo.InvariantCulture);
            }

            float w = 720 * _s, h = 520 * _s;
            var rect = new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h);
            Fill(rect, Panel);

            int fs = Mathf.RoundToInt(24 * _s);
            GUI.skin.label.fontSize = fs;
            GUI.skin.textField.fontSize = fs;
            GUI.skin.button.fontSize = fs;

            GUILayout.BeginArea(new Rect(rect.x + 30 * _s, rect.y + 24 * _s, w - 60 * _s, h - 48 * _s));
            GUILayout.Label("SETTINGS", _mid);
            GUILayout.Space(12 * _s);
            Field("Mouse DPI (kiosk preset)", ref _dpiText);
            Field("In-game sensitivity", ref _sensText);
            Field("Scoped sensitivity multiplier", ref _scopedText);

            if (int.TryParse(_dpiText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int dpi) && dpi > 0) st.Dpi = dpi;
            if (TryFloat(_sensText, out float sens) && sens > 0) st.Sensitivity = sens;
            if (TryFloat(_scopedText, out float sc) && sc > 0) st.ScopedMultiplier = sc;

            GUILayout.Space(16 * _s);
            double hip = SensitivityMath.CmPer360(st.Dpi, SensitivityMath.DegreesPerCount(st.Sensitivity));
            GUILayout.Label($"Hip: {hip:0.0} cm/360");
            foreach (var kind in new[] { WeaponKind.Rifle, WeaponKind.Marksman, WeaponKind.Sniper, WeaponKind.LightSniper })
            {
                var spec = Weapons.Get(kind);
                double cm = SensitivityMath.CmPer360(st.Dpi, SensitivityMath.DegreesPerCount(st.Sensitivity, st.ScopedMultiplier, spec.Zoom));
                GUILayout.Label($"{spec.DisplayName} {spec.Zoom:0.##}x: {cm:0.0} cm/360");
            }
            GUILayout.Space(16 * _s);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reset defaults"))
            {
                st.ResetToDefaults();
                _settingsWasOpen = false;
            }
            if (GUILayout.Button("Close (Esc)")) _r.ToggleSettings();
            GUILayout.EndHorizontal();
            GUILayout.Label("C: calibration test   ·   P: practice flicks   ·   R: restart session", _small);
            GUILayout.EndArea();
        }

        void Field(string label, ref string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(420 * _s));
            value = GUILayout.TextField(value ?? "", GUILayout.Width(180 * _s));
            GUILayout.EndHorizontal();
        }

        static bool TryFloat(string s, out float v) =>
            float.TryParse((s ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);

        // ───────────────────────────── Crosshair & scope ─────────────────────────────

        void DrawCrosshair(bool scopeOverlay)
        {
            float cx = Screen.width / 2f, cy = Screen.height / 2f;
            if (scopeOverlay)
            {
                // Thin black scope lines + tiny centre dot
                float t = Mathf.Max(1f, 1.5f * _s), r = Screen.height / 2f;
                Fill(new Rect(cx - r, cy - t / 2, r * 2, t), Color.black);
                Fill(new Rect(cx - t / 2, cy - r, t, r * 2), Color.black);
                float d = Mathf.Max(2f, 3f * _s);
                Fill(new Rect(cx - d / 2, cy - d / 2, d, d), CrosshairColor);
                return;
            }

            // Simple 4-line crosshair with outline
            float th = Mathf.Max(2f, Mathf.Round(2f * _s));
            float len = Mathf.Round(7f * _s), gap = Mathf.Round(4f * _s), o = 1f;
            Rect[] lines =
            {
                new Rect(cx - th / 2, cy - gap - len, th, len),
                new Rect(cx - th / 2, cy + gap, th, len),
                new Rect(cx - gap - len, cy - th / 2, len, th),
                new Rect(cx + gap, cy - th / 2, len, th),
            };
            foreach (var l in lines) Fill(new Rect(l.x - o, l.y - o, l.width + 2 * o, l.height + 2 * o), new Color(0, 0, 0, 0.8f));
            foreach (var l in lines) Fill(l, CrosshairColor);
        }

        void DrawScope()
        {
            float size = Screen.height;
            float x = (Screen.width - size) / 2f;
            GUI.DrawTexture(new Rect(x, 0, size, size), _scope);
            Fill(new Rect(0, 0, x + 1, Screen.height), Color.black);
            Fill(new Rect(x + size - 1, 0, Screen.width - x - size + 1, Screen.height), Color.black);
        }

        static Texture2D MakeScopeTexture(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "ScopeMask" };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                float a = Mathf.Clamp01((d - 0.965f) / 0.035f);
                px[y * n + x] = new Color32(0, 0, 0, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply(false);
            return tex;
        }

        // ───────────────────────────── Helpers ─────────────────────────────

        void EnsureStyles()
        {
            if (_huge == null)
            {
                _huge = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter };
                _big = new GUIStyle(_huge);
                _mid = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
                _small = new GUIStyle(GUI.skin.label) { wordWrap = true };
                foreach (var st in new[] { _huge, _big, _mid, _small }) st.normal.textColor = Color.white;
            }
            _huge.fontSize = Mathf.RoundToInt(96 * _s);
            _big.fontSize = Mathf.RoundToInt(48 * _s);
            _mid.fontSize = Mathf.RoundToInt(30 * _s);
            _small.fontSize = Mathf.RoundToInt(22 * _s);
        }

        void Centered(float y, string text, GUIStyle style, Color color) =>
            Text(new Rect(0, y, Screen.width, style.fontSize * 1.6f), text, style, color, TextAnchor.UpperCenter);

        void Text(Rect r, string text, GUIStyle style, Color color, TextAnchor anchor)
        {
            var prevAnchor = style.alignment;
            style.alignment = anchor;
            var prev = GUI.color;
            float sh = Mathf.Max(1f, 2f * _s);
            GUI.color = new Color(0, 0, 0, 0.7f * color.a);
            GUI.Label(new Rect(r.x + sh, r.y + sh, r.width, r.height), text, style);
            GUI.color = color;
            GUI.Label(r, text, style);
            GUI.color = prev;
            style.alignment = prevAnchor;
        }

        static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }
    }
}
