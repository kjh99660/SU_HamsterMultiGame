using UnityEngine;

namespace Assets.Scripts
{
    // 곡식창고의 모습(SYS-14): 벽과 지붕, 빠루로 딸 때 들썩이는 두 짝 문, 자루, 문 앞 말뚝. 판을 읽기만 한다. WorkView가 만든다.
    // 받은 모델이 없어 임시 모양이다(P-200). 자리와 크기는 WorkMap에서 읽는다. 해바라기씨는 LootModel이 만든다.
    public sealed class BarnView
    {
        private const int _sparkCount = 10;
        private const float _sparkSeconds = 1.1f;

        private readonly Transform _root;
        private readonly Transform[] _doors = new Transform[2];      // 원점이 경첩이다. 왼쪽, 오른쪽
        private readonly Transform[] _sparks = new Transform[_sparkCount];
        private readonly BoxCollider _block;                         // 닫힌 문
        private readonly Material _red, _wood, _white, _dark, _steel;
        private float _open, _since, _spark = _sparkSeconds;

        public BarnView(Transform layout, GoodsModel paint)
        {
            _red = paint.Paint(new Color32(186, 72, 54, 255));
            _wood = paint.Paint(new Color32(168, 118, 70, 255));
            _white = paint.Paint(new Color32(250, 244, 228, 255));
            _dark = paint.Paint(new Color32(92, 66, 50, 255));
            _steel = paint.Paint(new Color32(178, 188, 194, 255));
            _root = new GameObject("Barn").transform;
            _root.SetParent(layout, false);
            foreach (var wall in WorkMap.BarnWalls)
            {
                Part(wall.center, wall.size, _red);
                Solid(wall);
            }
            Trim(paint);
            Roof();
            Inside(paint);
            foreach (var post in WorkMap.BarnPosts)
            {
                GoodsModel.Part(_root, PrimitiveType.Cylinder, post.center, new Vector3(post.size.x, post.size.y * 0.5f, post.size.z), Vector3.zero, paint.Paint(new Color32(248, 200, 76, 255)));
                GoodsModel.Part(_root, PrimitiveType.Cylinder, post.center + Vector3.up * 0.2f, new Vector3(post.size.x + 0.01f, 0.08f, post.size.z + 0.01f), Vector3.zero, _dark);
                Solid(post);
            }
            _block = Solid(WorkMap.BarnDoor);
            for (int i = 0; i < 2; i++) _doors[i] = Door(i == 0 ? 1f : -1f);
            var gold = paint.Paint(new Color32(255, 226, 96, 255));
            for (int i = 0; i < _sparkCount; i++) _sparks[i] = GoodsModel.Part(_root, PrimitiveType.Sphere, WorkMap.BarnDoor.center, Vector3.zero, Vector3.zero, gold);
        }

        // 모서리와 문틀의 흰 띠, 문 위의 해바라기 간판
        private void Trim(GoodsModel paint)
        {
            foreach (float x in new[] { WorkMap.BarnLeft, WorkMap.BarnRight })
                foreach (float z in new[] { WorkMap.BarnBottom, WorkMap.BarnTop }) Part(new Vector3(x, WorkMap.BarnHigh * 0.5f, z), new Vector3(0.14f, WorkMap.BarnHigh, 0.14f), _white);
            float front = WorkMap.BarnTop + 0.02f, middle = WorkMap.BarnDoor.center.x;
            foreach (float x in new[] { WorkMap.BarnDoorA - 0.06f, WorkMap.BarnDoorB + 0.06f }) Part(new Vector3(x, WorkMap.BarnDoorHigh * 0.5f, front), new Vector3(0.12f, WorkMap.BarnDoorHigh, 0.08f), _white);
            Part(new Vector3(middle, WorkMap.BarnDoorHigh + 0.06f, front), new Vector3(WorkMap.BarnDoor.size.x + 0.24f, 0.12f, 0.08f), _white);
            var sign = new Vector3(middle, WorkMap.BarnHigh + 0.15f, front + 0.02f);
            var petal = paint.Paint(new Color32(252, 200, 44, 255));
            for (int i = 0; i < 10; i++) GoodsModel.Part(_root, PrimitiveType.Sphere, sign + Quaternion.Euler(0f, 0f, i * 36f) * Vector3.up * 0.32f, new Vector3(0.18f, 0.32f, 0.06f), new Vector3(0f, 0f, i * 36f), petal);
            GoodsModel.Part(_root, PrimitiveType.Sphere, sign + Vector3.forward * 0.02f, new Vector3(0.42f, 0.42f, 0.1f), Vector3.zero, _dark);
        }

