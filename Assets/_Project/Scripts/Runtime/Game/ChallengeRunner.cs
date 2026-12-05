using System;
using System.Collections.Generic;
using CanYouHitThat.Core;
using CanYouHitThat.Data;
using CanYouHitThat.Environment;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CanYouHitThat.Game
{
    public enum Phase { Intro, Countdown, Live, Feedback, Summary, Final, Calibration, Practice }

    /// <summary>Running stats for free-flick practice.</summary>
    public class PracticeStats
    {
        public int Shots, Hits;
        public double SumHitSeconds, SumDeviation;
        public ShotOutcome Last;
        public double LastFlickAngle; // degrees the crosshair had to travel for the last target
        public bool HasLast;

        public double AvgHitMs => Hits > 0 ? SumHitSeconds / Hits * 1000.0 : 0;
        public double AvgDeviation => Shots > 0 ? SumDeviation / Shots : 0;

        public void Add(ShotOutcome s, double flickAngle)
        {
            Shots++;
            if (s.Fired) SumDeviation += s.DeviationDegrees;
            if (s.Hit) { Hits++; SumHitSeconds += s.ReactionSeconds; }
            Last = s;
            LastFlickAngle = flickAngle;
            HasLast = true;
        }

        public void Reset()
        {
            Shots = Hits = 0;
            SumHitSeconds = SumDeviation = 0;
            HasLast = false;
        }
    }

    public class AttemptRecord
    {
        public ShotOutcome Shot;
        public ScoreBreakdown Score;
    }

    public class ChallengeRecord
    {
        public ChallengeDefinition Def;
        public readonly AttemptRecord[] Attempts = new AttemptRecord[ChallengeRunner.AttemptsPerChallenge];

        public AttemptRecord Best
        {
            get
            {
                AttemptRecord best = null;
                foreach (var a in Attempts)
                    if (a != null && (best == null || a.Score.Total > best.Score.Total)) best = a;
                return best;
            }
        }

        public int BestScore => Best?.Score.Total ?? 0;
    }

    /// <summary>
    /// Session state machine: for each challenge → Intro → (Countdown → Live → Feedback) × 2 → Summary,
    /// then Final. Owns input ordering: look is applied first, then the shot is resolved, every frame.
    /// </summary>
    public class ChallengeRunner : MonoBehaviour
    {
        public const int AttemptsPerChallenge = 2;
        public const float IntroSeconds = 1.5f;
        public const float CountdownSeconds = 3f;
        public const float FeedbackSeconds = 1.2f;
        public const float SummarySeconds = 4f;
        public const float GoFlashSeconds = 0.35f;

        static readonly float[] CalibrationZooms = { 1f, 1.25f, 1.5f, 2.5f, 3.5f };

        public static double Now => Time.realtimeSinceStartupAsDouble;

        public PlayerLook Look { get; private set; }
        public FlickTarget Target { get; private set; }
        public EnvironmentHost Env { get; private set; }
        public AimSettings Settings { get; private set; }
        public IReadOnlyList<ChallengeRecord> Records => _records;
        public Phase Phase { get; private set; }
        public int ChallengeIndex { get; private set; }
        public int AttemptIndex { get; private set; }
        public ChallengeDefinition Current => _challenges[Mathf.Min(ChallengeIndex, _challenges.Count - 1)];
        public ChallengeRecord CurrentRecord => _records[Mathf.Min(ChallengeIndex, _records.Count - 1)];
        public AttemptRecord LastAttempt { get; private set; }
        public double PhaseElapsed => Now - _phaseStart;
        public double LiveElapsed => Now - _goTime;
        public bool SettingsOpen { get; private set; }
        public double CalibrationYaw => Look.Yaw - _calibrationZeroYaw;

        public const float PracticeTargetRadius = 0.12f;
        public const float PracticeTimeoutSeconds = 3f;
        public PracticeStats Practice { get; } = new PracticeStats();
        public bool PracticeTargetLive { get; private set; }
        /// <summary>Angle from the crosshair to the current practice target when it spawned.</summary>
        public double PracticeFlickAngle { get; private set; }

        double _practiceNextSpawn, _practiceHideAt;
        readonly System.Random _rng = new System.Random();

        List<ChallengeDefinition> _challenges;
        List<ChallengeRecord> _records;
        double _phaseStart, _goTime, _calibrationZeroYaw;
        int _calibrationZoomIndex;
        bool _attemptInterrupted;

        InputAction _fire;
        bool _firePending;
        double _fireTime;

        readonly List<GameObject> _markers = new List<GameObject>();

        public void Init(PlayerLook look, FlickTarget target, EnvironmentHost env, AimSettings settings,
            List<ChallengeDefinition> challenges)
        {
            Env = env;
            Look = look;
            Target = target;
            Settings = settings;
            _challenges = challenges;

            // Action callback gives us the input event's own timestamp (not frame time).
            _fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            _fire.performed += OnFire;
            _fire.Enable();

            LockCursor();
            StartSession();
        }

        void OnDestroy()
        {
            if (_fire == null) return;
            _fire.performed -= OnFire;
            _fire.Dispose();
        }

        void OnFire(InputAction.CallbackContext ctx)
        {
            if (_firePending) return; // keep the earliest click of the frame
            _firePending = true;
            _fireTime = ctx.time;
        }

        // ───────────────────────────── Session flow ─────────────────────────────

        public void StartSession()
        {
            _records = new List<ChallengeRecord>();
            foreach (var c in _challenges) _records.Add(new ChallengeRecord { Def = c });
            ChallengeIndex = 0;
            LastAttempt = null;
            BeginChallenge();
        }

        void BeginChallenge()
        {
            AttemptIndex = 0;
            SetupAttempt();
            Enter(Phase.Intro);
        }

        /// <summary>Puts camera, zoom and target into the exact starting state of the current challenge.</summary>
        void SetupAttempt()
        {
            var d = Current;
            ClearMarkers();
            Env.Show(d.environmentId);
            Look.InputEnabled = false;
            Look.transform.position = d.cameraPosition;
            Look.SetView(d.startYaw, d.startPitch);
            Look.SetZoom(d.Zoom);
            Target.gameObject.SetActive(true);
            Target.Setup(d);
        }

        void RestartAttempt()
        {
            SetupAttempt();
            Enter(Phase.Countdown);
        }

        void Enter(Phase p)
        {
            Phase = p;
            _phaseStart = Now;
        }

        void Update()
        {
            HandleKeys();

            bool fired = _firePending;
            double fireTime = _fireTime;
            _firePending = false;

            if (SettingsOpen) return;

            // Lost focus (alt-tab / editor Esc): pause, and replay the attempt once focus returns.
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                if (Phase == Phase.Countdown || Phase == Phase.Live) _attemptInterrupted = true;
                if (Phase == Phase.Practice && PracticeTargetLive) _attemptInterrupted = true;
                Look.InputEnabled = false;
                if (fired) LockCursor(); // this click only grabs focus, it is not a shot
                return;
            }
            if (Phase == Phase.Calibration || Phase == Phase.Practice) Look.InputEnabled = true;
            if (_attemptInterrupted)
            {
                _attemptInterrupted = false;
                if (Phase == Phase.Practice) _goTime = Now; // don't count time spent unfocused
                else { RestartAttempt(); return; }
            }

            Look.Tick();
            Target.Tick(Now);

            switch (Phase)
            {
                case Phase.Intro:
                    if (PhaseElapsed >= IntroSeconds) Enter(Phase.Countdown);
                    break;

                case Phase.Countdown: // look locked on the pro's crosshair placement; clicks ignored
                    if (PhaseElapsed >= CountdownSeconds)
                    {
                        Enter(Phase.Live);
                        _goTime = _phaseStart;
                        Look.InputEnabled = true;
                        Target.StartMoving(_goTime);
                    }
                    break;

                case Phase.Live:
                    if (fired) ResolveShot(Math.Max(0.0, fireTime - _goTime));
                    else if (LiveElapsed >= Current.maxTime) RecordAttempt(ShotOutcome.NoShot);
                    break;

                case Phase.Feedback:
                    if (PhaseElapsed >= FeedbackSeconds) AfterFeedback();
                    break;

                case Phase.Summary:
                    if (PhaseElapsed >= SummarySeconds || (fired && PhaseElapsed > 0.6)) NextChallenge();
                    break;

                case Phase.Final:
                    if (fired && PhaseElapsed > 1.5) StartSession();
                    break;

                case Phase.Calibration:
                    var kb = Keyboard.current;
                    if (kb != null && kb.spaceKey.wasPressedThisFrame) _calibrationZeroYaw = Look.Yaw;
                    HandleZoomCycleKey();
                    break;

                case Phase.Practice:
                    HandleZoomCycleKey();
                    TickPractice(fired, fireTime);
                    break;
            }
        }

        void HandleZoomCycleKey()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.zKey.wasPressedThisFrame) return;
            _calibrationZoomIndex = (_calibrationZoomIndex + 1) % CalibrationZooms.Length;
            Look.SetZoom(CalibrationZooms[_calibrationZoomIndex]);
        }

        // ───────────────────────────── Practice (free flicks) ─────────────────────────────

        void TogglePractice()
        {
            if (Phase == Phase.Practice) { StartSession(); return; }

            ClearMarkers();
            Env.Show(FlickSets.Range);
            Target.gameObject.SetActive(false);
            Look.transform.position = new Vector3(0f, 1.6f, 0f);
            Look.SetView(0, 0);
            _calibrationZoomIndex = 0;
            Look.SetZoom(1f);
            Look.InputEnabled = true;
            Practice.Reset();
            PracticeTargetLive = false;
            _practiceNextSpawn = Now + 0.8;
            Enter(Phase.Practice);
        }

        void TickPractice(bool fired, double fireTime)
        {
            if (!PracticeTargetLive)
            {
                if (Target.gameObject.activeSelf && Now >= _practiceHideAt)
                {
                    Target.gameObject.SetActive(false);
                    ClearMarkers();
                }
                if (Now >= _practiceNextSpawn) SpawnPracticeTarget();
                return;
            }

            ShotOutcome? shot = null;
            if (fired) shot = MeasureShot(Math.Max(0.0, fireTime - _goTime));
            else if (Now - _goTime >= PracticeTimeoutSeconds) shot = ShotOutcome.NoShot;
            if (shot == null) return;

            var s = shot.Value;
            if (s.Hit) Target.ShowHit();
            else
            {
                Target.ShowMiss();
                if (s.Fired) SpawnImpactMarker(Look.transform.position, Look.transform.forward);
            }
            Practice.Add(s, PracticeFlickAngle);
            PracticeTargetLive = false;
            _practiceHideAt = Now + 0.35;
            _practiceNextSpawn = Now + 0.7 + _rng.NextDouble() * 0.6; // random delay so it's not rhythmic
        }

        /// <summary>Random flick from the current view: 15–100° sideways, kept inside the arena.</summary>
        void SpawnPracticeTarget()
        {
            double yawOff = (15.0 + _rng.NextDouble() * 85.0) * (_rng.Next(2) == 0 ? -1 : 1);
            double pitch = -1.0 + _rng.NextDouble() * 11.0; // absolute pitch keeps targets above floor/blocks
            float dist = 12f + (float)_rng.NextDouble() * 23f;

            double yaw = Look.Yaw + yawOff;
            Vector3 eye = Look.transform.position;
            Vector3 dir = Quaternion.Euler(-(float)pitch, (float)(yaw % 360.0), 0f) * Vector3.forward;

            Target.gameObject.SetActive(true);
            Target.SetupAt(eye + dir * dist, PracticeTargetRadius);

            Vector3 fwd = Look.transform.forward;
            PracticeFlickAngle = AimMath.AngleBetween(fwd.x, fwd.y, fwd.z, dir.x, dir.y, dir.z);
            _goTime = Now;
            PracticeTargetLive = true;
        }

        void HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) ToggleSettings();
            if (SettingsOpen) return;
            if (kb.rKey.wasPressedThisFrame) StartSession();
            if (kb.cKey.wasPressedThisFrame) ToggleCalibration();
            if (kb.pKey.wasPressedThisFrame) TogglePractice();
        }

        /// <summary>Measures the shot from the camera's current orientation against the target.</summary>
        ShotOutcome MeasureShot(double reactionSeconds)
        {
            Transform eye = Look.transform;
            Vector3 fwd = eye.forward, toTarget = Target.Position - eye.position;
            double deviation = AimMath.AngleBetween(fwd.x, fwd.y, fwd.z, toTarget.x, toTarget.y, toTarget.z);
            bool hit = AimMath.RayHitsSphere(deviation, toTarget.magnitude, Target.Radius);
            return new ShotOutcome(hit, reactionSeconds, deviation);
        }

        void ResolveShot(double reactionSeconds)
        {
            var shot = MeasureShot(reactionSeconds);
            Target.Freeze();
            if (shot.Hit) Target.ShowHit();
            else SpawnImpactMarker(Look.transform.position, Look.transform.forward);
            RecordAttempt(shot);
        }

        void RecordAttempt(ShotOutcome shot)
        {
            Look.InputEnabled = false;
            Target.Freeze();
            if (!shot.Hit) Target.ShowMiss();

            var rec = new AttemptRecord { Shot = shot, Score = Scoring.Score(shot, Current.GetScoringParams()) };
            CurrentRecord.Attempts[AttemptIndex] = rec;
            LastAttempt = rec;
            Enter(Phase.Feedback);
        }

        void AfterFeedback()
        {
            if (AttemptIndex + 1 < AttemptsPerChallenge)
            {
                AttemptIndex++;
                RestartAttempt(); // identical initial scenario
            }
            else Enter(Phase.Summary);
        }

        void NextChallenge()
        {
            ChallengeIndex++;
            if (ChallengeIndex < _challenges.Count) { BeginChallenge(); return; }

            ClearMarkers();
            Target.gameObject.SetActive(false);
            Look.SetZoom(1f);
            Enter(Phase.Final);
        }

        // ───────────────────────────── Settings & calibration ─────────────────────────────

        public void ToggleSettings()
        {
            SettingsOpen = !SettingsOpen;
            if (SettingsOpen)
            {
                Look.InputEnabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            Settings.Save();
            LockCursor();
            if (Phase == Phase.Countdown || Phase == Phase.Live) RestartAttempt();
            if (Phase == Phase.Calibration || Phase == Phase.Practice) Look.InputEnabled = true;
            if (Phase == Phase.Practice && PracticeTargetLive) _goTime = Now; // don't count paused time
        }

        void ToggleCalibration()
        {
            if (Phase == Phase.Calibration) { StartSession(); return; }

            ClearMarkers();
            Env.Show(FlickSets.Range);
            Target.gameObject.SetActive(false);
            Look.transform.position = new Vector3(0f, 1.6f, 0f);
            Look.SetView(0, 0);
            _calibrationZoomIndex = 0;
            Look.SetZoom(1f);
            _calibrationZeroYaw = Look.Yaw;
            Look.InputEnabled = true;
            Enter(Phase.Calibration);
        }

        static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // ───────────────────────────── Feedback visuals ─────────────────────────────

        void SpawnImpactMarker(Vector3 origin, Vector3 dir)
        {
            if (!Physics.Raycast(origin, dir, out var hit, 500f)) return;
            var m = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            m.name = "Impact";
            Destroy(m.GetComponent<Collider>());
            m.transform.position = hit.point;
            m.transform.localScale = Vector3.one * Mathf.Max(0.06f, hit.distance * 0.004f);
            m.GetComponent<Renderer>().material.color = new Color(0.1f, 0.1f, 0.12f);
            _markers.Add(m);
        }

        void ClearMarkers()
        {
            foreach (var m in _markers) if (m != null) Destroy(m);
            _markers.Clear();
        }
    }
}
