using UnityEngine;

namespace Assets.Scripts
{
    // 사물함 방: 벽과 문, 바닥, 긴 의자, 신발장, 빨래 바구니, 벽 장식. 받은 모델이 없어 임시 모양이다(P-200).
    // 자리는 WorkMap에서 읽는다. 실행할 때 씬의 칸막이를 지우고 만들어, 씬을 다시 만들지 않아도 된다. 사물함은 LockerView, 거울은 MirrorView가 맡는다.
    public sealed class LockerRoomModel
    {
        private readonly Transform _root;
        private readonly Material _cream, _blue, _line, _wood, _dark, _steel, _yellow, _white, _red, _lime;

        public LockerRoomModel(Transform layout, GoodsModel paint)
        {
            for (int i = layout.childCount - 1; i >= 0; i--)
            {
                var old = layout.GetChild(i);
                if (old.name != "Locker partition") continue;
                old.gameObject.SetActive(false);   // Destroy는 프레임 끝에 되므로 먼저 끈다
                Object.Destroy(old.gameObject);
            }
            _cream = paint.Paint(new Color32(240, 236, 220, 255));
            _blue = paint.Paint(new Color32(124, 170, 206, 255));
            _line = paint.Paint(new Color32(218, 232, 242, 255));
            _wood = paint.Paint(new Color32(196, 146, 92, 255));
            _dark = paint.Paint(new Color32(62, 70, 82, 255));
            _steel = paint.Paint(new Color32(178, 188, 194, 255));
            _yellow = paint.Paint(new Color32(248, 200, 76, 255));
            _white = paint.Paint(new Color32(250, 247, 238, 255));
            _red = paint.Paint(new Color32(222, 84, 66, 255));
            _lime = paint.Paint(new Color32(198, 224, 96, 255));
            _root = new GameObject("Locker room").transform;
            _root.SetParent(layout, false);
            Walls();
            Floor();
            Furniture(paint);
            Deco(paint);
        }

        private void Walls()
        {
            const float thick = 0.25f, left = WorkMap.LockerLeft, bottom = WorkMap.LockerBottom, a = WorkMap.LockerDoorA, b = WorkMap.LockerDoorB;
            Wall(left - thick, bottom - thick, left, a, 0f);
            Wall(left - thick, b, left, 15f, 0f);
            Wall(left - thick, a, left, b, 2.3f);
            Wall(left, bottom - thick, 20f, bottom, 0f);
            const float x = left - thick * 0.5f, middle = (a + b) * 0.5f;
            foreach (float z in new[] { a + 0.04f, b - 0.04f }) Part(new Vector3(x, 1.15f, z), new Vector3(thick + 0.1f, 2.3f, 0.08f), _wood);
            Part(new Vector3(x, 2.33f, middle), new Vector3(thick + 0.1f, 0.1f, b - a + 0.12f), _wood);
            // 문 위의 간판: 사물함과 열쇠 그림. 센터 쪽(x-)을 본다
            var sign = new Vector3(left - thick - 0.04f, 3.1f, middle);
            Part(sign, new Vector3(0.06f, 0.92f, 1.7f), _wood);
            Part(sign + Vector3.left * 0.02f, new Vector3(0.06f, 0.8f, 1.58f), _blue);
            for (int i = 0; i < 3; i++)
            {
                var one = sign + new Vector3(-0.055f, 0f, 0.5f - i * 0.28f);
                Part(one, new Vector3(0.03f, 0.6f, 0.24f), _white);
                for (int k = 0; k < 3; k++) Part(one + new Vector3(-0.02f, 0.2f - k * 0.06f, 0f), new Vector3(0.02f, 0.02f, 0.14f), _dark);
                Part(one + new Vector3(-0.02f, -0.08f, -0.07f), new Vector3(0.02f, 0.1f, 0.03f), _yellow);
            }
            var key = sign + new Vector3(-0.06f, 0f, -0.5f);
            GoodsModel.Part(_root, PrimitiveType.Cylinder, key + Vector3.up * 0.17f, new Vector3(0.24f, 0.02f, 0.24f), new Vector3(0f, 0f, 90f), _yellow);
            GoodsModel.Part(_root, PrimitiveType.Cylinder, key + new Vector3(-0.01f, 0.17f, 0f), new Vector3(0.1f, 0.02f, 0.1f), new Vector3(0f, 0f, 90f), _blue);
            Part(key + Vector3.down * 0.1f, new Vector3(0.04f, 0.4f, 0.07f), _yellow);
            foreach (float y in new[] { -0.17f, -0.27f }) Part(key + new Vector3(0f, y, -0.07f), new Vector3(0.04f, 0.05f, 0.1f), _yellow);
        }