        // 두 쪽 지붕과 앞뒤의 세모 벽. 계단처럼 쌓은 토막으로 채운다
        private void Roof()
        {
            const float rise = 1.3f, over = 0.3f;
            float middle = (WorkMap.BarnLeft + WorkMap.BarnRight) * 0.5f, half = (WorkMap.BarnRight - WorkMap.BarnLeft) * 0.5f, low = WorkMap.BarnHigh + 0.2f;
            float deep = WorkMap.BarnTop - WorkMap.BarnBottom, z = (WorkMap.BarnTop + WorkMap.BarnBottom) * 0.5f, angle = Mathf.Atan2(rise, half) * Mathf.Rad2Deg, length = Mathf.Sqrt(rise * rise + half * half) + over;
            foreach (float s in new[] { -1f, 1f })
            {
                var at = new Vector3(middle + s * (half + over * 0.9f) * 0.5f, low + rise * 0.5f - 0.02f, z);
                GoodsModel.Part(_root, PrimitiveType.Cube, at, new Vector3(length, 0.12f, deep + over * 2f), new Vector3(0f, 0f, -s * angle), _dark);
            }
            const int steps = 6;
            for (int i = 0; i < steps; i++)
            {
                float wide = 2f * half * (1f - (i + 1f) / steps), y = low + rise * (i + 0.5f) / steps;
                if (wide <= 0f) continue;
                Part(new Vector3(middle, y, z), new Vector3(wide, rise / steps + 0.01f, deep), _red);
            }
        }

        private void Inside(GoodsModel paint)
        {
            float x = (WorkMap.BarnLeft + WorkMap.BarnRight) * 0.5f, z = (WorkMap.BarnTop + WorkMap.BarnBottom) * 0.5f;
            Part(new Vector3(x, 0.01f, z), new Vector3(WorkMap.BarnRight - WorkMap.BarnLeft - 0.1f, 0.03f, WorkMap.BarnTop - WorkMap.BarnBottom - 0.1f), paint.Paint(new Color32(222, 190, 120, 255)));
            // 해바라기씨가 놓이는 자루. 눕혀 쌓아 윗면이 평평하다
            var sacks = WorkMap.BarnSacks;
            var cloth = paint.Paint(new Color32(204, 170, 116, 255));
            var fold = paint.Paint(new Color32(180, 146, 96, 255));
            const int count = 6;
            float wide = sacks.size.x / count;
            for (int i = 0; i < count; i++)
            {
                float at = sacks.min.x + (i + 0.5f) * wide;
                foreach (float y in new[] { 0.125f, 0.375f }) Part(new Vector3(at, y, sacks.center.z), new Vector3(wide - 0.03f, 0.24f, sacks.size.z), i % 2 == (y > 0.2f ? 0 : 1) ? cloth : fold);
            }
            Solid(sacks);
            // 옆벽에 기대 세운 자루. 구석이라 다니는 길을 막지 않는다
            foreach (float s in new[] { -1f, 1f })
            {
                var sack = new GameObject("Sack").transform;
                sack.SetParent(_root, false);
                sack.localPosition = new Vector3(x + s * 2.4f, 1f, sacks.center.z);
                sack.localRotation = Quaternion.Euler(0f, 180f, 0f);
                SackModel.Build(sack, paint, 1f);
            }
        }

