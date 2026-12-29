using UnityEngine;

namespace Assets.Scripts
{
    // 수가 바뀌는 것: 테이블에 펴진 빈 박스와 남은 박스, 박스 더미와 인쇄 종이 더미, 인쇄기에 남은 종이. 판을 읽기만 한다.
    public sealed class StockView
    {
        private const float _unfoldSeconds = 0.22f;

        private readonly Transform[] _cartons, _papers, _open = new Transform[WorkMap.TableSlots], _wraps = new Transform[WorkMap.TableSlots], _sheets, _spare;
        private readonly float[] _age = new float[WorkMap.TableSlots];

        public StockView(StationModel stations, GoodsModel paint, WorkTuning tuning)
        {
            var root = new GameObject("Stock").transform;
            root.SetParent(stations.Root, false);
            _cartons = new Transform[tuning.PileBundles];
            for (int i = 0; i < _cartons.Length; i++)
            {
                _cartons[i] = Group(root, new Vector3(4.55f + i % 2 * 1.3f, 0.28f + i / 2 * 0.24f, 9.6f));
                _cartons[i].localRotation = Quaternion.Euler(0f, i * 7f - 9f, 0f);
                Bundle(_cartons[i], paint, 1.4f);
            }
            _papers = new Transform[tuning.PileBundles];
            for (int i = 0; i < _papers.Length; i++)
            {
                _papers[i] = Group(root, new Vector3(1.75f + i % 2 * 0.7f, 0.24f + i / 2 * 0.17f, 10.2f));
                _papers[i].localRotation = Quaternion.Euler(0f, 90f + i * 11f - 14f, 0f);
                Pack(_papers[i], paint, 1.5f);
            }
            for (int i = 0; i < _open.Length; i++)
            {
                _open[i] = Group(root, WorkMap.TableSlot(i));
                OpenBox(_open[i], paint);
                _wraps[i] = Group(_open[i], Vector3.zero);
                Stuffing(_wraps[i], paint, 0.18f);
            }
            _spare = new Transform[tuning.BundleSheets * 2];
            for (int i = 0; i < _spare.Length; i++)   // 테이블 끝에 기대어 세워 둔다
            {
                _spare[i] = Group(root, new Vector3(WorkMap.TableX, 0.42f, 10.5f + i * 0.05f));
                _spare[i].localRotation = Quaternion.Euler(-8f, 0f, 0f);
                GoodsModel.Part(_spare[i], PrimitiveType.Cube, Vector3.zero, new Vector3(1f, 0.76f, 0.035f), Vector3.zero, paint.Paint(i % 2 == 0 ? _board : _boardDark));
            }
            _sheets = new Transform[tuning.PrinterSheets];
            for (int i = 0; i < _sheets.Length; i++)   // 인쇄기 위의 종이 넣는 곳. 다 쓰면 비어 보인다
            {
                _sheets[i] = Group(stations.Printer, new Vector3(0f, 1.075f + i * 0.022f, 0.16f));
                GoodsModel.Part(_sheets[i], PrimitiveType.Cube, Vector3.zero, new Vector3(0.62f, 0.014f, 0.36f), new Vector3(0f, i * 3f - 6f, 0f), paint.Paint(new Color32(250, 247, 236, 255)));
            }
            var tray = Group(stations.Printer, new Vector3(0f, 1.055f, 0.16f));
            GoodsModel.Part(tray, PrimitiveType.Cube, Vector3.zero, new Vector3(0.74f, 0.02f, 0.44f), Vector3.zero, paint.Paint(new Color32(204, 58, 44, 255)));
        }

        private static readonly Color32 _board = new Color32(200, 154, 98, 255), _boardDark = new Color32(176, 132, 82, 255);