        // 나무 마루와 매트
        private void Floor()
        {
            const float left = WorkMap.LockerLeft, bottom = WorkMap.LockerBottom, wide = 20f - left, deep = 15f - bottom;
            var light = _wood;
            Part(new Vector3(left + wide * 0.5f, 0.008f, bottom + deep * 0.5f), new Vector3(wide, 0.012f, deep), light);
            const int boards = 18;
            for (int i = 1; i < boards; i++) Part(new Vector3(left + i * wide / boards, 0.0125f, bottom + deep * 0.5f), new Vector3(0.018f, 0.012f, deep), _dark);
            Part(new Vector3(WorkMap.LockerLeft + 0.65f, 0.016f, (WorkMap.LockerDoorA + WorkMap.LockerDoorB) * 0.5f), new Vector3(0.9f, 0.02f, 1.3f), _red);
            Part(new Vector3(13.75f, 0.016f, 12.5f), new Vector3(1.5f, 0.02f, 3f), _blue);   // 거울 앞
            Part(new Vector3(13.75f, 0.02f, 12.5f), new Vector3(1.3f, 0.02f, 2.8f), _white);
        }

        private void Furniture(GoodsModel paint)
        {
            // 긴 의자. 올라설 수 있다
            var bench = WorkMap.Bench;
            float top = bench.max.y;
            for (int i = 0; i < 3; i++) Part(new Vector3(bench.min.x + 0.09f + i * 0.16f, top - 0.03f, bench.center.z), new Vector3(0.14f, 0.06f, bench.size.z), _yellow);
            for (int i = 0; i < 3; i++)
            {
                float z = Mathf.Lerp(bench.min.z + 0.25f, bench.max.z - 0.25f, i / 2f);
                Part(new Vector3(bench.center.x, (top - 0.06f) * 0.5f, z), new Vector3(0.4f, top - 0.06f, 0.07f), _dark);
            }
            Solid("Bench", bench);
            Part(new Vector3(16.14f, top + 0.03f, 9.95f), new Vector3(0.34f, 0.06f, 0.42f), _lime);            // 개어 둔 조끼
            Part(new Vector3(16.14f, top + 0.065f, 9.95f), new Vector3(0.05f, 0.012f, 0.43f), _white);
            GoodsModel.Part(_root, PrimitiveType.Sphere, new Vector3(16.16f, top + 0.05f, 12f), new Vector3(0.36f, 0.3f, 0.36f), Vector3.zero, _red);   // 벗어 둔 보호모
            Part(new Vector3(16.16f, top + 0.045f, 11.82f), new Vector3(0.3f, 0.03f, 0.2f), _red);

            // 신발장
            var rack = WorkMap.ShoeRack;
            foreach (float y in new[] { 0.04f, 0.39f, rack.max.y - 0.02f }) Part(new Vector3(rack.center.x, y, rack.center.z), new Vector3(rack.size.x, 0.05f, rack.size.z), _wood);
            for (int i = 0; i < 7; i++) Part(new Vector3(Mathf.Lerp(rack.min.x + 0.025f, rack.max.x - 0.025f, i / 6f), rack.max.y * 0.5f, rack.center.z), new Vector3(0.05f, rack.max.y - 0.04f, rack.size.z), _wood);
            Material[] shoes = { _red, _blue, _yellow, _white, _dark, _lime };
            for (int i = 0; i < 12; i++)
            {
                if (i % 5 == 3) continue;   // 비어 있는 칸
                float x = rack.min.x + 0.25f + i % 6 * 0.5f, y = i < 6 ? 0.12f : 0.47f;
                foreach (float s in new[] { -1f, 1f })
                {
                    GoodsModel.Part(_root, PrimitiveType.Sphere, new Vector3(x + s * 0.09f, y, rack.center.z + 0.05f), new Vector3(0.13f, 0.12f, 0.27f), Vector3.zero, shoes[i % shoes.Length]);
                    Part(new Vector3(x + s * 0.09f, y - 0.045f, rack.center.z + 0.05f), new Vector3(0.13f, 0.025f, 0.28f), _white);
                }
            }
            Plant(new Vector3(rack.min.x + 0.3f, rack.max.y, rack.center.z), paint);
            Solid("Shoe rack", rack);

            // 빨래 바구니
            var basket = WorkMap.Laundry;
            Part(new Vector3(basket.center.x, basket.max.y * 0.5f, basket.center.z), new Vector3(basket.size.x - 0.06f, basket.max.y - 0.04f, basket.size.z - 0.06f), _white);
            for (int i = 0; i < 3; i++) Part(new Vector3(basket.center.x, 0.14f + i * 0.18f, basket.center.z), new Vector3(basket.size.x, 0.05f, basket.size.z), _blue);
            Material[] cloth = { _lime, _red, _yellow, _cream };
            for (int i = 0; i < 6; i++) GoodsModel.Part(_root, PrimitiveType.Sphere, new Vector3(basket.center.x + Mathf.Sin(i * 2.4f) * 0.16f, basket.max.y + 0.02f + i % 2 * 0.06f, basket.center.z + Mathf.Cos(i * 2.4f) * 0.14f), new Vector3(0.32f, 0.16f, 0.26f), new Vector3(i * 20f, i * 50f, 0f), cloth[i % cloth.Length]);
            Solid("Laundry", basket);
        }