        // 문 한 짝. side: 경첩에서 문이 뻗는 쪽(x)
        private Transform Door(float side)
        {
            var area = WorkMap.BarnDoor;
            float wide = area.size.x * 0.5f - 0.02f, high = area.size.y - 0.04f;
            var hinge = new GameObject("Barn door").transform;
            hinge.SetParent(_root, false);
            hinge.localPosition = new Vector3(side > 0f ? area.min.x : area.max.x, 0f, area.max.z - 0.08f);
            var middle = new Vector3(side * wide * 0.5f, high * 0.5f + 0.02f, 0f);
            GoodsModel.Part(hinge, PrimitiveType.Cube, middle, new Vector3(wide, high, 0.1f), Vector3.zero, _wood);
            foreach (float z in new[] { -0.06f, 0.06f })
            {
                foreach (float y in new[] { 0.25f, high - 0.2f }) GoodsModel.Part(hinge, PrimitiveType.Cube, new Vector3(middle.x, y, z), new Vector3(wide, 0.16f, 0.04f), Vector3.zero, _white);
                GoodsModel.Part(hinge, PrimitiveType.Cube, new Vector3(middle.x, middle.y, z), new Vector3(0.12f, high * 0.9f, 0.03f), new Vector3(0f, 0f, side * 19f), _white);
            }
            GoodsModel.Part(hinge, PrimitiveType.Cube, new Vector3(side * (wide - 0.1f), 1f, 0.1f), new Vector3(0.06f, 0.3f, 0.06f), Vector3.zero, _steel);
            return hinge;
        }

        public void Draw(GameSession session, GameSim sim)
        {
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.BarnOpened) _spark = 0f;
            bool open = sim.State.BarnOpen;
            if (_block.enabled == open) _block.enabled = !open;
            float pry = 0f;
            foreach (var p in sim.State.Players) if (p.Present && p.PryLocker == BarnSystem.Door) pry = Mathf.Max(pry, Mathf.Clamp01(p.PryHold / sim.Tuning.BarnPrySeconds));
            _open = Mathf.MoveTowards(_open, open ? 1f : 0f, Time.deltaTime / (open ? 0.3f : 0.6f));
            _since = open ? _since + Time.deltaTime : 0f;
            // 사물함보다 무거워서 천천히 크게 들썩이고, 열리면 묵직하게 흔들리다 선다.
            float angle = 112f * Mathf.SmoothStep(0f, 1f, _open) + (open ? Mathf.Exp(-_since * 2.6f) * Mathf.Sin(_since * 9f) * 12f : 0f);
            if (pry > 0f) angle += 1f + 6f * pry + Mathf.Sin(Time.time * 24f) * (0.8f + 2f * pry);
            for (int i = 0; i < 2; i++) _doors[i].localRotation = Quaternion.Euler(0f, i == 0 ? -angle : angle, 0f);
            Sparkle();
        }

        // 문이 열릴 때의 반짝임
        private void Sparkle()
        {
            if (_spark >= _sparkSeconds) return;
            _spark = Mathf.Min(_sparkSeconds, _spark + Time.deltaTime);
            float k = _spark / _sparkSeconds;
            for (int i = 0; i < _sparkCount; i++)
            {
                float a = i * 360f / _sparkCount;
                var way = Quaternion.Euler(0f, 0f, a) * Vector3.up;
                _sparks[i].localPosition = WorkMap.BarnDoor.center + Vector3.forward * (0.3f + 0.4f * k) + way * (0.3f + (1f + i % 3 * 0.3f) * Mathf.Sqrt(k));
                _sparks[i].localScale = Vector3.one * (0.13f * Mathf.Sin(k * Mathf.PI));
            }
        }

        private BoxCollider Solid(Bounds area)
        {
            var solid = new GameObject("Solid").AddComponent<BoxCollider>();
            solid.transform.SetParent(_root, false);
            solid.transform.localPosition = area.center;
            solid.size = area.size;
            return solid;
        }

        private void Part(Vector3 at, Vector3 size, Material material) => GoodsModel.Part(_root, PrimitiveType.Cube, at, size, Vector3.zero, material);
    }
}
