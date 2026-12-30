using UnityEngine;

namespace Assets.Scripts
{
    // 일하는 곳의 기계와 가구(LV-01 §4, P-228): 인쇄기, 쓰레기통, 검수 레일과 검수기, 받는 자리, 포장 테이블, 뽁뽁이·박스·종이의 받침.
    // 모델이 없어 임시 모양이다(P-200). 자리는 WorkMap에서 읽으므로 여기서 따로 옮기지 않는다.
    // 실행할 때 만든다. 씬에 예전 배치(게시판, 세로 레일)가 남아 있으면 지운다. 그래서 씬을 다시 만들지 않아도 된다.
    public sealed class StationModel
    {
        private const int _blockLayer = 2;           // Ignore Raycast
        private const float _blockHeight = 2.5f;     // 점프로 못 넘는 높이(LV-01 §7). 쓰레기통만 쓴다. 나머지 설비는 윗면에 올라설 수 있다(P-245)

        public readonly Transform Root, Scanner, Printer;
        public BoxCollider PaperBlock, CartonBlock;   // 더미는 남은 만큼만 높다(StockView)

        private readonly GoodsModel _paint;
        private readonly Material _teal, _dark, _steel, _yellow, _rubber, _wood, _orange, _cream, _green;

        public StationModel(Transform layout, GoodsModel paint)
        {
            _paint = paint;
            _teal = paint.Paint(new Color32(58, 132, 138, 255));
            _dark = paint.Paint(new Color32(52, 56, 62, 255));
            _steel = paint.Paint(new Color32(150, 158, 164, 255));
            _yellow = paint.Paint(new Color32(236, 184, 58, 255));
            _rubber = paint.Paint(new Color32(40, 42, 46, 255));
            _wood = paint.Paint(new Color32(186, 138, 84, 255));
            _orange = paint.Paint(new Color32(244, 130, 40, 255));
            _cream = paint.Paint(new Color32(246, 238, 218, 255));
            _green = paint.Paint(new Color32(92, 176, 96, 255));
            RemoveOld(layout);
            OpenMounds(layout);
            Root = new GameObject("Stations").transform;
            Root.SetParent(layout, false);
            Printer = BuildPrinter();
            BuildTrash();
            BuildRail();
            Scanner = BuildScanner();
            BuildTray();
            BuildTable();
            BuildPiles();
        }

        private static void RemoveOld(Transform layout)
        {
            foreach (string name in new[] { "Printer (Temp)", "Board (Temp)", "Rail (Temp)", "Spill zone", "Blockers/Rail", "Stations" })
            {
                var old = layout.Find(name);
                if (old == null) continue;
                old.gameObject.SetActive(false);   // Destroy는 프레임 끝에 되므로 먼저 끈다
                Object.Destroy(old.gameObject);
            }
        }

        // 높은 무더기 위에 올라설 수 있다(P-245). 씬에 있는 높은 기둥 벽을 치우고 보이는 무더기를 그대로 막는 것으로 쓴다.
        // 비탈이 가팔라 걸어서는 올라가지 못하고, 뛰어서 턱을 잡고 오른다.
        private static void OpenMounds(Transform layout)
        {
            var pile = layout.Find("Pile (Temp)");
            for (int i = 1; i <= WorkMap.Mounds.Length; i++)
            {
                var mound = pile != null ? pile.Find("Mound " + i) : null;
                var filter = mound != null ? mound.GetComponent<MeshFilter>() : null;
                if (filter == null) continue;   // 모델이 바뀌었으면 예전 벽을 둔다
                if (mound.GetComponent<Collider>() == null)
                {
                    var solid = mound.gameObject.AddComponent<MeshCollider>();
                    solid.sharedMesh = filter.sharedMesh;
                    solid.convex = true;
                }
                var old = layout.Find("Blockers/Mound " + i);
                if (old == null) continue;
                old.gameObject.SetActive(false);
                Object.Destroy(old.gameObject);
            }
        }

        // ---------- 기계 ----------

        private Transform BuildPrinter()
        {
            var p = Group("Printer", WorkMap.PrinterFoot);
            p.localRotation = Quaternion.Euler(0f, WorkMap.PrinterYaw, 0f);   // 앞(z-)이 오른쪽(x+)을 본다
            Box(p, new Vector3(0f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 0.9f), _teal);
            Box(p, new Vector3(0f, 0.92f, 0.12f), new Vector3(1f, 0.24f, 0.56f), _dark);
            Box(p, new Vector3(0f, 0.7f, -0.46f), new Vector3(0.6f, 0.06f, 0.04f), _dark);
            Box(p, new Vector3(0f, 0.12f, -0.455f), new Vector3(1.1f, 0.05f, 0.02f), _orange);
            TerminalModel.Build(p, _paint);
            Block("Printer", new Vector3(-18.55f, 0f, 5.8f), new Vector3(0.9f, 1.2f, 1.2f));
            return p;
        }

