using UnityEngine;

namespace Assets.Scripts
{
    // 짐칸에 놓일 자리 미리보기(P-204). 접힌 박스를 들고 포장 테이블의 빈 자리를 볼 때도 초록으로 보인다(SYS-09 §8).
    // 상자 크기의 테두리를 놓일 자리와 각도 그대로 보인다.
    // 초록: 그대로 실린다. 노랑: 굴러떨어지거나 비뚤어져 문에 걸린다. 빨강: 번호가 다르거나 자리가 없다.
    // 반투명 재질은 빌드에서 빠질 수 있어 막대로 만든 테두리를 쓴다.
    public sealed class StackGhost
    {
        private readonly Transform _root;
        private readonly MeshRenderer[] _bars;
        private readonly Material _good, _warn, _bad;

        public StackGhost(Transform parent, GoodsModel paint)
        {
            _good = paint.Paint(new Color32(70, 230, 96, 255));
            _warn = paint.Paint(new Color32(255, 204, 40, 255));
            _bad = paint.Paint(new Color32(244, 58, 48, 255));
            _root = new GameObject("Stack preview").transform;
            _root.SetParent(parent, false);
            const float edge = WorkMap.BoxHalf - 0.012f, thick = 0.035f, length = edge * 2f + thick;
            foreach (float a in new[] { -edge, edge })
                foreach (float b in new[] { -edge, edge })
                {
                    GoodsModel.Part(_root, PrimitiveType.Cube, new Vector3(0f, a, b), new Vector3(length, thick, thick), Vector3.zero, _good);
                    GoodsModel.Part(_root, PrimitiveType.Cube, new Vector3(a, 0f, b), new Vector3(thick, length, thick), Vector3.zero, _good);
                    GoodsModel.Part(_root, PrimitiveType.Cube, new Vector3(a, b, 0f), new Vector3(thick, thick, length), Vector3.zero, _good);
                }
            _bars = _root.GetComponentsInChildren<MeshRenderer>();
            _root.gameObject.SetActive(false);
        }

        public void Draw(GameSession session, GameSim sim)
        {
            var me = session.Local;
            var held = me != null ? sim.Hands.Held(me) : null;
            bool show = false;
            if (held != null && session.Player != null && session.Player.CameraPivot != null)
            {
                var eye = session.Player.CameraPivot;
                var hit = sim.Aim.Find(eye.position, eye.forward, held, sim.Tuning.Reach);
                if (hit.Kind == AimKind.Truck)
                {
                    show = true;
                    var plan = sim.Trucks.Plan(held, hit.Lane, hit.Point, session.Player.YawDeg);
                    var material = plan.Outcome == StackOutcome.Rejected || plan.Outcome == StackOutcome.NoRoom ? _bad : plan.Outcome == StackOutcome.Falls || plan.Jams ? _warn : _good;
                    foreach (var bar in _bars) bar.sharedMaterial = material;
                    // 떨어질 상자는 앞으로 기울여 보인다.
                    _root.SetPositionAndRotation(plan.Position, Quaternion.Euler(plan.Outcome == StackOutcome.Falls ? -18f : 0f, plan.YawDeg, 0f));
                }
                else if (hit.Kind == AimKind.Table && held.Type == ThingType.Carton && sim.Pack.Why(held, hit.Lane) == FailReason.None)
                {
                    show = true;
                    foreach (var bar in _bars) bar.sharedMaterial = _good;
                    _root.SetPositionAndRotation(WorkMap.TableSlot(hit.Lane), Quaternion.identity);
                }
            }
            if (_root.gameObject.activeSelf != show) _root.gameObject.SetActive(show);
        }
    }
}
