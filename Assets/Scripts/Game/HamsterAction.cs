using UnityEngine;

namespace Assets.Scripts
{
    // 1인칭 앞발과 다른 사람이 보는 팔이 같은 박자로 볼 앞을 지난다.
    internal readonly struct PawSwing
    {
        public const float Seconds = 0.24f;
        public readonly float Side, Raise, Across, Follow, Lower;

        public PawSwing(float side, float seconds)
        {
            Side = side;
            Raise = Mathf.SmoothStep(0f, 1f, seconds / 0.055f);
            Across = Mathf.SmoothStep(0f, 1f, (seconds - 0.036f) / 0.064f);
            Follow = Mathf.SmoothStep(0f, 1f, (seconds - 0.08f) / 0.055f);
            Lower = Mathf.SmoothStep(0f, 1f, (seconds - 0.13f) / (Seconds - 0.13f));
        }
    }

    // 같은 시간축으로 내 화면과 다른 사람 화면에서 오른발 → 왼발 → 오른발 순으로 판다.
    internal struct DigMotion
    {
        private float _blend;
        public float Weight => Mathf.SmoothStep(0f, 1f, _blend);
        public Vector2 Left { get; private set; }
        public Vector2 Right { get; private set; }

        public void Step(SimPlayer player, float dt)
        {
            if (player == null || player.Held >= 0 || player.Stun > 0f || player.Cough > 0f || player.Down > 0f)
            {
                this = default;
                return;
            }
            bool digging = player.DigThing >= 0;
            _blend = Mathf.MoveTowards(_blend, digging ? 1f : 0f, dt / 0.12f);
            if (!digging) return;   // 도중에 놓아도 마지막 자세에서 아래로 빠진다.
            float beat = player.DigTime * (3f / ThingSystem.DigSeconds);
            Right = Stroke(Mathf.Repeat(beat, 2f));
            Left = Stroke(Mathf.Repeat(beat + 1f, 2f));
        }

        // x는 손을 모아 뻗는 양, y는 아래로 긁고 옆으로 털어 내는 양.
        private static Vector2 Stroke(float phase)
        {
            float lift = Mathf.SmoothStep(0f, 1f, phase / 0.45f);
            float pull = Mathf.SmoothStep(0f, 1f, (phase - 0.46f) / 0.54f);
            float release = Mathf.SmoothStep(0f, 1f, (phase - 1f) / 0.67f);
            return new Vector2(lift * (1f - pull), pull * (1f - release));
        }
    }

    // 화면에만 쓰는 시간과 방향. 밀려나는 거리와 행동 제한은 판이 정한다.
    internal struct HamsterAction
    {
        private float _swing, _side, _hit, _hitSide, _fall, _groundTime;
        private bool _down, _stunned;
        private Vector3 _push, _fallDir;

        public PawSwing Swing { get; private set; }
        public DigMotion Dig;
        public Vector3 Head { get; private set; }
        public float Flinch { get; private set; }
        public float Brace { get; private set; }
        public float Tuck { get; private set; }
        public float PawL { get; private set; }
        public float PawR { get; private set; }
        public float FootL { get; private set; }
        public float FootR { get; private set; }
        public Vector3 Floor { get; private set; }
        public bool Falling => _fall > 0f;
        public bool Active => Swing.Side != 0f || _hit > 0f || _fall > 0f || Dig.Weight > 0f;

        public void Slap(float side)
        {
            _swing = PawSwing.Seconds;
            _side = side;
        }

        public void Impact(Vector3 push, bool fall)
        {
            push.y = 0f;
            _push = push.normalized;
            _swing = 0f;
            _hit = fall ? 0f : 0.48f;
            // 정면에서 왼손으로 맞으면 내 시점의 왼쪽으로, 다음 타격은 반대로 돈다.
            _hitSide = _hitSide < 0f ? 1f : -1f;
        }

