using UnityEngine;

namespace Assets.Scripts
{
    // 식당 방(SYS-13 §4): 벽과 문, 배식대와 주방, 벽에 붙은 긴 식탁과 방석, 벽 장식. 받은 모델이 없어 임시 모양이다(P-200).
    // 자리는 WorkMap에서 읽는다. 실행할 때 만들어 씬을 다시 만들지 않아도 된다.
    public sealed class CafeModel
    {
        private const float _high = 4f, _tile = 1.3f;   // 벽의 높이, 타일을 붙인 높이

        public readonly Transform Root;
        public readonly BoxCollider Gate;                // 싸우는 동안 안에서 나가는 문을 막는다
        public readonly Transform Bars;                  // 막힌 문을 보여 주는 줄
        public readonly Transform[] Pots = new Transform[3];

        private readonly Material _cream, _mint, _line, _steel, _dark, _wood, _red, _yellow, _white;

        public CafeModel(Transform layout, GoodsModel paint)
        {
            _cream = paint.Paint(new Color32(244, 232, 206, 255));
            _mint = paint.Paint(new Color32(142, 200, 184, 255));
            _line = paint.Paint(new Color32(228, 240, 234, 255));
            _steel = paint.Paint(new Color32(178, 188, 194, 255));
            _dark = paint.Paint(new Color32(62, 66, 72, 255));
            _wood = paint.Paint(new Color32(204, 154, 96, 255));
            _red = paint.Paint(new Color32(222, 84, 66, 255));
            _yellow = paint.Paint(new Color32(248, 200, 76, 255));
            _white = paint.Paint(new Color32(250, 247, 238, 255));
            Root = new GameObject("Cafeteria").transform;
            Root.SetParent(layout, false);
            Walls();
            Floor();
            Counter();
            Kitchen(paint);
            Tables();
            Deco(paint);

            var door = WorkMap.CafeDoor;
            Gate = new GameObject("Gate").AddComponent<BoxCollider>();
            Gate.transform.SetParent(Root, false);
            Gate.transform.localPosition = new Vector3(door.center.x, 1.5f, door.max.z - 0.05f);
            Gate.size = new Vector3(door.size.x, 3f, 0.1f);
            Gate.enabled = false;
            Bars = new GameObject("Bars").transform;
            Bars.SetParent(Root, false);
            for (int i = 0; i < 4; i++) GoodsModel.Part(Bars, PrimitiveType.Cube, new Vector3(door.center.x, 0.35f + i * 0.5f, door.center.z), new Vector3(door.size.x, 0.1f, 0.05f), new Vector3(0f, 0f, i % 2 == 0 ? 7f : -7f), i % 2 == 0 ? _red : _yellow);
            Bars.gameObject.SetActive(false);
        }

        // 막는 벽 하나. 아래는 민트 타일, 위는 크림색이다.
        private void Wall(float x0, float z0, float x1, float z1, float bottom)
        {
            Vector3 at = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), size = new Vector3(x1 - x0, 0f, z1 - z0);
            var go = new GameObject("Wall");
            go.transform.SetParent(Root, false);
            go.transform.localPosition = at + Vector3.up * (bottom + _high) * 0.5f;
            go.AddComponent<BoxCollider>().size = size + Vector3.up * (_high - bottom);
            Part(at + Vector3.up * (Mathf.Max(bottom, _tile) + _high) * 0.5f, size + Vector3.up * (_high - Mathf.Max(bottom, _tile)), _cream);
            if (bottom >= _tile) return;
            Part(at + Vector3.up * _tile * 0.5f, size + Vector3.up * _tile, _mint);
            bool along = size.x > size.z;
            var trim = along ? new Vector3(size.x, 0.06f, size.z + 0.04f) : new Vector3(size.x + 0.04f, 0.06f, size.z);
            Part(at + Vector3.up * _tile, trim, _wood);
            // 타일의 줄눈
            var line = along ? new Vector3(size.x, 0.018f, size.z + 0.012f) : new Vector3(size.x + 0.012f, 0.018f, size.z);
            for (int i = 1; i < 4; i++) Part(at + Vector3.up * (i * _tile / 4f), line, _line);
            float length = along ? size.x : size.z;
            int count = Mathf.FloorToInt(length / 0.5f);
            for (int i = 1; i < count; i++)
            {
                float off = -length * 0.5f + i * length / count;
                Part(at + (along ? new Vector3(off, 0f, 0f) : new Vector3(0f, 0f, off)) + Vector3.up * _tile * 0.5f, along ? new Vector3(0.018f, _tile, size.z + 0.012f) : new Vector3(size.x + 0.012f, _tile, 0.018f), _line);
            }
        }