        private void Deco(GoodsModel paint)
        {
            // 천장에서 내려온 등
            var glow = paint.Paint(new Color32(255, 246, 214, 255));
            foreach (float z in new[] { 5.6f, 9.2f, 12.8f })
            {
                Part(new Vector3(16f, 3.7f, z), new Vector3(0.03f, 1f, 0.03f), _dark);
                Part(new Vector3(16f, 3.2f, z), new Vector3(0.36f, 0.09f, 1.5f), _steel);
                Part(new Vector3(16f, 3.14f, z), new Vector3(0.24f, 0.06f, 1.4f), glow);
            }
            // 아래쪽 벽의 옷걸이: 조끼, 수건, 가방
            const float wall = WorkMap.LockerBottom + 0.03f;
            Part(new Vector3(15.7f, 1.95f, wall), new Vector3(3.6f, 0.12f, 0.06f), _wood);
            for (int i = 0; i < 6; i++)
            {
                float x = 14.2f + i * 0.6f;
                Part(new Vector3(x, 1.9f, wall + 0.07f), new Vector3(0.05f, 0.05f, 0.12f), _steel);
                if (i % 3 == 0)
                {
                    Part(new Vector3(x, 1.55f, wall + 0.09f), new Vector3(0.4f, 0.56f, 0.07f), i == 0 ? _lime : _red);
                    Part(new Vector3(x, 1.5f, wall + 0.095f), new Vector3(0.41f, 0.08f, 0.07f), _white);
                }
                else if (i % 3 == 1) Part(new Vector3(x, 1.56f, wall + 0.07f), new Vector3(0.28f, 0.66f, 0.04f), i == 1 ? _white : _blue);
                else GoodsModel.Part(_root, PrimitiveType.Sphere, new Vector3(x, 1.55f, wall + 0.12f), new Vector3(0.4f, 0.46f, 0.2f), Vector3.zero, i == 2 ? _yellow : _dark);
            }
            // 벽시계
            var clock = new Vector3(18.4f, 2.6f, wall);
            GoodsModel.Part(_root, PrimitiveType.Cylinder, clock, new Vector3(0.7f, 0.03f, 0.7f), new Vector3(90f, 0f, 0f), _dark);
            GoodsModel.Part(_root, PrimitiveType.Cylinder, clock + Vector3.forward * 0.015f, new Vector3(0.6f, 0.03f, 0.6f), new Vector3(90f, 0f, 0f), _white);
            Part(clock + new Vector3(0.05f, 0.06f, 0.05f), new Vector3(0.04f, 0.18f, 0.02f), _dark, new Vector3(0f, 0f, -40f));
            Part(clock + new Vector3(-0.08f, 0.05f, 0.055f), new Vector3(0.025f, 0.24f, 0.02f), _red, new Vector3(0f, 0f, 60f));
            // 왼쪽 벽의 안전 포스터. 숨을 상자 더미 위
            var poster = new Vector3(WorkMap.LockerLeft + 0.03f, 2.3f, 7.7f);
            Part(poster, new Vector3(0.05f, 1.1f, 0.84f), _dark);
            Part(poster + Vector3.right * 0.01f, new Vector3(0.05f, 1.02f, 0.76f), _yellow);
            GoodsModel.Part(_root, PrimitiveType.Sphere, poster + new Vector3(0.04f, 0.08f, 0f), new Vector3(0.04f, 0.46f, 0.5f), Vector3.zero, _wood);
            GoodsModel.Part(_root, PrimitiveType.Sphere, poster + new Vector3(0.05f, 0.27f, 0f), new Vector3(0.05f, 0.26f, 0.5f), Vector3.zero, _white);
            foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(_root, PrimitiveType.Sphere, poster + new Vector3(0.065f, 0.1f, s * 0.1f), new Vector3(0.02f, 0.07f, 0.06f), Vector3.zero, _dark);
            Part(poster + new Vector3(0.03f, -0.34f, 0f), new Vector3(0.03f, 0.1f, 0.56f), _red);
            // 거울 옆 화분
            Plant(new Vector3(13.05f, 0f, 10.35f), paint);
        }

