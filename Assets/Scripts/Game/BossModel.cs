using UnityEngine;

namespace Assets.Scripts
{
    // 흡연장 아저씨의 임시 모습(P-200): 난닝구, 콧수염, 빗어 넘긴 머리, 목수건, 삼선 슬리퍼. 키는 햄스터의 1.3배다(DATA-04).
    // 뼈대는 HamsterModel을 그대로 쓴다. 모델이 오면 Build만 바꾼다.
    public sealed class BossModel
    {
        public const float Scale = 1.3f;

        public readonly HamsterModel Hamster;

        private readonly Transform[] _cheeks = new Transform[2];
        private readonly GameObject _mouth, _throwArm, _hands, _flag;
        private readonly Transform _cloth;
        private float _puff, _squash;

        // helmet: 진 뒤에 빨강 보호모를 쓰고 일하는 모습(P-155)
        public BossModel(Transform parent, GoodsModel paint, bool helmet)
        {
            var fur = new Color32(158, 134, 112, 255);
            Hamster = HamsterModel.Build(parent, paint, fur, helmet ? new Color32(222, 62, 52, 255) : (Color32?)null, null, special: true);
            Hamster.Root.name = "Smoking boss";
            Hamster.Root.localScale = Vector3.one * Scale;
            var body = Hamster.Body;
            var coat = paint.Paint(fur);
            var white = paint.Paint(new Color32(246, 244, 234, 255));
            var dark = paint.Paint(new Color32(62, 50, 44, 255));
            var skin = paint.Paint(new Color32(236, 196, 166, 255));
            var red = paint.Paint(new Color32(236, 104, 98, 255));

            Ball(body, 0f, 0.35f, 0.01f, 0.715f, 0.52f, 0.66f, white);           // 난닝구
            Ball(body, 0f, 0.3f, 0.16f, 0.5f, 0.42f, 0.46f, white);              // 배
            foreach (float s in new[] { -1f, 1f }) Part(body, PrimitiveType.Cube, new Vector3(s * 0.19f, 0.56f, 0.2f), new Vector3(0.075f, 0.16f, 0.05f), new Vector3(-28f, 0f, s * -8f), white);
            Ball(body, 0f, 0.545f, 0.03f, 0.63f, 0.13f, 0.6f, paint.Paint(new Color32(112, 178, 204, 255)));   // 목수건
            Part(body, PrimitiveType.Cube, new Vector3(-0.2f, 0.43f, 0.31f), new Vector3(0.11f, 0.22f, 0.04f), new Vector3(-8f, -28f, 6f), paint.Paint(new Color32(112, 178, 204, 255)));
            Ball(body, 0f, 0.6f, 0.2f, 0.43f, 0.21f, 0.285f, paint.Paint(new Color32(190, 180, 172, 255)));    // 거뭇한 턱
            foreach (float s in new[] { -1f, 1f })
            {
                Part(body, PrimitiveType.Capsule, new Vector3(s * 0.08f, 0.645f, 0.345f), new Vector3(0.065f, 0.09f, 0.05f), new Vector3(0f, 0f, 90f + s * 16f), dark);     // 콧수염
                Part(body, PrimitiveType.Cube, new Vector3(s * 0.135f, 0.845f, 0.285f), new Vector3(0.15f, 0.045f, 0.05f), new Vector3(0f, 0f, s * 14f), dark);            // 눈썹
                Part(Hamster.Root, PrimitiveType.Cube, new Vector3(s * 0.16f, 0.075f, 0.13f), new Vector3(0.2f, 0.05f, 0.1f), new Vector3(12f, 0f, 0f), paint.Paint(new Color32(44, 78, 150, 255)));   // 삼선 슬리퍼
                foreach (float z in new[] { 0.1f, 0.13f, 0.16f }) Part(Hamster.Root, PrimitiveType.Cube, new Vector3(s * 0.16f, 0.104f - (z - 0.1f) * 0.2f, z), new Vector3(0.202f, 0.006f, 0.012f), new Vector3(12f, 0f, 0f), white);
                _cheeks[s < 0f ? 0 : 1] = Part(body, PrimitiveType.Sphere, new Vector3(s * 0.21f, 0.62f, 0.17f), Vector3.one * 0.1f, Vector3.zero, red);
            }
            if (!helmet)
            {
                Ball(body, 0f, 0.885f, 0.03f, 0.36f, 0.14f, 0.34f, skin);
                for (int i = 0; i < 4; i++) Part(body, PrimitiveType.Capsule, new Vector3(0f, 0.955f - Mathf.Abs(i - 1.5f) * 0.008f, -0.06f + i * 0.055f), new Vector3(0.018f, 0.15f, 0.018f), new Vector3(0f, i * 5f - 8f, 90f), dark);
            }
            _mouth = Group(body, "Mouth");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                Part(_mouth.transform, PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * 0.05f, 0.59f + Mathf.Cos(a) * 0.05f, 0.36f), Vector3.one * 0.045f, Vector3.zero, red);
            }
            _throwArm = Group(body, "Throwing arm");
            Part(_throwArm.transform, PrimitiveType.Capsule, new Vector3(0.34f, 0.68f, -0.1f), new Vector3(0.14f, 0.2f, 0.14f), new Vector3(-35f, 0f, -20f), coat);
            var butt = Group(_throwArm.transform, "Butts").transform;
            butt.localPosition = new Vector3(0.4f, 0.9f, -0.22f);
            butt.localScale = Vector3.one * 1.6f;
            HamsterModel.Cigarette(butt, paint);
            _hands = Group(body, "Hands up");
            foreach (float s in new[] { -1f, 1f }) Part(_hands.transform, PrimitiveType.Capsule, new Vector3(s * 0.36f, 0.76f, 0.06f), new Vector3(0.13f, 0.2f, 0.13f), new Vector3(0f, 0f, s * -18f), coat);
            _flag = Group(body, "Handkerchief");
            Part(_flag.transform, PrimitiveType.Capsule, new Vector3(0.33f, 0.62f, 0.14f), new Vector3(0.13f, 0.17f, 0.13f), new Vector3(14f, 0f, -24f), coat);
            _cloth = Group(_flag.transform, "Cloth").transform;
            _cloth.localPosition = new Vector3(0.4f, 0.8f, 0.18f);
            Part(_cloth, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(0.025f, 0.2f, 0.025f), Vector3.zero, dark);
            Part(_cloth, PrimitiveType.Cube, new Vector3(0.15f, 0.28f, 0f), new Vector3(0.28f, 0.2f, 0.012f), new Vector3(0f, 0f, 5f), white);
            foreach (var part in new[] { _mouth, _throwArm, _hands, _flag }) part.SetActive(false);
            Swell(0f);
        }

        private static GameObject Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Transform Part(Transform parent, PrimitiveType type, Vector3 at, Vector3 size, Vector3 turn, Material material) => GoodsModel.Part(parent, type, at, size, turn, material);

        private static void Ball(Transform parent, float x, float y, float z, float w, float h, float d, Material material) =>
            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(w, h, d), Vector3.zero, material);

        private static void Set(GameObject part, bool on)
        {
            if (part.activeSelf != on) part.SetActive(on);
        }

        // 볼이 부은 정도 0~1. 맞을수록, 연기를 머금을수록 커진다.
        private void Swell(float amount)
        {
            float size = Mathf.Lerp(0.13f, 0.34f, amount);
            foreach (var cheek in _cheeks) cheek.localScale = new Vector3(size, size * 0.92f, size * 0.9f);
        }

        public void Flash() => _squash = 1f;

        public void Draw(SimBoss boss, int phase, Vector3 position, Quaternion rotation, float windup)
        {
            bool winding = boss.Stage == BossStage.Windup;
            bool inhale = winding && boss.Attack == BossAttack.Smoke, blow = boss.Attack == BossAttack.Donut && (winding || boss.Stage == BossStage.Attack), pitch = winding && boss.Attack == BossAttack.Butt;
            bool beaten = boss.Stage == BossStage.Beaten, flinch = boss.Flinch > 0f && boss.Stage == BossStage.Idle;
            float hurt = beaten || boss.Won ? 1f : boss.Fighting ? phase * 0.38f : 0f;
            _puff = Mathf.MoveTowards(_puff, inhale ? 1f : 0f, Time.deltaTime / (inhale ? 0.5f : 0.2f));
            _squash = Mathf.MoveTowards(_squash, 0f, Time.deltaTime * 6f);
            Swell(Mathf.Clamp01(hurt * 0.75f + _puff * 0.8f));
            Hamster.Show(!beaten && !blow, false, boss.Fighting && phase == 2);
            Hamster.Move(position, rotation, false, false, false);
            Set(_mouth, blow);
            Set(_throwArm, pitch);
            Set(_hands, flinch && boss.Won);
            Set(_flag, beaten);

            var body = Hamster.Body;
            float t = Time.time;
            if (beaten)
            {
                body.localPosition += Vector3.down * 0.15f;
                body.localRotation *= Quaternion.Euler(12f, 0f, Mathf.Sin(t * 2.2f) * 4f);
                _cloth.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 28f);
            }
            else if (flinch && boss.Won) body.localRotation *= Quaternion.Euler(-12f, Mathf.Sin(t * 40f) * 4f, 0f);
            else if (flinch) body.localRotation *= Quaternion.Euler(-16f + Mathf.Abs(Mathf.Sin(t * 9f)) * 14f, 28f, 0f);   // 고개를 돌리고 콧방귀
            else if (inhale) body.localRotation *= Quaternion.Euler(-20f * windup, 0f, 0f);
            else if (blow) body.localRotation *= Quaternion.Euler(9f, 0f, 0f);
            else if (pitch) body.localRotation *= Quaternion.Euler(-14f * windup, 26f * windup, 0f);
            float breath = boss.Fighting ? 1f + Mathf.Sin(t * (5f + phase * 4f)) * (0.012f + phase * 0.012f) : 1f, fluff = boss.Fighting ? 1.07f : 1f;
            body.localScale = new Vector3(fluff * (1f + _squash * 0.14f), fluff * breath * (beaten ? 0.86f : 1f) * (1f - _squash * 0.14f), fluff * (1f + _squash * 0.1f));
        }
    }
}