        private void BuildTrash()
        {
            var p = Group("Trash", new Vector3(-18.6f, 0f, 7.3f));
            foreach (float s in new[] { -0.32f, 0.32f })
            {
                Box(p, new Vector3(s, 0.36f, 0f), new Vector3(0.05f, 0.68f, 0.7f), _steel);
                Box(p, new Vector3(0f, 0.36f, s), new Vector3(0.7f, 0.68f, 0.05f), _steel);
                Box(p, new Vector3(s, 0.7f, 0f), new Vector3(0.09f, 0.05f, 0.76f), _dark);
                Box(p, new Vector3(0f, 0.7f, s), new Vector3(0.76f, 0.05f, 0.09f), _dark);
            }
            Box(p, new Vector3(0f, 0.04f, 0f), new Vector3(0.66f, 0.06f, 0.66f), _dark);
            // 구겨진 종이. 무엇을 버리는 곳인지 보인다.
            for (int i = 0; i < 7; i++)
                GoodsModel.Part(p, PrimitiveType.Sphere, new Vector3(Mathf.Sin(i * 2.4f) * 0.17f, 0.42f + i % 3 * 0.07f, Mathf.Cos(i * 2.4f) * 0.17f), new Vector3(0.2f, 0.16f, 0.18f), new Vector3(i * 40f, i * 70f, 0f), _cream);
            Box(p, new Vector3(0.355f, 0.4f, 0f), new Vector3(0.012f, 0.22f, 0.3f), _cream);   // 앞면의 송장 그림
            Box(p, new Vector3(0.363f, 0.46f, 0f), new Vector3(0.012f, 0.05f, 0.3f), _orange);
            Block("Trash", new Vector3(-18.6f, 0f, 7.3f), new Vector3(0.7f, _blockHeight, 0.7f));
        }

        private void BuildRail()
        {
            var p = Group("Rail", Vector3.zero);
            const float left = -10.7f, right = 1.8f, middle = (left + right) * 0.5f, z = 1.7f;
            Box(p, new Vector3(middle, 0.56f, z), new Vector3(right - left, 0.08f, 1.4f), _rubber);
            foreach (float side in new[] { z - 0.75f, z + 0.75f })
            {
                bool gap = side > z;   // 위쪽 옆판은 받는 자리로 꺾이는 곳을 비운다
                float from = gap ? -8.9f : left;
                Box(p, new Vector3((from + right) * 0.5f, 0.56f, side), new Vector3(right - from, 0.24f, 0.1f), _yellow);
                for (int i = 0; i < 7; i++) Box(p, new Vector3(Mathf.Lerp(left + 0.2f, right - 0.2f, i / 6f), 0.22f, side), new Vector3(0.1f, 0.44f, 0.1f), _steel);
            }
            Box(p, new Vector3(left, 0.56f, z), new Vector3(0.1f, 0.24f, 1.6f), _yellow);
            // 벨트의 줄무늬와 넣는 쪽의 화살표
            for (int i = 0; i < 12; i++) Box(p, new Vector3(left + 0.6f + i * 1.04f, 0.603f, z), new Vector3(0.05f, 0.006f, 1.36f), _dark);
            for (int i = 0; i < 3; i++)
                foreach (float s in new[] { -1f, 1f })
                    GoodsModel.Part(p, PrimitiveType.Cube, new Vector3(1.5f - i * 0.4f, 0.608f, z + s * 0.16f), new Vector3(0.36f, 0.008f, 0.09f), new Vector3(0f, s * 45f, 0f), _yellow);
            Block("Rail", new Vector3(middle, 0f, z), new Vector3(right - left, 0.6f, 1.6f));
        }