        private void Walls()
        {
            const float thick = 0.25f, left = WorkMap.CafeLeft, top = WorkMap.CafeTop;
            Wall(left - thick, -15f, left, top + thick, 0f);
            Wall(left, top, WorkMap.CafeDoorA, top + thick, 0f);
            Wall(WorkMap.CafeDoorB, top, 20f, top + thick, 0f);
            Wall(WorkMap.CafeDoorA, top, WorkMap.CafeDoorB, top + thick, 2.3f);
            foreach (float x in new[] { WorkMap.CafeDoorA + 0.04f, WorkMap.CafeDoorB - 0.04f }) Part(new Vector3(x, 1.15f, top + thick * 0.5f), new Vector3(0.08f, 2.3f, thick + 0.1f), _wood);
            Part(new Vector3(8.6f, 2.33f, top + thick * 0.5f), new Vector3(1.32f, 0.1f, thick + 0.1f), _wood);
            // 문 위의 줄무늬 차양과 밥그릇 간판
            for (int i = 0; i < 8; i++) Part(new Vector3(7.725f + i * 0.25f, 2.62f, top + thick + 0.24f), new Vector3(0.25f, 0.04f, 0.56f), i % 2 == 0 ? _red : _white, new Vector3(28f, 0f, 0f));
            var sign = new Vector3(8.6f, 3.3f, top + thick + 0.04f);
            Part(sign, new Vector3(1.9f, 0.86f, 0.06f), _wood);
            Part(sign + Vector3.forward * 0.02f, new Vector3(1.78f, 0.74f, 0.06f), _yellow);
            GoodsModel.Part(Root, PrimitiveType.Sphere, sign + new Vector3(0f, 0.1f, 0.05f), new Vector3(0.52f, 0.4f, 0.06f), Vector3.zero, _white);
            GoodsModel.Part(Root, PrimitiveType.Sphere, sign + new Vector3(0f, -0.09f, 0.07f), new Vector3(0.62f, 0.36f, 0.06f), Vector3.zero, _red);
            foreach (float s in new[] { -1f, 1f }) Part(sign + new Vector3(0.52f * s, 0f, 0.06f), new Vector3(0.05f, 0.56f, 0.03f), _dark, new Vector3(0f, 0f, s * -12f));
        }

        // 바둑판 바닥
        private void Floor()
        {
            const float left = WorkMap.CafeLeft, wide = 20f - left, deep = 15f + WorkMap.CafeTop;
            Part(new Vector3(left + wide * 0.5f, 0.008f, -15f + deep * 0.5f), new Vector3(wide, 0.012f, deep), _white);
            const int columns = 14, rows = 12;
            for (int x = 0; x < columns; x++)
                for (int z = 0; z < rows; z++)
                    if ((x + z) % 2 == 0) Part(new Vector3(left + (x + 0.5f) * wide / columns, 0.012f, -15f + (z + 0.5f) * deep / rows), new Vector3(wide / columns, 0.012f, deep / rows), _mint);
            Part(new Vector3(8.6f, 0.015f, WorkMap.CafeTop - 0.65f), new Vector3(1.3f, 0.02f, 0.8f), _red);   // 매트
        }

