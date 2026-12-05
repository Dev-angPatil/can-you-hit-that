using UnityEngine;
using UnityEngine.Rendering;

namespace CanYouHitThat.Environment
{
    /// <summary>Owns the sun and the currently loaded flick set; swaps sets when a challenge needs a different one.</summary>
    public class EnvironmentHost : MonoBehaviour
    {
        Camera _camera;
        Light _sun;
        GameObject _current;

        public string CurrentId { get; private set; }

        public void Init(Camera camera)
        {
            _camera = camera;
            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.transform.SetParent(transform, false);
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.65f;
        }

        public void Show(string id)
        {
            var set = FlickSets.Get(id);
            if (_current != null && CurrentId == set.Id) return;

            if (_current != null)
            {
                _current.SetActive(false); // removes colliders immediately
                Destroy(_current);
            }

            Kit.Palette = set.Palette;
            _current = new GameObject($"Set: {set.Id}");
            _current.transform.SetParent(transform, false);
            set.Build(_current.transform);
            CurrentId = set.Id;
            ApplyLighting(set.Lighting);
            Physics.SyncTransforms();
        }

        void ApplyLighting(SetLighting l)
        {
            _sun.transform.rotation = Quaternion.Euler(l.SunEuler);
            _sun.color = l.SunColor;
            _sun.intensity = l.SunIntensity;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = l.AmbientSky;
            RenderSettings.ambientEquatorColor = l.AmbientEquator;
            RenderSettings.ambientGroundColor = l.AmbientGround;
            RenderSettings.fog = false;
            RenderSettings.skybox = null;

            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = l.Sky;
        }
    }
}
