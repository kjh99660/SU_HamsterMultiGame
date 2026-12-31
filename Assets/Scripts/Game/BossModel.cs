using UnityEngine;

namespace Assets.Scripts
{
    // 햄저씨. 볼과 팔다리는 몸에 이어진 메시다. 귀, 눈썹, 콧수염과 착용물은 별도 파츠다.
    public sealed class BossModel
    {
        public const float Scale = 1.3f;
        internal const float ThrowScale = 1.3f;
        public readonly HamsterModel Hamster;

        private readonly SkinnedMeshRenderer _skin;
        private readonly Material _restFace, _blowFace;
        private readonly int _puffShape;
        private readonly BossScarf _scarf;
        internal readonly BossMotion Motion;
        internal Vector3 ReleasePoint => _butt.position;
        internal Vector3 Mouth => Hamster.Body.TransformPoint(new Vector3(0f, 0.595f, 0.36f));

        internal const float Footstep = 0.75f;
        private Vector3 _last;
        private float _walk, _weight;
        private bool _placed;
        private readonly BossFlag _flag;
        private readonly Transform _armL, _armR, _footL, _footR, _butt;
        private readonly Quaternion _restL, _restR;
        private readonly Quaternion _soleL, _soleR;
        private readonly Vector3 _stepL, _stepR;

        public BossModel(Transform parent, GoodsModel paint, bool helmet)
        {
            Hamster = HamsterModel.BuildBoss(parent, paint, this);
            var body = Hamster.Body;
            var trunk = body.Find("HamjeossiRig/Trunk");
            _scarf = new BossScarf(body, trunk);
            _armL = trunk.Find("Arm_L");
            _armR = trunk.Find("Arm_R");
            _footL = trunk.Find("Foot_L");
            _footR = trunk.Find("Foot_R");
            _restL = _armL.localRotation;
            _restR = _armR.localRotation;
            _stepL = _footL.localPosition;
            _stepR = _footR.localPosition;
            _soleL = _footL.localRotation;
            _soleR = _footR.localRotation;
            _skin = body.Find("Fur").GetComponent<SkinnedMeshRenderer>();
            _puffShape = _skin.sharedMesh.GetBlendShapeIndex("Puff");
            _restFace = _skin.sharedMaterial;
            _blowFace = paint.Chorong.BossCoat(true);
            Hamster.Hat = body.Find("Hardhat").gameObject;
            Hamster.SetHat(helmet);

            // 콧수염 밑에서 바깥쪽으로 물어 정면에서도 담배 끝이 보인다.
            var cigar = Prop(body, "Cigarette");
            Hamster.Cigar = cigar.gameObject;
            cigar.SetLocalPositionAndRotation(new Vector3(0.023f, 0.601f, 0.338f), Quaternion.Euler(9f, 52f, 0f));
            cigar.localScale = Vector3.one * 1.12f;
            HamsterModel.Cigarette(cigar, paint);
            if (helmet) return;

            Motion = new BossMotion();
            _butt = Prop(body, "Throw");
            _butt.localScale = Vector3.one * ThrowScale;
            HamsterModel.Cigarette(_butt, paint, 0f);
            _flag = Prop(body, "Surrender").gameObject.AddComponent<BossFlag>();
            _flag.Build(paint);
        }

        private static Transform Prop(Transform body, string name)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(body, false);
            obj.SetActive(false);
            return obj.transform;
        }

        // 팔 길이와 어깨 위치는 보존한다. 손에 든 소품은 같은 회전으로 손끝을 따라간다.
        private static Vector3 Aim(Transform arm, Quaternion rest, float side, Vector3 target, float amount, float swing = 0f)
        {
            var hand = new Vector3(side * 66f, -89f, 99f) / 680f;
            var turn = Quaternion.Euler(-swing, 0f, 0f);
            if (amount > 0f) turn = Quaternion.Slerp(turn, Quaternion.FromToRotation(hand, target), amount);
            arm.localRotation = turn * rest;
            return arm.localPosition + turn * hand;
        }