        private static Transform Group(Transform parent, Vector3 at)
        {
            var t = new GameObject("Part").transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        public void Draw(GameSim sim)
        {
            var state = sim.State;
            Show(_cartons, state.CartonStock);
            Show(_papers, state.PaperStock);
            Show(_sheets, state.Sheets);
            Show(_spare, state.SpareCartons);
            for (int i = 0; i < _open.Length; i++)
            {
                bool open = i < state.Table.Count && state.Table[i].Open;
                if (_open[i].gameObject.activeSelf != open)
                {
                    _open[i].gameObject.SetActive(open);
                    _age[i] = 0f;
                }
                if (!open) continue;
                _age[i] += Time.deltaTime;
                float k = Mathf.Clamp01(_age[i] / _unfoldSeconds);   // 납작하다가 착 펴진다
                float tall = Mathf.Lerp(0.05f, 1f, k * k * (3f - 2f * k)) + 0.12f * Mathf.Sin(k * Mathf.PI);
                _open[i].localScale = new Vector3(1f, tall, 1f);
                _open[i].localPosition = WorkMap.TableSlot(i) + Vector3.up * (WorkMap.BoxHalf * (tall - 1f));
                bool wrap = state.Table[i].Wrap;
                if (_wraps[i].gameObject.activeSelf != wrap) _wraps[i].gameObject.SetActive(wrap);
            }
        }

        private static void Show(Transform[] parts, int count)
        {
            for (int i = 0; i < parts.Length; i++) if (parts[i].gameObject.activeSelf != i < count) parts[i].gameObject.SetActive(i < count);
        }

        // ---------- 손에 든 것도 쓰는 모양 ----------

        // 접힌 박스 다섯 장을 끈으로 묶은 것
        public static void Bundle(Transform parent, GoodsModel paint, float scale)
        {
            for (int i = 0; i < 5; i++) GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0f, (i - 2) * 0.032f, 0f) * scale, new Vector3(0.8f, 0.028f, 0.56f) * scale, new Vector3(0f, i % 2 * 2f, 0f), paint.Paint(i % 2 == 0 ? _board : _boardDark));
            var strap = paint.Paint(new Color32(244, 130, 40, 255));
            foreach (float x in new[] { -0.2f, 0.2f }) GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(x, 0f, 0f) * scale, new Vector3(0.05f, 0.17f, 0.58f) * scale, Vector3.zero, strap);
        }

        // 인쇄 종이 한 덩이
        public static void Pack(Transform parent, GoodsModel paint, float scale)
        {
            GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.38f, 0.11f, 0.27f) * scale, Vector3.zero, paint.Paint(new Color32(250, 247, 236, 255)));
            GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.12f, 0.118f, 0.278f) * scale, Vector3.zero, paint.Paint(new Color32(244, 130, 40, 255)));
        }

        // 뚜껑이 열린 박스. 가운데가 원점이고 크기는 상자와 같다.
        public static void OpenBox(Transform parent, GoodsModel paint)
        {
            const float half = WorkMap.BoxHalf, thin = 0.03f, high = 0.56f;
            Material board = paint.Paint(_board), dark = paint.Paint(_boardDark);
            GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(0f, -half + thin * 0.5f, 0f), new Vector3(half * 2f, thin, half * 2f), Vector3.zero, dark);
            for (int i = 0; i < 4; i++)
            {
                var side = new GameObject("Side").transform;
                side.SetParent(parent, false);
                side.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                GoodsModel.Part(side, PrimitiveType.Cube, new Vector3(0f, -half + high * 0.5f, half - thin * 0.5f), new Vector3(half * 2f, high, thin), Vector3.zero, i % 2 == 0 ? board : dark);
                GoodsModel.Part(side, PrimitiveType.Cube, new Vector3(0f, -half + high + 0.04f, half + 0.09f), new Vector3(half * 1.9f, thin, 0.24f), new Vector3(28f, 0f, 0f), board);   // 벌어진 날개
            }
        }

        // 박스 안의 뽁뽁이
        public static void Stuffing(Transform parent, GoodsModel paint, float at)
        {
            var bubble = paint.Paint(new Color32(206, 234, 244, 255));
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 0.2f, far = i % 2 == 0 ? 0.25f : 0.2f;
                GoodsModel.Part(parent, PrimitiveType.Sphere, new Vector3(Mathf.Sin(a) * far, at + i % 3 * 0.03f, Mathf.Cos(a) * far), Vector3.one * 0.17f, Vector3.zero, bubble);
            }
        }
    }
}
