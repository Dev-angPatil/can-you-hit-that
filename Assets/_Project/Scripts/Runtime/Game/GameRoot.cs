using CanYouHitThat.Data;
using CanYouHitThat.Environment;
using UnityEngine;

namespace CanYouHitThat.Game
{
    /// <summary>
    /// Builds the whole prototype from code: press Play in any scene (even an empty one).
    /// Existing scene cameras/lights are disabled so they don't interfere.
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (FindAnyObjectByType<GameRoot>() != null) return;
            new GameObject("GameRoot").AddComponent<GameRoot>();
        }

        void Awake()
        {
            // Lowest input latency: no vsync, uncapped frame rate.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;

            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.enabled = false;
            foreach (var l in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) l.enabled = false;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.enabled = false;

            var camGo = new GameObject("PlayerCamera") { tag = "MainCamera" };
            camGo.transform.SetParent(transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();

            var env = new GameObject("Environment").AddComponent<EnvironmentHost>();
            env.transform.SetParent(transform, false);
            env.Init(cam);

            var settings = AimSettings.Load();
            var look = camGo.AddComponent<PlayerLook>();
            look.Init(settings);

            var target = FlickTarget.Create(transform);

            var runner = gameObject.AddComponent<ChallengeRunner>();
            runner.Init(look, target, env, settings, ChallengeLibrary.Load());

            gameObject.AddComponent<Hud>().Init(runner);
        }
    }
}