        // 검수기: 앞뒤로 벨트가 지나가는 구멍이 있는 덮개. 창으로 스캔 불빛이 보인다. RailView가 흔든다.
        private Transform BuildScanner()
        {
            var p = Group("Scanner", new Vector3(-5f, 0f, 1.7f));
            foreach (float s in new[] { -0.95f, 0.95f })
            {
                Box(p, new Vector3(0f, 0.9f, s), new Vector3(3.2f, 1.75f, 0.1f), _teal);
                Box(p, new Vector3(0f, 1.18f, s * 1.06f), new Vector3(1.7f, 0.5f, 0.03f), _dark);
                Box(p, new Vector3(0f, 1.18f, s * 1.08f), new Vector3(1.5f, 0.07f, 0.03f), _green);
                Box(p, new Vector3(0f, 0.2f, s * 1.06f), new Vector3(3.1f, 0.12f, 0.03f), _orange);
            }
            Box(p, new Vector3(0f, 1.78f, 0f), new Vector3(3.2f, 0.14f, 2f), _teal);
            foreach (float x in new[] { -1.55f, 1.55f })
            {
                Box(p, new Vector3(x, 1.55f, 0f), new Vector3(0.1f, 0.4f, 1.86f), _teal);
                for (int i = 0; i < 6; i++) Box(p, new Vector3(x * 1.02f, 1.17f, -0.62f + i * 0.25f), new Vector3(0.02f, 0.4f, 0.21f), _rubber);   // 고무 커튼
            }
            foreach (float x in new[] { -1.1f, -0.75f, 1.1f }) GoodsModel.Part(p, PrimitiveType.Cylinder, new Vector3(x, 1.9f, 0.5f), new Vector3(0.16f, 0.08f, 0.16f), Vector3.zero, _steel);
            Block("Scanner", new Vector3(-5f, 0f, 1.7f), new Vector3(3.2f, 1.85f, 2f));
            return p;
        }

        private void BuildTray()
        {
            var p = Group("Tray", new Vector3(-9.9f, 0f, 3.45f));
            const float top = WorkMap.TrayTop;
            Box(p, new Vector3(0f, top - 0.04f, 0f), new Vector3(1.96f, 0.08f, 1.9f), _steel);
            Box(p, new Vector3(0f, top * 0.4f, 0f), new Vector3(1.7f, top * 0.8f, 1.6f), _dark);
            foreach (float s in new[] { -0.97f, 0.97f }) Box(p, new Vector3(s, top + 0.03f, 0f), new Vector3(0.06f, 0.12f, 1.9f), _yellow);
            for (int i = 0; i < WorkMap.TraySlots; i++)   // 놓이는 네 자리
            {
                var at = WorkMap.TraySlot(i) - p.localPosition;
                Box(p, new Vector3(at.x, top + 0.004f, at.z), new Vector3(0.7f, 0.008f, 0.66f), _cream);
                Box(p, new Vector3(at.x, top + 0.008f, at.z), new Vector3(0.6f, 0.008f, 0.56f), _green);
            }
            Block("Tray", new Vector3(-9.9f, 0f, 3.45f), new Vector3(2f, WorkMap.TrayTop, 1.9f));
        }

        private void BuildTable()
        {
            var p = Group("Table", new Vector3(WorkMap.TableX, 0f, 7.4f));
            const float top = WorkMap.TableTop;
            Box(p, new Vector3(0f, top - 0.04f, 0f), new Vector3(1.4f, 0.08f, 6f), _wood);
            foreach (float x in new[] { -0.6f, 0.6f }) for (int i = 0; i < 5; i++) Box(p, new Vector3(x, 0.12f, -2.9f + i * 1.45f), new Vector3(0.1f, 0.24f, 0.1f), _steel);
            foreach (float x in new[] { -0.69f, 0.69f }) Box(p, new Vector3(x, top - 0.02f, 0f), new Vector3(0.04f, 0.09f, 6f), _orange);
            for (int i = 0; i < WorkMap.TableSlots; i++)   // 박스 네 자리의 테이프 표시
            {
                float z = WorkMap.TableZ(i) - 7.4f;
                foreach (float s in new[] { -0.42f, 0.42f })
                {
                    Box(p, new Vector3(0f, top + 0.004f, z + s), new Vector3(0.88f, 0.008f, 0.05f), _yellow);
                    Box(p, new Vector3(s, top + 0.004f, z), new Vector3(0.05f, 0.008f, 0.88f), _yellow);
                }
            }
            Block("Table", new Vector3(WorkMap.TableX, 0f, 7.4f), new Vector3(1.4f, WorkMap.TableTop, 6f));
        }

        // ---------- 채울 것의 받침. 쌓인 것은 StockView가 그린다 ----------