        // 상차를 도울 때는 일반 작업자의 운반, 기쁨, 넘어짐 상태를 그대로 받는다.
        internal void MoveLimbs(float walk, float sway, bool carry, float joy, in HamsterAction action)
        {
            float step = Mathf.Sin(walk) * sway;
            if (action.Falling)
            {
                _footL.SetLocalPositionAndRotation(_stepL, _soleL);
                _footR.SetLocalPositionAndRotation(_stepR, _soleR);
            }
            else PlantFeet(step, -Mathf.Cos(walk) * sway, 0f, 0f);
            MoveArm(_armL, _restL, -1f, step, carry, joy, action);
            MoveArm(_armR, _restR, 1f, -step, carry, joy, action);
            _scarf.Step();
        }

        // 발바닥을 지면에 맞추고, 디딘 발과 반대쪽만 발끝부터 들어 올린다.
        private void PlantFeet(float step, float lift, float yaw, float jump)
        {
            var turn = Quaternion.Euler(0f, yaw, 0f);
            Place(_footL, _stepL, _soleL, -step, lift, 1f);
            Place(_footR, _stepR, _soleR, step, -lift, -1f);

            void Place(Transform foot, Vector3 ankle, Quaternion sole, float forward, float up, float lead)
            {
                float air = Mathf.Max(0f, up);
                float pitch = -air * 5f - jump * lead * 9f;
                var offset = new Vector3(0f, air * 0.042f + jump * 0.018f, 0.018f + forward * 0.095f + jump * lead * 0.057f);
                var root = Hamster.Root;
                foot.SetPositionAndRotation(root.TransformPoint(turn * (ankle + offset)),
                    root.rotation * turn * Quaternion.Euler(pitch, 0f, 0f) * sole);
            }
        }

        private void MoveArm(Transform arm, Quaternion rest, float side, float step, bool carry, float joy, in HamsterAction action)
        {
            var shoulder = side < 0f ? _scarf.Left : _scarf.Right;
            var swing = action.Swing;
            if (swing.Side == side)
            {
                var reach = Vector3.Slerp(new Vector3(side, 0.4f, 0.45f), new Vector3(-side * 0.55f, 0.2f, 1.5f), swing.Across);
                float raise = swing.Raise * (1f - swing.Lower);
                Aim(arm, rest, side, reach, raise);
                shoulder.Pose(raise: raise, across: swing.Across);
            }
            else if (joy > 0f)
            {
                Aim(arm, rest, side, new Vector3(side, 0.67f, 0.23f), joy);
                shoulder.Pose(raise: joy);
            }
            else if (carry)
            {
                Aim(arm, rest, side, new Vector3(-side * 0.32f, -0.31f, 1f), 1f);
                shoulder.Pose(carry: true);
            }
            else
            {
                float angle = 14f * step + action.Flinch * 18f;
                arm.localRotation = Quaternion.Euler(-angle, 0f, 0f) * rest;
                shoulder.Pose(angle);
            }
        }

        public void Hide()
        {
            _placed = false;
            _walk = _weight = 0f;
            Motion.Reset();
        }

