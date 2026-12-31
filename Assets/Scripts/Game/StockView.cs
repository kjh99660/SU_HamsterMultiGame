using UnityEngine;

namespace Assets.Scripts
{
    // 수가 바뀌는 것: 테이블에 펴진 빈 박스, 박스 더미와 인쇄 종이 더미, 인쇄기에 남은 종이. 판을 읽기만 한다.
    public sealed class StockView
    {
        private const float _unfoldSeconds = 0.22f;

        private readonly Transform[] _cartons, _papers, _open = new Transform[WorkMap.TableSlots], _wraps = new Transform[WorkMap.TableSlots], _sheets;
        private readonly BoxCollider _paperBlock, _cartonBlock;
        private readonly float[] _age = new float[WorkMap.TableSlots];

        public StockView(StationModel stations, GoodsModel paint, WorkTuning tuning)
        {
            var root = new GameObject("Stock").transform;
            root.SetParent(stations.Root, false);
            _paperBlock = stations.PaperBlock;
            _cartonBlock = stations.CartonBlock;
            _cartons = new Transform[tuning.PileBundles];
            for (int i = 0; i < _cartons.Length; i++)
            {
                _cartons[i] = Group(root, new Vector3(4.55f + i % 2 * 1.3f, 0.28f + i / 2 * 0.24f, 9.6f));
                _cartons[i].localRotation = Quaternion.Euler(0f, i * 7f - 9f, 0f);
                Bundle(_cartons[i], paint, 1.4f, tuning.BundleSheets);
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
            _sheets = new Transform[tuning.PrinterSheets];
            for (int i = 0; i < _sheets.Length; i++)   // 인쇄기 위의 종이 넣는 곳. 다 쓰면 비어 보인다
            {
                _sheets[i] = Group(stations.Printer, new Vector3(0f, 1.075f + i * 0.022f, 0.16f));
                GoodsModel.Part(_sheets[i], PrimitiveType.Cube, Vector3.zero, new Vector3(0.62f, 0.014f, 0.36f), new Vector3(0f, i * 3f - 6f, 0f), paint.Paint(new Color32(250, 247, 236, 255)));
            }
            var tray = Group(stations.Printer, new Vector3(0f, 1.055f, 0.16f));
            GoodsModel.Part(tray, PrimitiveType.Cube, Vector3.zero, new Vector3(0.74f, 0.02f, 0.44f), Vector3.zero, paint.Paint(new Color32(204, 58, 44, 255)));
        }

        private static readonly Color _boardDark = new Color(0.86f, 0.8f, 0.76f);

        private static Transform Group(Transform parent, Vector3 at)
        {
            var t = new GameObject("Part").transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        // 더미의 윗면을 남은 만큼으로 맞춘다. 위에 사람이 서 있으면 다시 차도 비킬 때까지 낮은 채로 둔다(몸이 묻히지 않게).
        private static void Fit(BoxCollider block, float top, Vector3 me)
        {
            float now = block.size.y;
            if (Mathf.Abs(now - top) < 0.001f) return;
            var at = block.transform.position;
            if (top > now && Mathf.Abs(me.x - at.x) < block.size.x * 0.5f + 0.4f && Mathf.Abs(me.z - at.z) < block.size.z * 0.5f + 0.4f && me.y > 0.05f) return;
            block.size = new Vector3(block.size.x, top, block.size.z);
            at.y = top * 0.5f;
            block.transform.position = at;
        }

        // me: 내 발의 자리
        public void Draw(GameSim sim, Vector3 me)
        {
            var state = sim.State;
            Fit(_paperBlock, StationModel.PaperTop((state.PaperStock + 1) / 2), me);
            Fit(_cartonBlock, StationModel.CartonTop((state.CartonStock + 1) / 2), me);
            Show(_cartons, state.CartonStock);
            Show(_papers, state.PaperStock);
            Show(_sheets, state.Sheets);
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

        // 접힌 골판지의 가운데 두께로 포개면 양끝의 살짝 들린 모양이 이어진다.
        private static void Sheet(Transform parent, GoodsModel paint, Vector3 at, float yaw, Vector3 size, Color tint)
        {
            var sheet = paint.PackingModel(parent, "FlatBox", tint);
            sheet.localPosition = at;
            sheet.localRotation = Quaternion.Euler(0f, yaw, 0f);
            sheet.localScale = new Vector3(size.x / 0.7f, size.y / 0.01521f, size.z / 0.51882f);
        }

        // 끈까지 합쳐 받침에 쌓인 한 층 높이가 24cm다. 손에 들 때는 한 묶음만 작게 그린다.
        public static void Bundle(Transform parent, GoodsModel paint, float scale, int count = 5)
        {
            float bottom = -ThingSystem.BundleHalf;
            float height = 0.24f * scale / 1.4f;
            float step = (height - 0.01f * scale) / Mathf.Max(1, count);
            var size = new Vector3(0.8f * scale, step, 0.56f * scale);
            for (int i = 0; i < count; i++)
                Sheet(parent, paint, Vector3.up * (bottom + 0.005f * scale + step * i), i % 2, size, i % 2 == 0 ? Color.white : _boardDark);
            var strap = paint.Paint(new Color32(244, 130, 40, 255));
            foreach (float x in new[] { -0.2f, 0.2f })
                GoodsModel.Part(parent, PrimitiveType.Cube, new Vector3(x * scale, bottom + height * 0.5f, 0f), new Vector3(0.05f * scale, height, 0.58f * scale), Vector3.zero, strap);
        }

        // 끈을 푼 낱장. 남은 수만큼 보이고 조금씩 어긋나 있다(P-244)
        public static void Loose(Transform parent, GoodsModel paint, int count)
        {
            var size = new Vector3(0.8f, 0.032f, 0.56f);
            for (int i = 0; i < count; i++)
            {
                var at = new Vector3(i % 2 * 0.03f, size.y * i - ThingSystem.BundleHalf, i % 3 * 0.025f);
                Sheet(parent, paint, at, i * 11f % 17f - 8f, size, i % 2 == 0 ? Color.white : _boardDark);
            }
        }

        // 인쇄 종이 한 덩이
        public static void Pack(Transform parent, GoodsModel paint, float scale)
        {
            GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.38f, 0.11f, 0.27f) * scale, Vector3.zero, paint.Paint(new Color32(250, 247, 236, 255)));
            GoodsModel.Part(parent, PrimitiveType.Cube, Vector3.zero, new Vector3(0.12f, 0.118f, 0.278f) * scale, Vector3.zero, paint.Paint(new Color32(244, 130, 40, 255)));
        }

        // 뚜껑이 열린 박스. 가운데가 원점이고 크기는 상자와 같다.
        public static void OpenBox(Transform parent, GoodsModel paint) => CartonModel.Open(parent, paint);

        // 송장을 붙이기 전까지 물건이 보이도록 골판지 받침에 바닥과 같은 자세로 얹는다.
        public static void FillBox(Transform parent, GoodsModel paint, GoodsKind kind)
        {
            var position = Vector3.up * WorkMap.GoodsHalf;
            var turn = GoodsModel.Rest(kind, -24f, ref position);
            float level = Mathf.Min(0.08f, WorkMap.BoxHalf - 2f * position.y);
            Sheet(parent, paint, Vector3.up * (level - 0.016f), 0f, new Vector3(0.66f, 0.016f, 0.66f), _boardDark);
            var inside = Group(parent, position + Vector3.up * level);
            inside.name = "Inside";
            inside.localRotation = turn;
            paint.Build(kind, inside);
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