        public void Step(Transform body, bool stunned, bool down, bool four, bool vested, float dt, SimPlayer player = null)
        {
            var local = _push == Vector3.zero ? Vector3.zero : body.parent.InverseTransformDirection(_push);
            if (down && !_down)
            {
                // 정면 충돌과 송장을 밟고 미끄러질 때 등을 대는 방향이 다르다.
                if (local.sqrMagnitude < 0.01f) local = Vector3.back;
                float side = local.x < 0f ? -1f : 1f;
                float bias = local.z > 0f ? 1.1f : 0.7f;
                _fallDir = (local + Vector3.right * (side * bias * Mathf.Abs(local.z))).normalized;
                if (four) _fallDir = Vector3.right * side;
                _swing = _hit = 0f;
                _groundTime = 0f;
            }
            else if (stunned && !_stunned && !down && _hit <= 0f)
            {
                // 중간 입장 등으로 맞은 사건을 못 받은 경우
                Impact(Vector3.zero, false);
                local = Vector3.zero;
            }
            _down = down;
            _stunned = stunned;
            _fall = Mathf.MoveTowards(_fall, down ? 1f : 0f, dt / (down ? 0.43f : 0.4f));
            if (_fall >= 1f) _groundTime += dt;
            _swing = Mathf.Max(0f, _swing - dt);
            _hit = Mathf.Max(0f, _hit - dt);
            Swing = _swing > 0f ? new PawSwing(_side, PawSwing.Seconds - _swing) : default;
            Head = Vector3.zero;
            Flinch = Brace = Tuck = PawL = PawR = FootL = FootR = 0f;
            Dig.Step(_fall > 0f || _hit > 0f || _swing > 0f ? null : player, dt);
            if (_fall > 0f) Fall(body, four, vested);
            else if (_hit > 0f) Recoil(body, local);
            else if (_swing > 0f) Strike(body);
            else if (Dig.Weight > 0f) Scoop(body);
            if (!down && _hit <= 0f) _push = Vector3.zero;
        }

        private void Scoop(Transform body)
        {
            float dip = Dig.Right.y + Dig.Left.y;
            float twist = Dig.Left.x - Dig.Right.x;
            body.localRotation *= Quaternion.Euler(new Vector3(13f + 5f * dip, 7f * twist, 3f * twist) * Dig.Weight);
            // 몸을 숙일 때 앞쪽 발끝에 체중을 실어 발이 바닥 아래로 사라지지 않게 한다.
            body.localPosition += new Vector3(0f, 0.03f - 0.008f * dip, 0.022f) * Dig.Weight;
            Head = new Vector3(4f + 3f * dip, -4f * twist, 0f) * Dig.Weight;
        }

        private void Strike(Transform body)
        {
            var s = Swing;
            float wind = s.Raise * (1f - s.Across);
            float reach = s.Across * (1f - s.Lower);
            float twist = s.Side * (14f * wind - (24f + 14f * s.Follow) * reach);
            body.localRotation *= Quaternion.Euler(1.5f * reach, twist, s.Side * (3f * wind - 2f * reach));
            body.localPosition += new Vector3(0f, 0.014f * (wind + reach), 0.14f * reach - 0.015f * wind);
            Head = new Vector3(2f * reach, -0.32f * twist, 0f);
        }