        // 보스의 도약과 착지는 시뮬레이션이 이동시킨다. 이동한 수평 거리만 보폭에 더한다.
        public void Draw(GameSim sim, Vector3 position, Quaternion rotation, float tickOffset)
        {
            var boss = sim.State.Boss;
            var pose = Motion.Sample(boss, sim.Tuning, sim.Bosses.Phase, tickOffset);
            var body = Hamster.Body;
            Hamster.Root.SetPositionAndRotation(position, rotation);
            var delta = position - _last;
            _last = position;
            delta.y = 0f;
            float distance = _placed && delta.sqrMagnitude < 1f ? delta.magnitude : 0f;
            _placed = true;
            bool walking = boss.Stage == BossStage.Walk || boss.Stage == BossStage.Idle;
            float dt = Time.deltaTime;
            if (walking) _walk = Mathf.Repeat(_walk + distance * Mathf.PI / Footstep, 2f * Mathf.PI);
            float target = walking && dt > 0f ? Mathf.Clamp01(distance / (dt * 1.25f)) : 0f;
            _weight = Mathf.MoveTowards(_weight, target, dt * 8f);
            float step = Mathf.Sin(_walk) * _weight;
            float lift = -Mathf.Cos(_walk) * _weight;
            float breath = Mathf.Sin(Time.time * (boss.Fighting ? 5f : 2.4f));
            var tilt = pose.Tilt + new Vector3(1.8f * _weight, 4f * step, -3.3f * lift);
            var shift = pose.Offset + new Vector3(0.019f * lift,
                0.006f * breath + 0.034f * Mathf.Abs(lift) - 0.022f * pose.Tuck, 0f);
            // 얼굴과 팔다리는 같은 크기를 유지한다. 무게 이동은 골반을 중심으로 한다.
            var pivot = new Vector3(0f, 0.19f, 0.045f);
            var turn = Quaternion.Euler(tilt);
            body.SetLocalPositionAndRotation(shift + pivot - turn * pivot, turn);

            var face = pose.Blowing ? _blowFace : _restFace;
            if (_skin.sharedMaterial != face) _skin.sharedMaterial = face;
            Hamster.Show(pose.Smoking, false, false);

            PoseArm(_armL, _restL, _scarf.Left, -1f, step, pose);
            var hand = PoseArm(_armR, _restR, _scarf.Right, 1f, -step, pose);
            _flag.Wave(Vector3.Lerp(_armR.localPosition, hand, 0.93f), pose.Flag, pose.Wave);
            _butt.gameObject.SetActive(pose.Throwing);
            _butt.SetLocalPositionAndRotation(hand, Quaternion.Euler(-58f + 60f * pose.Across, 12f, 0f));
            PlantFeet(step, lift, 0.77f * pose.Tilt.y, pose.Air);

            // 팔을 들 때 볼과 목도리가 함께 손이 지나갈 자리를 내준다.
            float puff = Mathf.Min(pose.Puff, 1f - Mathf.Max(_scarf.Left.Cross, _scarf.Right.Cross));
            if (pose.Throwing) puff = Mathf.Min(puff, 0.57f * (1f - 0.7f * _scarf.Right.Fold));
            if (pose.Side == 0f && pose.Raise > 0f) puff = Mathf.Min(puff, 1f - 0.73f * _scarf.Left.Fold);
            _skin.SetBlendShapeWeight(_puffShape, 100f * puff);
            _scarf.Puff(100f * puff);
            _scarf.Step();
        }

        private static Vector3 PoseArm(Transform arm, Quaternion rest, BossScarf.Shoulder shoulder,
            float side, float step, in BossMotion.Pose pose)
        {
            float raise = pose.Side == side || pose.Side == 0f ? pose.Raise : 0f;
            float angle = step * 17f + pose.Tuck * 7f + pose.Air * 12f;
            var reach = new Vector3(side, 0.4f, 0.45f);
            if (pose.Flag > 0f)
                reach = new Vector3(side, 0.54f + 0.21f * Mathf.Sin(pose.Wave), 0.3f + 0.11f * Mathf.Cos(pose.Wave));
            else if (pose.Side == 0f) reach = new Vector3(side, 0.7f, 0.3f);
            else if (raise > 0f)
            {
                reach = Vector3.Slerp(reach, new Vector3(side, 0.68f, -0.3f), pose.Back);
                reach = Vector3.Slerp(reach, new Vector3(-side * 0.55f, 0.2f, 1.5f), pose.Across);
            }
            shoulder.Pose(angle * (1f - raise), raise: raise, across: pose.Across);
            return Aim(arm, rest, side, reach, raise, angle);
        }
    }
}