        private void BuildPiles()
        {
            Pallet("Paper pallet", new Vector3(2.1f, 0f, 10.2f), new Vector2(1.6f, 1.6f));
            Pallet("Carton pallet", new Vector3(5.2f, 0f, 9.6f), new Vector2(2.6f, 2f));
            PaperBlock = Block("Paper pile", new Vector3(2.1f, 0f, 10.2f), new Vector3(1.6f, PaperTop(2), 1.6f));
            CartonBlock = Block("Carton pile", new Vector3(5.2f, 0f, 9.6f), new Vector3(2.6f, CartonTop(2), 2f));

            // 뽁뽁이 걸이: 큰 두루마리 두 개. 떨어지지 않는다(P-235).
            var p = Group("Wrap stand", new Vector3(-14.7f, 0f, 9.2f));
            Box(p, new Vector3(0f, 0.06f, 0f), new Vector3(1.8f, 0.12f, 1.2f), _dark);
            foreach (float x in new[] { -0.84f, 0.84f }) Box(p, new Vector3(x, 0.45f, 0f), new Vector3(0.08f, 0.78f, 0.9f), _yellow);
            foreach (float z in new[] { -0.3f, 0.3f })
            {
                var roll = Group("Roll", new Vector3(-14.7f, 0.5f, 9.2f + z));
                WrapRoll(roll, _paint, 1.5f, 0.5f);
            }
            Block("Wrap stand", new Vector3(-14.7f, 0f, 9.2f), new Vector3(1.8f, 0.8f, 1.2f));
        }

        // 쌓인 층수에 따른 더미의 윗면. 받침만 남으면 0.15m다.
        public static float PaperTop(int layers) => layers <= 0 ? 0.15f : 0.16f + layers * 0.17f;
        public static float CartonTop(int layers) => layers <= 0 ? 0.15f : 0.16f + layers * 0.24f;

        private void Pallet(string name, Vector3 at, Vector2 size)
        {
            var p = Group(name, at);
            for (int i = 0; i < 5; i++) Box(p, new Vector3(Mathf.Lerp(-0.5f, 0.5f, i / 4f) * (size.x - 0.24f), 0.13f, 0f), new Vector3(0.24f, 0.04f, size.y), _wood);
            foreach (float z in new[] { -0.42f, 0f, 0.42f }) Box(p, new Vector3(0f, 0.06f, z * size.y), new Vector3(size.x, 0.1f, 0.12f), _wood);
        }

        // 가로로 누운 뽁뽁이 두루마리. 손에 든 것도 같은 모양이다.
        public static void WrapRoll(Transform parent, GoodsModel paint, float length, float thick)
        {
            var film = paint.Paint(new Color32(186, 222, 236, 255));
            var bubble = paint.Paint(new Color32(224, 242, 248, 255));
            GoodsModel.Part(parent, PrimitiveType.Cylinder, Vector3.zero, new Vector3(thick, length * 0.5f, thick), new Vector3(0f, 0f, 90f), film);
            GoodsModel.Part(parent, PrimitiveType.Cylinder, Vector3.zero, new Vector3(thick * 0.3f, length * 0.505f, thick * 0.3f), new Vector3(0f, 0f, 90f), paint.Paint(new Color32(186, 138, 84, 255)));
            int rows = Mathf.Max(3, Mathf.RoundToInt(length / 0.16f));
            for (int i = 0; i < rows; i++)
                for (int k = 0; k < 7; k++)
                {
                    float a = (k + i % 2 * 0.5f) * Mathf.PI * 2f / 7f;
                    GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(((i + 0.5f) / rows - 0.5f) * length * 0.94f, Mathf.Sin(a) * thick * 0.49f, Mathf.Cos(a) * thick * 0.49f), Vector3.one * Mathf.Min(0.1f, thick * 0.24f), Vector3.zero, bubble);
                }
        }

        // ---------- 도구 ----------

        private Transform Group(string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(Root, false);
            t.localPosition = at;
            return t;
        }

        private static void Box(Transform parent, Vector3 at, Vector3 size, Material material) => GoodsModel.Part(parent, PrimitiveType.Cube, at, size, Vector3.zero, material);

        // 플레이어만 막는 보이지 않는 벽. at은 바닥 가운데다.
        private BoxCollider Block(string name, Vector3 at, Vector3 size)
        {
            var go = new GameObject("Block " + name) { layer = _blockLayer };
            go.transform.SetParent(Root, false);
            go.transform.localPosition = at + Vector3.up * (size.y * 0.5f);
            var solid = go.AddComponent<BoxCollider>();
            solid.size = size;
            return solid;
        }
    }
}
