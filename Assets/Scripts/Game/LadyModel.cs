using UnityEngine;

namespace Assets.Scripts
{
    // 식당 아주머니의 임시 모습(P-200): 뽀글머리, 꽃무늬 옷, 분홍 앞치마, 고무장갑. 키는 햄스터의 1.3배다(DATA-04).
    // 뼈대는 HamsterModel을 그대로 쓴다. 모델이 오면 만드는 곳만 바꾼다.
    public sealed class LadyModel
    {
        public const float Scale = 1.3f;

        public readonly HamsterModel Hamster;

        private readonly Transform _hair, _stir;
        private readonly Transform[] _curls = new Transform[16], _cheeks = new Transform[2];
        private readonly Vector3[] _rest = new Vector3[16];
        private readonly GameObject _idle, _lid;
        private readonly GameObject[] _arms = new GameObject[4];   // LadyAttack의 순서
        private readonly Transform[] _tools = new Transform[4];
        private float _squash, _swing;

        // worker: 도우미로 일하는 모습. 국자를 젓지 않고 맨손이다
        public LadyModel(Transform parent, GoodsModel paint, bool worker = false)
        {
            var fur = new Color32(232, 190, 142, 255);
            Hamster = HamsterModel.Build(parent, paint, fur, null, null, special: true);
            Hamster.Root.name = "Cafeteria lady";
            Hamster.Root.localScale = Vector3.one * Scale;
            var body = Hamster.Body;
            var coat = paint.Paint(fur);
            var dress = paint.Paint(new Color32(98, 76, 150, 255));
            var pink = paint.Paint(new Color32(244, 134, 160, 255));
            var white = paint.Paint(new Color32(250, 246, 236, 255));
            var perm = paint.Paint(new Color32(74, 48, 44, 255));
            var red = paint.Paint(new Color32(232, 72, 62, 255));
            var steel = paint.Paint(new Color32(196, 204, 210, 255));
            var wood = paint.Paint(new Color32(202, 152, 92, 255));

            Ball(body, 0f, 0.36f, -0.01f, 0.73f, 0.6f, 0.67f, dress);
            Material[] flowers = { white, pink, paint.Paint(new Color32(250, 206, 84, 255)) };
            for (int i = 0; i < 12; i++)   // 꽃무늬
            {
                float a = (70f + i * 20f) * Mathf.Deg2Rad, y = 0.26f + i % 3 * 0.11f, r = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((y - 0.36f) / 0.3f, 2f)));
                Ball(body, Mathf.Sin(a) * 0.36f * r, y, Mathf.Cos(a) * 0.33f * r, 0.08f, 0.08f, 0.08f, flowers[i % 3]);
            }
            Ball(body, 0f, 0.34f, 0.12f, 0.58f, 0.54f, 0.5f, pink);                       // 앞치마
            GoodsModel.Part(body, PrimitiveType.Cube, new Vector3(0f, 0.27f, 0.365f), new Vector3(0.24f, 0.13f, 0.03f), new Vector3(-6f, 0f, 0f), white);   // 주머니
            Ball(body, 0f, 0.53f, 0.03f, 0.6f, 0.08f, 0.56f, white);                      // 끈
            foreach (float s in new[] { -1f, 1f })
            {
                _cheeks[s < 0f ? 0 : 1] = GoodsModel.Part(body, PrimitiveType.Sphere, new Vector3(s * 0.2f, 0.63f, 0.19f), Vector3.one * 0.1f, Vector3.zero, red);
                GoodsModel.Part(body, PrimitiveType.Cube, new Vector3(s * 0.13f, 0.84f, 0.285f), new Vector3(0.11f, 0.022f, 0.04f), new Vector3(0f, 0f, s * -10f), perm);
                Ball(body, s * 0.13f, 0.8f, 0.3f, 0.09f, 0.035f, 0.03f, paint.Paint(new Color32(120, 176, 214, 255)));   // 눈화장
                Ball(body, s * 0.27f, 0.83f, 0.04f, 0.05f, 0.05f, 0.05f, white);          // 진주 귀걸이
                GoodsModel.Part(Hamster.Root, PrimitiveType.Cube, new Vector3(s * 0.16f, 0.05f, 0.09f), new Vector3(0.2f, 0.1f, 0.28f), Vector3.zero, red);   // 고무신
            }
            Ball(body, 0f, 0.615f, 0.345f, 0.11f, 0.035f, 0.03f, red);                    // 입술