        private void Plant(Vector3 at, GoodsModel paint)
        {
            var leaf = paint.Paint(new Color32(92, 164, 84, 255));
            GoodsModel.Part(_root, PrimitiveType.Cylinder, at + Vector3.up * 0.12f, new Vector3(0.26f, 0.12f, 0.26f), Vector3.zero, _red);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f;
                GoodsModel.Part(_root, PrimitiveType.Sphere, at + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0.36f + i % 2 * 0.12f, 0.09f), new Vector3(0.11f, 0.34f, 0.06f), new Vector3(22f, a, 0f), leaf);
            }
        }

        private void Wall(float x0, float z0, float x1, float z1, float bottom) => RoomWall.Build(_root, x0, z0, x1, z1, bottom, _cream, _blue, _line, _wood);

        private void Solid(string name, Bounds area)
        {
            var solid = new GameObject(name).AddComponent<BoxCollider>();
            solid.transform.SetParent(_root, false);
            solid.transform.localPosition = area.center;
            solid.size = area.size;
        }

        private void Part(Vector3 at, Vector3 size, Material material) => GoodsModel.Part(_root, PrimitiveType.Cube, at, size, Vector3.zero, material);
        private void Part(Vector3 at, Vector3 size, Material material, Vector3 turn) => GoodsModel.Part(_root, PrimitiveType.Cube, at, size, turn, material);
    }
}