        private void Counter()
        {
            const float back = WorkMap.CounterBack, front = WorkMap.CounterFront, middle = (back + front) * 0.5f, deep = front - back, top = WorkMap.CounterTop;
            Part(new Vector3(12.5f, top * 0.5f, middle), new Vector3(10f, top, deep), _steel);
            Part(new Vector3(12.5f, top, middle + 0.03f), new Vector3(10f, 0.06f, deep + 0.1f), _white);
            for (int i = 0; i < 10; i++) Part(new Vector3(8f + i, 0.4f, front + 0.01f), new Vector3(0.86f, 0.56f, 0.03f), i % 2 == 0 ? _red : _yellow);
            Part(new Vector3(12.5f, 0.07f, front + 0.012f), new Vector3(10f, 0.14f, 0.03f), _dark);
            // 양 끝을 막는 찬장
            foreach (var end in new[] { new Vector2(WorkMap.CafeLeft, 7.5f), new Vector2(17.5f, 20f) })
            {
                float x = (end.x + end.y) * 0.5f, wide = end.y - end.x;
                Part(new Vector3(x, 1.2f, middle), new Vector3(wide, 2.4f, deep), _wood);
                Part(new Vector3(x, 2.43f, middle), new Vector3(wide, 0.06f, deep + 0.12f), _dark);
                for (int i = 0; i < 2; i++)
                    foreach (float y in new[] { 0.62f, 1.76f })
                    {
                        float at = end.x + wide * (0.25f + i * 0.5f);
                        Part(new Vector3(at, y, front + 0.012f), new Vector3(wide * 0.44f, 1.02f, 0.03f), _cream);
                        Part(new Vector3(at + (i == 0 ? 1f : -1f) * wide * 0.16f, y, front + 0.035f), new Vector3(0.04f, 0.18f, 0.03f), _dark);
                    }
            }
            // 배식대 위: 보온통, 수저통, 유리 덮개의 기둥
            for (int i = 0; i < 4; i++)
            {
                float x = 9.2f + i * 0.62f;
                Part(new Vector3(x, top + 0.05f, middle - 0.05f), new Vector3(0.56f, 0.06f, 0.42f), _dark);
                for (int k = 0; k < 6; k++) GoodsModel.Part(Root, PrimitiveType.Sphere, new Vector3(x - 0.17f + k % 3 * 0.17f, top + 0.09f, middle - 0.15f + k / 3 * 0.18f), new Vector3(0.2f, 0.1f, 0.2f), new Vector3(0f, k * 40f, 0f), i == 0 ? _white : i == 1 ? _red : i == 2 ? _yellow : _mint);
            }
            foreach (float x in new[] { 8.8f, 11.4f, 14f, 17f }) Part(new Vector3(x, top + 0.6f, back + 0.1f), new Vector3(0.05f, 1.2f, 0.05f), _steel);
            Part(new Vector3(12.9f, top + 1.2f, back + 0.16f), new Vector3(8.4f, 0.05f, 0.34f), _steel);
            foreach (float x in new[] { 16.1f, 16.5f })
            {
                GoodsModel.Part(Root, PrimitiveType.Cylinder, new Vector3(x, top + 0.13f, middle), new Vector3(0.2f, 0.12f, 0.2f), Vector3.zero, _steel);
                for (int k = 0; k < 6; k++) GoodsModel.Part(Root, PrimitiveType.Cylinder, new Vector3(x + Mathf.Sin(k * 1.05f) * 0.06f, top + 0.27f, middle + Mathf.Cos(k * 1.05f) * 0.06f), new Vector3(0.018f, 0.12f, 0.018f), new Vector3(Mathf.Cos(k * 1.05f) * 14f, 0f, -Mathf.Sin(k * 1.05f) * 14f), x < 16.3f ? _white : _wood);
            }
            // 플레이어는 넘어가지 못한다(LV-01). 아주머니의 손과 던진 것은 넘나든다.
            var solid = new GameObject("Counter").AddComponent<BoxCollider>();
            solid.gameObject.layer = 2;
            solid.transform.SetParent(Root, false);
            solid.transform.localPosition = new Vector3((WorkMap.CafeLeft + 20f) * 0.5f, 1.25f, middle);
            solid.size = new Vector3(20f - WorkMap.CafeLeft, 2.5f, deep);
        }