            _hair = Group(body, "Perm").transform;
            Ball(_hair, 0f, 0.92f, -0.04f, 0.54f, 0.32f, 0.5f, perm);
            for (int i = 0; i < _curls.Length; i++)
            {
                float a = i * 2.4f, y = 1f - i / (float)_curls.Length, r = Mathf.Sqrt(1f - y * y);
                _rest[i] = new Vector3(Mathf.Sin(a) * r * 0.29f, 0.93f + y * 0.16f, -0.05f + Mathf.Cos(a) * r * 0.25f);
                _curls[i] = GoodsModel.Part(_hair, PrimitiveType.Sphere, _rest[i], Vector3.one * 0.2f, Vector3.zero, perm);
            }

            _idle = Group(body, "Stirring");
            Arm(_idle.transform, 0.3f, 0.5f, 0.24f, 60f, pink);
            _stir = Ladle(_idle.transform, steel, wood);
            for (int i = 0; i < 4; i++)
            {
                _arms[i] = Group(body, ((LadyAttack)i).ToString());
                Arm(_arms[i].transform, 0.34f, 0.64f, 0.02f, -10f, pink);
            }
            _tools[0] = Group(_arms[0].transform, "Tray").transform;
            TrayModel.Build(_tools[0], paint, MealState.Empty);
            _tools[1] = Ladle(_arms[1].transform, steel, wood);
            _tools[2] = Paddle(_arms[2].transform, wood, white);
            _tools[3] = Group(_arms[3].transform, "Dish").transform;
            GoodsModel.Part(_tools[3], PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.06f, 0.42f), Vector3.zero, steel);
            for (int i = 0; i < 8; i++) Ball(_tools[3], Mathf.Sin(i * 2.4f) * 0.12f, 0.08f, Mathf.Cos(i * 2.4f) * 0.12f, 0.13f, 0.09f, 0.11f, i % 2 == 0 ? red : paint.Paint(new Color32(86, 158, 72, 255)));
            _lid = Group(body, "Cauldron lid");
            _lid.transform.localPosition = new Vector3(0f, 0.5f, 0.52f);
            _lid.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var iron = paint.Paint(new Color32(58, 60, 66, 255));
            GoodsModel.Part(_lid.transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.95f, 0.025f, 0.95f), Vector3.zero, iron);
            GoodsModel.Part(_lid.transform, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.8f, 0.16f, 0.8f), Vector3.zero, paint.Paint(new Color32(74, 78, 86, 255)));
            GoodsModel.Part(_lid.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0f), new Vector3(0.16f, 0.03f, 0.16f), Vector3.zero, wood);
            foreach (float s in new[] { -1f, 1f }) Ball(_lid.transform, s * 0.42f, -0.06f, 0f, 0.15f, 0.15f, 0.2f, pink);
            _lid.SetActive(false);
            foreach (var arm in _arms) arm.SetActive(false);
            if (!worker) return;
            _stir.gameObject.SetActive(false);
            foreach (var cheek in _cheeks) cheek.localScale = Vector3.one * 0.09f;
        }

        // 국자. 손잡이의 끝이 원점이고 y+로 뻗는다.
        public static Transform Ladle(Transform parent, Material steel, Material wood)
        {
            var t = Group(parent, "Ladle").transform;
            GoodsModel.Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(0.045f, 0.08f, 0.045f), Vector3.zero, wood);
            GoodsModel.Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.28f, 0f), new Vector3(0.028f, 0.18f, 0.028f), Vector3.zero, steel);
            Ball(t, 0f, 0.5f, 0.05f, 0.2f, 0.15f, 0.2f, steel);
            return t;
        }

        private static Transform Paddle(Transform parent, Material wood, Material rice)
        {
            var t = Group(parent, "Rice paddle").transform;
            GoodsModel.Part(t, PrimitiveType.Capsule, new Vector3(0f, 0.12f, 0f), new Vector3(0.05f, 0.16f, 0.05f), Vector3.zero, wood);
            Ball(t, 0f, 0.42f, 0f, 0.28f, 0.38f, 0.06f, wood);
            for (int i = 0; i < 7; i++) Ball(t, Mathf.Sin(i * 2.4f) * 0.08f, 0.44f + Mathf.Cos(i * 2.4f) * 0.11f, 0.03f, 0.07f, 0.05f, 0.05f, rice);
            return t;
        }

        private static void Arm(Transform parent, float x, float y, float z, float tilt, Material glove) =>
            GoodsModel.Part(parent, PrimitiveType.Capsule, new Vector3(x, y, z), new Vector3(0.14f, 0.18f, 0.14f), new Vector3(tilt, 0f, -18f), glove);

        private static GameObject Group(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void Ball(Transform parent, float x, float y, float z, float w, float h, float d, Material material) =>
            GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(w, h, d), Vector3.zero, material);

        private static void Set(GameObject part, bool on)
        {
            if (part.activeSelf != on) part.SetActive(on);
        }

        public void Flash() => _squash = 1f;
        public void Swing() => _swing = 1f;   // 공격이 나갔다. 팔을 앞으로 뻗는다

        // anger: 화난 정도 0~1. windup: 공격을 알리는 동작이 지난 정도 0~1
        public void Draw(SimLady lady, float anger, Vector3 position, Quaternion rotation, float windup)
        {
            bool winding = lady.Stage == LadyStage.Windup, guard = lady.Stage == LadyStage.Guard, serving = lady.Stage == LadyStage.Serving;
            _squash = Mathf.MoveTowards(_squash, 0f, Time.deltaTime * 6f);
            _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 4f);
            Hamster.Show(false, false, lady.Fighting || anger > 0.55f);
            Hamster.Move(position, rotation, false, false, false);
            float t = Time.time;
            foreach (var cheek in _cheeks) cheek.localScale = Vector3.one * Mathf.Lerp(0.09f, 0.27f, anger);
            for (int i = 0; i < _curls.Length; i++)   // 화날수록 머리가 뻗친다
            {
                var way = (_rest[i] - new Vector3(0f, 0.9f, -0.05f)).normalized;
                _curls[i].localPosition = _rest[i] + way * (anger * (0.05f + i % 3 * 0.07f + Mathf.Sin(t * 18f + i) * 0.012f));
                _curls[i].localScale = new Vector3(1f, 1f + anger * (0.3f + i % 2 * 0.5f), 1f) * (0.2f - anger * 0.03f);
                _curls[i].localRotation = Quaternion.FromToRotation(Vector3.up, way);
            }
            Set(_idle, serving);
            _stir.localPosition = new Vector3(0.34f + Mathf.Sin(t * 2.4f) * 0.06f, 0.52f, 0.42f + Mathf.Cos(t * 2.4f) * 0.06f);
            _stir.localRotation = Quaternion.Euler(165f, 0f, Mathf.Sin(t * 2.4f) * 8f);
            for (int i = 0; i < _arms.Length; i++)
            {
                bool on = winding && (int)lady.Attack == i;
                Set(_arms[i], on);
                if (!on) continue;
                float pull = Mathf.SmoothStep(0f, 1f, windup);
                _tools[i].localPosition = Vector3.Lerp(new Vector3(0.4f, 0.7f, 0.2f), new Vector3(0.44f, 0.86f, -0.18f), pull);
                _tools[i].localRotation = i == (int)LadyAttack.Tray ? Quaternion.Euler(70f, 0f, 20f + pull * 40f) : Quaternion.Euler(-35f * pull, 0f, -20f * pull);
            }
            Set(_lid, guard);
            var body = Hamster.Body;
            if (winding) body.localRotation *= Quaternion.Euler(-16f * windup, 30f * windup, 0f);
            else if (guard) body.localRotation *= Quaternion.Euler(10f, 0f, 0f);
            else if (_swing > 0f) body.localRotation *= Quaternion.Euler(20f * _swing, -35f * _swing, 0f);
            else if (serving && anger > 0.3f) body.localRotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(t * 30f) * 3f * anger);   // 부들부들
            float breath = lady.Fighting ? 1f + Mathf.Sin(t * 7f) * 0.02f : 1f;
            body.localScale = new Vector3(1f + _squash * 0.14f, breath * (1f - _squash * 0.14f), 1f + _squash * 0.1f);
        }
    }
}
