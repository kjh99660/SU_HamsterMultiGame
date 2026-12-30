using UnityEngine;

namespace Assets.Scripts
{
    // 햄저씨. 볼과 팔다리는 몸에 이어진 메시다. 귀, 눈썹, 콧수염과 착용물은 별도 파츠다.
    public sealed class BossModel
    {
        public const float Scale = 1.3f;
        public readonly HamsterModel Hamster;

        private readonly SkinnedMeshRenderer _skin;
        private readonly Material _restFace, _blowFace;
        private readonly int _puffShape;
        private readonly Transform _armL, _armR, _footL, _footR, _butt, _flag;
        private readonly Quaternion _restL, _restR;
        private readonly Quaternion _soleL, _soleR;
        private readonly Vector3 _stepL, _stepR;
        private float _puff, _squash;

        public BossModel(Transform parent, GoodsModel paint, bool helmet)
        {
            Hamster = HamsterModel.BuildBoss(parent, paint, this);
            var body = Hamster.Body;
            var trunk = body.Find("HamjeossiRig/Trunk");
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
            cigar.SetLocalPositionAndRotation(new Vector3(0.023f, 0.597f, 0.341f), Quaternion.Euler(13f, 41f, 0f));
            cigar.localScale = Vector3.one * 1.12f;
            HamsterModel.Cigarette(cigar, paint);
            if (helmet) return;

            _butt = Prop(body, "Throw");
            _butt.localScale = Vector3.one * 1.55f;
            HamsterModel.Cigarette(_butt, paint);
            _flag = Prop(body, "Surrender");
            GoodsModel.Part(_flag, PrimitiveType.Cylinder, new Vector3(0f, 0.14f, 0f), new Vector3(0.021f, 0.2f, 0.021f), Vector3.zero, paint.Paint(new Color32(72, 46, 36, 255)));
            GoodsModel.Part(_flag, PrimitiveType.Cube, new Vector3(0.14f, 0.24f, 0f), new Vector3(0.28f, 0.19f, 0.012f), new Vector3(0f, 0f, 4f), paint.Paint(new Color32(255, 249, 233, 255)));
        }

        private static Transform Prop(Transform body, string name)
        {
            var obj = new GameObject(name);
            obj.transform.SetParent(body, false);
            obj.SetActive(false);
            return obj.transform;
        }

        // 팔 길이와 어깨 위치는 보존한다. 손에 든 소품은 같은 회전으로 손끝을 따라간다.
        private static Vector3 Aim(Transform arm, Quaternion rest, float side, Vector3 target, float amount)
        {
            var hand = new Vector3(side * 66f, -89f, 99f) / 680f;
            var turn = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(hand, target), amount);
            arm.localRotation = turn * rest;
            return arm.localPosition + turn * hand;
        }

        // 싸울 때와 트럭 상차를 도울 때 같은 뼈대를 쓴다.
        internal void MoveLimbs(float walk, float sway, bool carry, float joy, in HamsterAction action)
        {
            float step = Mathf.Sin(walk) * sway;
            if (!action.Falling) PlantFeet(step);
            else
            {
                _footL.SetLocalPositionAndRotation(_stepL, _soleL);
                _footR.SetLocalPositionAndRotation(_stepR, _soleR);
            }
            MoveArm(_armL, _restL, -1f, step, carry, joy, action);
            MoveArm(_armR, _restR, 1f, -step, carry, joy, action);
        }

        // 몸을 기울이거나 숨을 들이켜도 슬리퍼 밑창은 발 기준 높이를 유지한다.
        private void PlantFeet(float step)
        {
            var root = Hamster.Root;
            var left = _stepL + new Vector3(0f, Mathf.Max(0f, step) * 0.03f, step * 0.04f);
            var right = _stepR + new Vector3(0f, Mathf.Max(0f, -step) * 0.03f, -step * 0.04f);
            _footL.SetPositionAndRotation(root.TransformPoint(left), root.rotation * _soleL);
            _footR.SetPositionAndRotation(root.TransformPoint(right), root.rotation * _soleR);
        }

