using UnityEngine;

namespace Assets.Scripts
{
    // 사물함 12칸의 모습: 빠루로 딸 때 덜컹거리는 문, 뜯겨 열린 문, 주인이 열어 보는 문, 안쪽. 판을 읽기만 한다. WorkView가 만든다.
    // 씬의 사물함은 속이 꽉 찬 상자라서 몸통을 감추고 속이 빈 칸으로 바꿔 그린다. 부딪히는 판정은 그대로 쓴다.
    public sealed class LockerView
    {
        private readonly Transform[] _doors = new Transform[WorkMap.LockerCount];   // 원점이 경첩이다
        private readonly Transform[] _tags = new Transform[WorkMap.LockerCount];
        private readonly UnityEngine.UI.Text[] _names = new UnityEngine.UI.Text[WorkMap.LockerCount];
        private readonly float[] _open = new float[WorkMap.LockerCount];
        private readonly float[] _since = new float[WorkMap.LockerCount];           // 문이 뜯긴 뒤 지난 초
        private readonly float[] _ajar = new float[WorkMap.LockerCount];            // 주인이 열어 본 정도

        public LockerView(Transform layout, GoodsModel paint)
        {
            var group = layout.Find("Lockers (Temp)");
            if (group == null) return;
            for (int i = 0; i < _doors.Length; i++)
            {
                var one = group.Find("Locker " + (i + 1));
                var body = one != null ? one.Find("Body") : null;
                var door = one != null ? one.Find("Door") : null;
                if (body == null || door == null) continue;
                var hinge = new GameObject("Hinge").transform;
                hinge.SetParent(one, false);
                hinge.localPosition = new Vector3(-0.36f, 0f, -0.3f);
                door.SetParent(hinge, true);
                var handle = one.Find("Handle");
                if (handle != null) handle.SetParent(hinge, true);
                _doors[i] = hinge;
                Tag(i, hinge, paint);
                var shell = body.GetComponent<MeshRenderer>();
                Hollow(one, shell.sharedMaterial, paint, i);
                shell.enabled = false;
            }
        }

        // 문에 붙은 이름표(P-270)
        private void Tag(int index, Transform hinge, GoodsModel paint)
        {
            var root = new GameObject("Name").transform;
            root.SetParent(hinge, false);
            root.localPosition = new Vector3(-0.045f, 1.12f, 0.3f);
            GoodsModel.Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.012f, 0.17f, 0.42f), Vector3.zero, paint.Paint(new Color32(252, 246, 230, 255)));
            var canvas = new GameObject("Letters", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.SetParent(root, false);
            rect.localPosition = new Vector3(-0.009f, 0f, 0f);
            rect.localRotation = Quaternion.Euler(0f, 90f, 0f);
            rect.sizeDelta = new Vector2(210f, 85f);
            rect.localScale = Vector3.one * 0.002f;
            _names[index] = UiKit.Write(UiKit.Fill(rect, "Name"), "", 52, UiKit.Ink, TextAnchor.MiddleCenter);
            _tags[index] = root;
            root.gameObject.SetActive(false);
        }

        private void Label(int index, string name)
        {
            if (_tags[index] == null || _names[index].text == name) return;
            _names[index].text = name;
            _tags[index].gameObject.SetActive(name.Length > 0);
        }

