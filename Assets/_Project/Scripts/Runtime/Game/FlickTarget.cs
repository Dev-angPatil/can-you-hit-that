using CanYouHitThat.Data;
using UnityEngine;

namespace CanYouHitThat.Game
{
    /// <summary>Head-sized sphere. Hit detection is analytic (see AimMath), so it has no collider.</summary>
    public class FlickTarget : MonoBehaviour
    {
        static readonly Color IdleColor = new Color(1f, 0.82f, 0.15f);
        static readonly Color HitColor = new Color(0.25f, 1f, 0.55f);
        static readonly Color MissColor = new Color(1f, 0.28f, 0.3f);

        Material _mat;
        Vector3 _basePos, _axis;
        float _speed, _travel;
        double _moveStart;
        bool _moving;

        public float Radius { get; private set; }
        public Vector3 Position => transform.position;

        public static FlickTarget Create(Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Target";
            go.transform.SetParent(parent, false);
            Destroy(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var t = go.AddComponent<FlickTarget>();
            t._mat = r.material;
            t._mat.EnableKeyword("_EMISSION");
            return t;
        }

        public void Setup(ChallengeDefinition def)
        {
            _basePos = def.TargetBasePosition();
            _axis = def.StrafeAxis();
            _speed = def.strafeSpeed;
            _travel = def.strafeDistance;
            _moving = false;
            Radius = def.targetRadius;
            transform.position = _basePos;
            transform.localScale = Vector3.one * (Radius * 2f);
            SetColor(IdleColor);
        }

        /// <summary>Static target at an explicit position (practice mode).</summary>
        public void SetupAt(Vector3 position, float radius)
        {
            _basePos = position;
            _speed = 0f;
            _moving = false;
            Radius = radius;
            transform.position = position;
            transform.localScale = Vector3.one * (Radius * 2f);
            SetColor(IdleColor);
        }

        public void StartMoving(double now)
        {
            _moveStart = now;
            _moving = _speed != 0f;
        }

        public void Freeze() => _moving = false;

        public void Tick(double now)
        {
            if (!_moving) return;
            float s = Mathf.Abs(_speed) * (float)(now - _moveStart);
            float offset = _travel > 0f ? Mathf.PingPong(s, _travel) : s;
            transform.position = _basePos + _axis * (offset * Mathf.Sign(_speed));
        }

        public void ShowHit() => SetColor(HitColor);
        public void ShowMiss() => SetColor(MissColor);

        void SetColor(Color c)
        {
            _mat.color = c;
            _mat.SetColor("_EmissionColor", c * 0.6f);
        }
    }
}