        private static void MoveArm(Transform arm, Quaternion rest, float side, float step, bool carry, float joy, in HamsterAction action)
        {
            var swing = action.Swing;
            if (swing.Side == side)
            {
                var reach = Vector3.Slerp(new Vector3(side, 0.4f, 0.45f), new Vector3(-side * 0.55f, 0.2f, 1.5f), swing.Across);
                Aim(arm, rest, side, reach, swing.Raise * (1f - swing.Lower));
            }
            else if (joy > 0f) Aim(arm, rest, side, new Vector3(side, 0.67f, 0.23f), joy);
            else if (carry) Aim(arm, rest, side, new Vector3(-side * 0.32f, -0.31f, 1f), 1f);
            else arm.localRotation = Quaternion.Euler(-14f * step - action.Flinch * 18f, 0f, 0f) * rest;
        }

        public void Flash() => _squash = 1f;

        public void Draw(SimBoss boss, int phase, Vector3 position, Quaternion rotation, float windup)
        {
            bool winding = boss.Stage == BossStage.Windup;
            bool inhale = winding && boss.Attack == BossAttack.Smoke;
            bool blow = boss.Attack == BossAttack.Donut && (winding || boss.Stage == BossStage.Attack);
            bool pitch = winding && boss.Attack == BossAttack.Butt;
            bool beaten = boss.Stage == BossStage.Beaten;
            bool flinch = boss.Flinch > 0f && boss.Stage == BossStage.Idle;
            float hurt = beaten || boss.Won ? 1f : boss.Fighting ? phase * 0.38f : 0f;
            _puff = Mathf.MoveTowards(_puff, inhale ? 1f : 0f, Time.deltaTime / (inhale ? 0.5f : 0.2f));
            _squash = Mathf.MoveTowards(_squash, 0f, Time.deltaTime * 6f);
            _skin.SetBlendShapeWeight(_puffShape, 100f * Mathf.Clamp01(hurt * 0.75f + _puff * 0.8f));
            var face = blow ? _blowFace : _restFace;
            if (_skin.sharedMaterial != face) _skin.sharedMaterial = face;
            Hamster.Show(!beaten && !blow, false, false);
            Hamster.Move(position, rotation, false, false, false);
            _butt.gameObject.SetActive(pitch);
            _flag.gameObject.SetActive(beaten);

            var body = Hamster.Body;
            float t = Time.time;
            if (beaten)
            {
                var hand = Aim(_armR, _restR, 1f, new Vector3(1f, 0.54f, 0.3f), 1f);
                _flag.SetLocalPositionAndRotation(hand, Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 20f - 9f));
                body.localRotation *= Quaternion.Euler(6f, 0f, Mathf.Sin(t * 2.2f) * 2f);
            }
            else if (flinch && boss.Won)
            {
                Aim(_armR, _restR, 1f, new Vector3(1f, 0.7f, 0.3f), 1f);
                Aim(_armL, _restL, -1f, new Vector3(-1f, 0.7f, 0.3f), 1f);
                body.localRotation *= Quaternion.Euler(-9f, Mathf.Sin(t * 40f) * 4f, 0f);
            }
            else if (flinch) body.localRotation *= Quaternion.Euler(-12f + Mathf.Abs(Mathf.Sin(t * 9f)) * 10f, 28f, 0f);
            else if (inhale) body.localRotation *= Quaternion.Euler(-14f * windup, 0f, 0f);
            else if (blow) body.localRotation *= Quaternion.Euler(6f, 0f, 0f);
            else if (pitch)
            {
                var hand = Aim(_armR, _restR, 1f, new Vector3(1f, 0.68f, -0.3f), windup);
                _butt.SetLocalPositionAndRotation(hand, Quaternion.Euler(-58f, 12f, 0f));
                body.localRotation *= Quaternion.Euler(-10f * windup, 26f * windup, 0f);
            }
            float breath = boss.Fighting ? 1f + Mathf.Sin(t * (5f + phase * 4f)) * (0.012f + phase * 0.012f) : 1f;
            float fluff = boss.Fighting ? 1.07f : 1f;
            body.localScale = new Vector3(fluff * (1f + _squash * 0.08f), fluff * breath * (beaten ? 0.91f : 1f) * (1f - _squash * 0.09f), fluff * (1f + _squash * 0.06f));
            PlantFeet(0f);
        }
    }
}