        private void Kitchen(GoodsModel paint)
        {
            const float z = -14.6f;
            Part(new Vector3(12.5f, 0.32f, z), new Vector3(9f, 0.64f, 0.7f), _steel);
            Part(new Vector3(12.5f, 0.66f, z), new Vector3(9.1f, 0.05f, 0.76f), _dark);
            for (int i = 0; i < Pots.Length; i++)   // 큰 솥. 김은 CafeView가 낸다
            {
                float x = 10.2f + i * 1.5f;
                var pot = new GameObject("Pot").transform;
                pot.SetParent(Root, false);
                pot.localPosition = new Vector3(x, 0.69f, z);
                GoodsModel.Part(pot, PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.74f, 0.22f, 0.62f), Vector3.zero, i == 1 ? _dark : _steel);
                GoodsModel.Part(pot, PrimitiveType.Cylinder, new Vector3(0f, 0.43f, 0f), new Vector3(0.66f, 0.02f, 0.54f), Vector3.zero, i == 0 ? _white : i == 1 ? paint.Paint(new Color32(206, 128, 56, 255)) : _red);
                foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(pot, PrimitiveType.Cube, new Vector3(s * 0.41f, 0.32f, 0f), new Vector3(0.12f, 0.05f, 0.2f), Vector3.zero, _dark);
                GoodsModel.Part(Root, PrimitiveType.Cylinder, new Vector3(x, 0.4f, z + 0.36f), new Vector3(0.1f, 0.02f, 0.1f), new Vector3(90f, 0f, 0f), _red);
                Pots[i] = pot;
            }
            // 환풍기, 걸어 둔 국자와 냄비, 접시 선반
            Part(new Vector3(11.7f, 2.65f, -14.62f), new Vector3(4.8f, 0.5f, 0.74f), _steel);
            Part(new Vector3(11.7f, 2.38f, -14.62f), new Vector3(5f, 0.08f, 0.76f), _dark);
            Part(new Vector3(11.7f, 1.85f, -14.96f), new Vector3(4.4f, 0.05f, 0.05f), _dark);
            for (int i = 0; i < 6; i++)
            {
                var tool = LadyModel.Ladle(Root, _steel, _wood);
                tool.localPosition = new Vector3(9.8f + i * 0.5f, 1.86f, -14.9f);
                tool.localRotation = Quaternion.Euler(180f, 0f, i % 2 * 6f - 3f);
            }
            for (int i = 0; i < 2; i++) GoodsModel.Part(Root, PrimitiveType.Cylinder, new Vector3(13f + i * 0.6f, 1.6f, -14.93f), new Vector3(0.46f - i * 0.08f, 0.04f, 0.46f - i * 0.08f), new Vector3(90f, 0f, 0f), _dark);
            for (int row = 0; row < 2; row++)
            {
                Part(new Vector3(16.2f, 1.5f + row * 0.6f, -14.8f), new Vector3(2.4f, 0.05f, 0.4f), _wood);
                for (int i = 0; i < 5; i++)
                    for (int k = 0; k < 3; k++) GoodsModel.Part(Root, PrimitiveType.Cylinder, new Vector3(15.3f + i * 0.45f, 1.55f + row * 0.6f + k * 0.05f, -14.8f), new Vector3(0.3f - k * 0.01f, 0.02f, 0.3f - k * 0.01f), Vector3.zero, (i + row) % 2 == 0 ? _white : _mint);
            }
            // 냉장고와 쌀자루
            Part(new Vector3(18.1f, 1f, -14.5f), new Vector3(1.3f, 2f, 0.9f), _white);
            Part(new Vector3(18.1f, 1f, -14.03f), new Vector3(0.03f, 1.9f, 0.03f), _dark);
            foreach (float s in new[] { -1f, 1f }) Part(new Vector3(18.1f + s * 0.12f, 1.1f, -14.02f), new Vector3(0.05f, 0.5f, 0.05f), _steel);
            for (int i = 0; i < 3; i++) GoodsModel.Part(Root, PrimitiveType.Capsule, new Vector3(6.7f + i % 2 * 0.65f, 0.3f + i / 2 * 0.42f, -14.5f), new Vector3(0.62f, 0.42f, 0.5f), new Vector3(0f, 0f, 90f), _cream);
        }

        private void Tables()
        {
            const float z0 = -11.6f, z1 = -4.2f, middle = (z0 + z1) * 0.5f, top = WorkMap.MealTop;
            foreach (var side in new[] { new Vector2(WorkMap.CafeLeft, WorkMap.TableLeft), new Vector2(WorkMap.TableRight, 20f) })
            {
                float x = (side.x + side.y) * 0.5f, wide = side.y - side.x;
                Part(new Vector3(x, top - 0.035f, middle), new Vector3(wide, 0.07f, z1 - z0), _wood);
                Part(new Vector3(side.x < 10f ? side.y - 0.01f : side.x + 0.01f, top - 0.05f, middle), new Vector3(0.05f, 0.1f, z1 - z0), _white);
                for (int i = 0; i < 6; i++) Part(new Vector3(side.x < 10f ? side.y - 0.12f : side.x + 0.12f, (top - 0.07f) * 0.5f, Mathf.Lerp(z0 + 0.08f, z1 - 0.08f, i / 5f)), new Vector3(0.08f, top - 0.07f, 0.08f), _dark);
                // 윗면에는 올라설 수 있다(P-245)
                var solid = new GameObject("Table").AddComponent<BoxCollider>();
                solid.transform.SetParent(Root, false);
                solid.transform.localPosition = new Vector3(x, top * 0.5f, middle);
                solid.size = new Vector3(wide, top, z1 - z0);
            }
            for (int i = 0; i < WorkMap.Seats; i++)   // 방석과 물컵
            {
                var seat = WorkMap.SeatSpot(i);
                GoodsModel.Part(Root, PrimitiveType.Cylinder, seat + Vector3.up * 0.03f, new Vector3(0.7f, 0.025f, 0.7f), Vector3.zero, i % 2 == 0 ? _red : _yellow);
                float wall = i < 5 ? -0.32f : 0.32f;
                GoodsModel.Part(Root, PrimitiveType.Cylinder, WorkMap.PlateSpot(i) + new Vector3(wall, 0.05f, 0.34f), new Vector3(0.1f, 0.07f, 0.1f), Vector3.zero, _steel);
            }
        }

        private void Deco(GoodsModel paint)
        {
            // 천장에서 내려온 등
            var glow = paint.Paint(new Color32(255, 240, 190, 255));
            foreach (float x in new[] { 9.5f, 13f, 16.5f })
                foreach (float z in new[] { -9.6f, -5.4f })
                {
                    Part(new Vector3(x, 3.75f, z), new Vector3(0.03f, 0.9f, 0.03f), _dark);
                    GoodsModel.Part(Root, PrimitiveType.Sphere, new Vector3(x, 3.26f, z), new Vector3(0.7f, 0.34f, 0.7f), Vector3.zero, _red);
                    GoodsModel.Part(Root, PrimitiveType.Sphere, new Vector3(x, 3.14f, z), new Vector3(0.3f, 0.24f, 0.3f), Vector3.zero, glow);
                }
            // 위쪽 벽의 오늘의 메뉴 그림판
            float wall = WorkMap.CafeTop - 0.04f;
            Part(new Vector3(13.4f, 2.25f, wall), new Vector3(3.4f, 1.3f, 0.06f), _wood);
            Part(new Vector3(13.4f, 2.25f, wall - 0.02f), new Vector3(3.24f, 1.14f, 0.06f), paint.Paint(new Color32(46, 84, 70, 255)));
            for (int i = 0; i < 4; i++)
            {
                var at = new Vector3(12.25f + i * 0.77f, 2.3f, wall - 0.07f);
                GoodsModel.Part(Root, PrimitiveType.Sphere, at, new Vector3(0.6f, 0.6f, 0.03f), Vector3.zero, _white);
                GoodsModel.Part(Root, PrimitiveType.Sphere, at + Vector3.back * 0.02f, new Vector3(0.4f, 0.4f, 0.05f), Vector3.zero, i == 0 ? _cream : i == 1 ? _red : i == 2 ? _yellow : _mint);
                Part(at + new Vector3(0f, -0.42f, 0f), new Vector3(0.42f, 0.05f, 0.03f), _white);
            }
            // 양쪽 벽의 해바라기 액자
            var brown = paint.Paint(new Color32(96, 62, 38, 255));
            for (int i = 0; i < 6; i++)
            {
                bool left = i < 3;
                float x = left ? WorkMap.CafeLeft + 0.03f : 19.97f, z = -10.4f + i % 3 * 2.6f, s = left ? 1f : -1f;
                Part(new Vector3(x, 2.1f, z), new Vector3(0.06f, 0.8f, 0.8f), _wood);
                Part(new Vector3(x + s * 0.015f, 2.1f, z), new Vector3(0.06f, 0.7f, 0.7f), _white);
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    GoodsModel.Part(Root, PrimitiveType.Sphere, new Vector3(x + s * 0.05f, 2.1f + Mathf.Cos(a) * 0.17f, z + Mathf.Sin(a) * 0.17f), new Vector3(0.04f, 0.15f, 0.15f), Vector3.zero, _yellow);
                }
                GoodsModel.Part(Root, PrimitiveType.Sphere, new Vector3(x + s * 0.06f, 2.1f, z), new Vector3(0.05f, 0.2f, 0.2f), Vector3.zero, brown);
            }
        }

        private void Part(Vector3 at, Vector3 size, Material material) => GoodsModel.Part(Root, PrimitiveType.Cube, at, size, Vector3.zero, material);
        private void Part(Vector3 at, Vector3 size, Material material, Vector3 turn) => GoodsModel.Part(Root, PrimitiveType.Cube, at, size, turn, material);
    }
}
