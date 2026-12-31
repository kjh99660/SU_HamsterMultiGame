using UnityEngine;

namespace Assets.Scripts
{
    // 햄저씨의 목도리. 어깨는 팔 자세에 맞춰 접고, 매듭 아래 두 자락만 관성으로 움직인다.
    internal sealed class BossScarf
    {
        internal sealed class Shoulder
        {
            private readonly SkinnedMeshRenderer _cloth;
            private readonly int _swing, _carry, _lift, _cross;
            public float Fold { get; private set; }
            public float Cross { get; private set; }

            public Shoulder(SkinnedMeshRenderer cloth, string suffix)
            {
                _cloth = cloth;
                var mesh = cloth.sharedMesh;
                _swing = mesh.GetBlendShapeIndex("Swing_" + suffix);
                _carry = mesh.GetBlendShapeIndex("Carry_" + suffix);
                _lift = mesh.GetBlendShapeIndex("Lift_" + suffix);
                _cross = mesh.GetBlendShapeIndex("Cross_" + suffix);
            }

            // 팔이 어깨에 닿기 전에 밑단부터 접는다. 자세가 바뀌면 이전 보정값을 지운다.
            public void Pose(float swing = 0f, bool carry = false, float raise = 0f, float across = 0f)
            {
                float rest = 1f - Mathf.Clamp01(raise);
                Fold = 1f - rest * rest * rest * rest;
                // 손이 앞을 가로지르는 중간 지점까지 어깨를 빼고 위쪽 접힘을 조금 남긴다.
                Cross = Fold * Mathf.SmoothStep(0f, 1f, across * 2f);
                _cloth.SetBlendShapeWeight(_swing, 100f * Mathf.Clamp01(swing / 32f));
                _cloth.SetBlendShapeWeight(_carry, carry ? 100f : 0f);
                _cloth.SetBlendShapeWeight(_lift, 100f * (Fold - 0.95f * Cross));
                _cloth.SetBlendShapeWeight(_cross, 100f * Cross);
            }
        }

        // Trunk 기준으로 매듭의 가로 방향과 배에서 바깥으로 향하는 방향.
        private static readonly Vector3 Across = new Vector3(-0.945f, 0f, -0.327f).normalized;
        private static readonly Vector3 Outward = new Vector3(-0.327f, 0f, 0.945f).normalized;

        private struct Spring
        {
            private float _angle, _speed;

            public float Follow(float target, float frequency, float damping, float dt)
            {
                _speed += dt * (frequency * frequency * (target - _angle) - 2f * damping * frequency * _speed);
                _angle += dt * _speed;
                return _angle;
            }
        }

        private sealed class Tail
        {
            public readonly Transform Root;
            private readonly Transform _end;
            private readonly Quaternion _rest, _endRest, _inverseRest;
            private readonly float _frequency, _response;
            private Spring _side, _front, _bend, _flare;

            public Tail(Transform trunk, string name, float hz, float response)
            {
                Root = trunk.Find(name + "_01");
                _end = Root.Find(name + "_02");
                _rest = Root.localRotation;
                _inverseRest = Quaternion.Inverse(_rest);
                _endRest = _end.localRotation;
                _frequency = 2f * Mathf.PI * hz;
                _response = response;
            }

            public void Reset()
            {
                _side = _front = _bend = _flare = default;
                Root.localRotation = _rest;
                _end.localRotation = _endRest;
            }

            private static Quaternion Turn(float side, float front) =>
                Quaternion.AngleAxis(-side * Mathf.Rad2Deg, Outward) * Quaternion.AngleAxis(front * Mathf.Rad2Deg, Across);

            public Vector2 Step(float sideways, float forward, int steps, float dt, Vector2? outer = null)
            {
                float x = 0f, z = 0f, bend = 0f, flare = 0f;
                for (int i = 0; i < steps; ++i)
                {
                    x = _side.Follow(sideways * _response, _frequency, 0.93f, dt);
                    z = _front.Follow(forward * _response, _frequency, 0.95f, dt);
                    bend = _bend.Follow(x * 0.77f, _frequency * 0.87f, 0.89f, dt);
                    flare = _flare.Follow(z * 0.67f, _frequency * 0.87f, 0.91f, dt);
                }
                // 배 쪽으로 접어들지 않고 짧은 자락은 항상 긴 자락 안쪽에 남는다.
                float side = x * 0.75f;
                float front = Mathf.Max(0f, z) * 0.8f + Mathf.Abs(side) * 0.26f;
                flare = Mathf.Max(0f, flare - z * 0.34f);
                if (outer.HasValue)
                {
                    front = Mathf.Min(front, outer.Value.x * 0.45f);
                    flare = Mathf.Min(flare, outer.Value.y * 0.45f);
                }
                else front += 0.005f;

                Root.localRotation = Turn(side, front) * _rest;
                _end.localRotation = _inverseRest * Turn(bend - x * 0.42f, flare) * _rest * _endRest;
                return new Vector2(front, flare);
            }
        }

        public readonly Shoulder Left, Right;
        private readonly SkinnedMeshRenderer _cloth;
        private readonly int _puff;
        private readonly Transform _trunk;
        private readonly Tail _long, _short;
        private Vector3 _lastPosition, _velocity;
        private float _lastDt;
        private int _frame = -2;

        public BossScarf(Transform body, Transform trunk)
        {
            _trunk = trunk;
            _cloth = body.Find("Scarf").GetComponent<SkinnedMeshRenderer>();
            _puff = _cloth.sharedMesh.GetBlendShapeIndex("Puff");
            Left = new Shoulder(_cloth, "L");
            Right = new Shoulder(_cloth, "R");
            _long = new Tail(trunk, "Scarf_Long", 2.4f, 0.39f);
            _short = new Tail(trunk, "Scarf_Short", 3.45f, 0.245f);
            var bounds = _cloth.localBounds;
            bounds.Expand(0.18f);
            _cloth.localBounds = bounds;
        }

        public void Puff(float weight) => _cloth.SetBlendShapeWeight(_puff, weight);

        private static float Limit(float angle, float limit) => limit * (float)System.Math.Tanh(angle / limit);

        // 몸의 회전과 크기까지 정해진 뒤 한 프레임에 한 번만 계산한다.
        public void Step()
        {
            int frame = Time.frameCount;
            if (frame == _frame) return;
            float dt = Time.deltaTime;
            Vector3 pivot = _long.Root.position;
            Vector3 delta = pivot - _lastPosition;
            bool restart = frame != _frame + 1 || dt <= 0f || dt > 0.1f || delta.sqrMagnitude > 1f;
            _lastPosition = pivot;
            _frame = frame;
            if (restart)
            {
                _velocity = Vector3.zero;
                _lastDt = 0f;
                _long.Reset();
                _short.Reset();
                return;
            }

            Vector3 speed = delta / (dt * BossModel.Scale);
            Vector3 acceleration = _lastDt > 0f ? (speed - _velocity) * (2f / (dt + _lastDt)) : Vector3.zero;
            _velocity = speed;
            _lastDt = dt;
            Vector3 force = _trunk.InverseTransformDirection(Physics.gravity - acceleration);
            float x = Vector3.Dot(force, Across);
            float z = Vector3.Dot(force, Outward) + Mathf.Max(0f, Physics.gravity.y - force.y) * 0.15f;
            float side = Limit(x * 0.046f, 0.33f);
            float front = Limit(z * 0.036f, 0.235f);
            int steps = Mathf.CeilToInt(dt * 192f);
            var outer = _long.Step(side, front, steps, dt / steps);
            _short.Step(side, front, steps, dt / steps, outer);
        }
    }
}