        private void Recoil(Transform body, Vector3 local)
        {
            // 고개가 먼저 돌아가고 어깨와 앞발이 뒤따른다. 충격 한 번에 한 번만 휘청인다.
            float t = 0.48f - _hit;
            float snap = Mathf.SmoothStep(0f, 1f, (t - 0.035f) / 0.065f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.12f) / 0.21f));
            float lean = Mathf.SmoothStep(0f, 1f, (t - 0.06f) / 0.11f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.17f) / 0.31f));
            float side = Mathf.Abs(local.x) > 0.32f ? Mathf.Sign(local.x) : _hitSide;
            Flinch = lean;
            Head = new Vector3(-7f * snap + 6f * lean, 15f * side * snap, -6f * side * snap);
            body.localRotation *= Quaternion.Euler(10f * local.z * lean, 12f * side * lean, -9f * side * lean);
            body.localPosition += Vector3.up * (0.043f * lean);
        }

        // 바닥에 내려앉은 뒤 딱 두 번. 두 번째는 작게, 오래 기절해 있어도 반복하지 않는다.
        private static float Paddle(float t)
        {
            if (t <= 0f || t >= 0.7f) return 0f;
            float amount = t < 0.36f ? 1f : 0.55f;
            float u = (t < 0.36f ? t : t - 0.36f) / 0.34f;
            return amount * Mathf.SmoothStep(0f, 1f, u / 0.4f) * Mathf.SmoothStep(0f, 1f, (1f - u) / 0.6f);
        }

        private void Fall(Transform body, bool four, bool vested)
        {
            // 넘어질 때는 가속하고, 일어날 때는 앞발을 모아 짚은 다음 몸을 밀어 올린다.
            float f = _fall;
            float drop = Mathf.Clamp01(f / 0.7f);
            float turn = _down ? drop * drop * (2f - drop) : Mathf.SmoothStep(0f, 1f, (f - 0.09f) / 0.82f);
            float landing = _down ? Mathf.SmoothStep(0f, 1f, (f - 0.54f) / 0.16f) * Mathf.SmoothStep(0f, 1f, (1f - f) / 0.3f) : 0f;
            float lift = 4f * turn * (1f - turn);
            Brace = _down ? lift : Mathf.SmoothStep(0f, 1f, f / 0.42f) * Mathf.SmoothStep(0f, 1f, (1f - f) / 0.18f);
            Tuck = turn;
            float kick = _down ? lift : Brace;
            float near = 0.35f * turn + 0.6f * landing;
            float far = 0.52f * turn + 0.7f * kick;
            FootL = _fallDir.x < 0f ? near : far;
            FootR = _fallDir.x < 0f ? far : near;
            // 위쪽 앞발부터 번갈아 움직이고 반대편 뒷발이 조금 늦게 따라온다.
            float left = _groundTime - (_fallDir.x > 0f ? 0.06f : 0.22f);
            float right = _groundTime - (_fallDir.x > 0f ? 0.22f : 0.06f);
            float free = Mathf.SmoothStep(0f, 1f, (f - 0.82f) / 0.18f);
            PawL = Paddle(left) * free;
            PawR = Paddle(right) * free;
            // 네발은 옆으로 누워 이미 접힌 뒷발을 살짝 편다.
            float stroke = (four ? -0.32f : 0.32f) * free;
            FootL += stroke * Paddle(right - 0.045f);
            FootR += stroke * Paddle(left - 0.045f);
            Head = new Vector3(6f * turn + 8f * Brace - 6f * landing, four ? 0f : -8f * _fallDir.x * turn, 5f * _fallDir.x * lift);
            var roll = Quaternion.AngleAxis(90f * turn + 5f * landing, Vector3.Cross(Vector3.up, _fallDir));
            // 네발 체형은 몸이 길어서 옆으로 구를 때 등뼈를 수평으로 유지한다.
            var rot = four ? roll : roll * Quaternion.Euler(0f, _fallDir.x * (9f * turn + (_down ? 0f : 25f * lift)), 0f);
            // 회전 중심은 발끝에서 둥근 배로 넘어간다. 몸통 중심이 충돌 위치를 크게 벗어나지 않게 한다.
            var floor = Quaternion.Inverse(rot) * Vector3.up;
            Floor = -floor;
            float radius = Mathf.Sqrt(floor.x * floor.x + floor.z * floor.z);
            float feet = (four ? 0.2f : 0.25f) * Mathf.Abs(floor.x) + 0.055f * Mathf.Abs(floor.z);
            float girth = vested ? 0.403f : 0.388f;
            if (four) girth += 0.018f * turn * turn + 0.01f * landing;
            else girth += 0.009f * landing - 0.012f * Mathf.Max(0f, floor.z - 0.4f);
            float belly = girth * radius - 0.19f * floor.y;
            float height = Mathf.Max(feet, belly) + 0.006f * lift;
            var at = _fallDir * (0.115f * turn - 0.32f * radius);
            body.SetLocalPositionAndRotation(at + Vector3.up * height, rot);
        }
    }
}