        private static void Hollow(Transform one, Material steel, GoodsModel paint, int index)
        {
            var root = new GameObject("Inside").transform;
            root.SetParent(one, false);
            var dark = paint.Paint(new Color32(74, 88, 104, 255));
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0.33f, 0.75f, 0f), new Vector3(0.04f, 1.5f, 0.68f), Vector3.zero, steel);
            foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, 0.75f, s * 0.325f), new Vector3(0.7f, 1.5f, 0.03f), Vector3.zero, steel);
            foreach (float y in new[] { 0.03f, 1.485f }) GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0f, y, 0f), new Vector3(0.7f, y < 1f ? 0.06f : 0.03f, 0.68f), Vector3.zero, steel);
            GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0.3f, 0.77f, 0f), new Vector3(0.02f, 1.4f, 0.62f), Vector3.zero, dark);
            foreach (float y in new[] { 0.64f, 1.2f }) GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(0.02f, y, 0f), new Vector3(0.6f, 0.03f, 0.62f), Vector3.zero, dark);
            // 비어 있는 칸도 심심하지 않게 주인의 물건을 하나씩 둔다. 집을 수 없는 것이라 위 칸과 바닥에만 있다.
            var hanger = paint.Paint(new Color32(204, 210, 214, 255));
            switch (index % 4)
            {
                case 0:   // 개어 둔 조끼
                    GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(-0.02f, 1.25f, 0f), new Vector3(0.34f, 0.06f, 0.4f), Vector3.zero, paint.Paint(new Color32(198, 224, 96, 255)));
                    GoodsModel.Part(root, PrimitiveType.Cube, new Vector3(-0.02f, 1.283f, 0f), new Vector3(0.05f, 0.01f, 0.41f), Vector3.zero, hanger);
                    break;
                case 1:   // 해바라기씨 봉지
                    GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.3f, 0.1f), new Vector3(0.2f, 0.2f, 0.22f), Vector3.zero, paint.Paint(new Color32(236, 190, 70, 255)));
                    for (int k = 0; k < 5; k++) GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(-0.14f + k * 0.035f, 1.225f, -0.12f + k % 3 * 0.05f), new Vector3(0.05f, 0.02f, 0.028f), new Vector3(0f, k * 67f, 0f), paint.Paint(new Color32(64, 58, 56, 255)));
                    break;
                case 2:   // 벗어 둔 보호모
                    GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(0f, 1.25f, 0f), new Vector3(0.34f, 0.26f, 0.34f), Vector3.zero, paint.Paint(new Color32(250, 206, 48, 255)));
                    break;
                default:  // 바닥의 장화
                    foreach (float s in new[] { -1f, 1f })
                    {
                        GoodsModel.Part(root, PrimitiveType.Capsule, new Vector3(0.04f, 0.2f, s * 0.1f), new Vector3(0.13f, 0.14f, 0.13f), Vector3.zero, paint.Paint(new Color32(58, 74, 96, 255)));
                        GoodsModel.Part(root, PrimitiveType.Sphere, new Vector3(-0.06f, 0.1f, s * 0.1f), new Vector3(0.24f, 0.11f, 0.14f), Vector3.zero, paint.Paint(new Color32(58, 74, 96, 255)));
                    }
                    break;
            }
        }

        public void Draw(GameSim sim)
        {
            for (int i = 0; i < _doors.Length && i < sim.State.Lockers.Count; i++)
            {
                if (_doors[i] == null) continue;
                var owner = sim.Staff.Owner(i);
                Label(i, owner != null && StaffSystem.Hired(owner) ? StaffSystem.NameOf(owner) : "");
                bool open = sim.State.Lockers[i].Open || owner == null;   // 주인이 없으면 빈 채로 열려 있다(P-270)
                float pry = 0f;
                foreach (var p in sim.State.Players) if (p.Present && p.PryLocker == i) pry = Mathf.Max(pry, Mathf.Clamp01(p.PryHold / sim.Tuning.PrySeconds));
                _open[i] = Mathf.MoveTowards(_open[i], open ? 1f : 0f, Time.deltaTime / (open ? 0.16f : 0.4f));
                _since[i] = open ? _since[i] + Time.deltaTime : 0f;
                float angle = 118f * _open[i] + (open ? Mathf.Exp(-_since[i] * 3.5f) * Mathf.Sin(_since[i] * 17f) * 16f : 0f);   // 벌컥 열려 흔들린다
                _ajar[i] = Mathf.MoveTowards(_ajar[i], sim.Workers.Checking(i) ? 1f : 0f, Time.deltaTime / 0.35f);
                angle = Mathf.Max(angle, 100f * Mathf.SmoothStep(0f, 1f, _ajar[i]));
                if (pry > 0f) angle += 2f + 9f * pry + Mathf.Sin(Time.time * 46f) * (1f + 2f * pry);
                _doors[i].localRotation = Quaternion.Euler(0f, -angle, 0f);
            }
        }
    }
}
