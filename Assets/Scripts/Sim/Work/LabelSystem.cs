using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 송장을 상자에 붙이는 타이밍 바(SYS-09 82~84번. P-236, P-241).
    // 바늘은 각자 화면에서 보이는 자리가 맞아야 하므로, 누른 순간의 바늘 자리를 명령에 담아 보낸다(GameSim.TapKey). 멀티에서 늦게 도착해도 본 대로 맞는다.
    public sealed class LabelSystem
    {
        private const float _reach = 2.3f;       // 이보다 멀어지면 그만둔다
        private const float _tapGap = 0.15f;     // 다음에 누를 수 있을 때까지

        private readonly GameSim _sim;

        public LabelSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        // 바늘의 자리(0~1). 왼쪽 끝과 오른쪽 끝을 오간다.
        public static float Needle(float time, float seconds) => Mathf.PingPong(time / Mathf.Max(0.1f, seconds), 1f);

        // 지금 송장을 붙일 수 있는 상자: 포장 테이블 위에 있고, 물건이 들었고, 송장이 없다.
        public static bool Bare(SimThing box) => box != null && box.Type == ThingType.Box && !box.Foreign && box.Order < 0 && box.Place == ThingPlace.Table;

        public bool Busy(int box)
        {
            foreach (var p in State.Players) if (p.LabelBox == box) return true;
            foreach (var w in State.Workers) if (w.Job == WorkerJob.Label && w.Box == box && w.Stage == WorkerStage.AtGoal) return true;
            return false;
        }

        // 든 송장 가운데 이 상자에 맞는 것. 여러 장이면 먼저 온 트럭의 것부터 고른다.
        public SimThing Choose(SimPlayer p, SimThing box)
        {
            SimThing best = null;
            SimOrder first = null;
            foreach (var paper in _sim.Hands.PapersOf(p))
            {
                var order = _sim.Orders.Match(paper, box.Kind);
                if (order == null || (first != null && (order.Truck > first.Truck || (order.Truck == first.Truck && order.Id >= first.Id)))) continue;
                best = paper;
                first = order;
            }
            return best;
        }

        public void Start(SimPlayer p, SimThing box)
        {
            if (box == null) return;
            var paper = Bare(box) && !Busy(box.Id) ? Choose(p, box) : null;
            if (paper == null || State.Shift.Phase != ShiftPhase.Working)
            {
                _sim.Fail(p.Id, Why(p, box));
                _sim.Emit(SimEventType.LabelRefused, p.Id, _sim.Hands.Held(p));   // 미끄러져 손으로 돌아온다
                return;
            }
            p.LabelBox = box.Id;
            p.LabelPaper = paper.Id;
            p.LabelGauge = _sim.Upgrades.GaugeStart;
            p.LabelTime = 0f;
            p.LabelWait = _tapGap;
            NewZone(p);
        }

        // 붙일 수 없는 까닭. 여러 장이면 가장 붙일 뻔한 송장의 까닭을 알린다.
        private FailReason Why(SimPlayer p, SimThing box)
        {
            if (State.Shift.Phase != ShiftPhase.Working) return FailReason.NotWorking;
            if (box.Order >= 0) return FailReason.AlreadyLabeled;
            if (!Bare(box)) return FailReason.LabelNeedsTable;
            if (Busy(box.Id)) return FailReason.LabelBusy;
            var papers = _sim.Hands.PapersOf(p);
            bool good = false;
            foreach (var paper in papers)
            {
                if (paper.Good && paper.Kind == box.Kind) return FailReason.PaperNoOrder;
                good |= paper.Good;
            }
            if (good || papers.Count == 0) return FailReason.PaperOtherGoods;
            var top = papers[0];
            if (top.Number == 0) return FailReason.PaperNoNumber;
            if (top.Number > WorkMap.Lanes) return FailReason.PaperWrongNumber;
            return top.NoPicture ? FailReason.PaperNoPicture : FailReason.PaperWrongName;
        }

        private void NewZone(SimPlayer p)
        {
            p.LabelRound++;
            p.LabelWide = _sim.Things.Range(Tuning.ZoneMin, Tuning.ZoneMax) * _sim.Upgrades.ZoneScale;
            float before = p.LabelZone;
            for (int i = 0; i < 6; i++)   // 다른 곳으로 옮겨 간다
            {
                p.LabelZone = _sim.Things.Range(0f, 1f - p.LabelWide);
                if (Mathf.Abs(p.LabelZone - before) > 0.2f) break;
            }
        }

        public static void Stop(SimPlayer p) => p.LabelBox = p.LabelPaper = -1;

        // 바늘이 needle에 있을 때 눌렀다. round는 그때 보던 성공 구역의 번호다.
        public void Tap(SimPlayer p, float needle, int round)
        {
            if (p.LabelBox < 0 || p.LabelWait > 0f || round != p.LabelRound) return;
            p.LabelWait = _tapGap;
            var box = _sim.Thing(p.LabelBox);
            bool hit = needle >= p.LabelZone && needle <= p.LabelZone + p.LabelWide;
            _sim.Emit(hit ? SimEventType.LabelHit : SimEventType.LabelMissed, p.Id, box);
            if (!hit)
            {
                NewZone(p);
                return;
            }
            p.LabelGauge += Tuning.GaugeGain;
            if (p.LabelGauge < 100f)
            {
                NewZone(p);   // 맞혀도 성공 구역이 다른 곳으로 옮겨 간다(2026-12-30 사용자)
                return;
            }
            var paper = _sim.Thing(p.LabelPaper);
            Stop(p);
            if (paper != null && _sim.Orders.Label(paper, box)) _sim.Emit(SimEventType.BoxLabeled, p.Id, box);
            else _sim.Emit(SimEventType.LabelRefused, p.Id, box);
        }

        public void Step()
        {
            float dt = _sim.TickDt;
            foreach (var p in State.Players)
            {
                if (p.LabelBox < 0) continue;
                var box = _sim.Thing(p.LabelBox);
                var paper = _sim.Thing(p.LabelPaper);
                if (!p.Present || State.Shift.Phase != ShiftPhase.Working || SlapSystem.Helpless(p) || !Bare(box) || paper == null || paper.Holder != p.Id || paper.Place != ThingPlace.Held || ThingSystem.Flat(p.Position, box.Position) > _reach || _sim.Orders.Match(paper, box.Kind) == null)
                {
                    if (Bare(box) && !SlapSystem.Helpless(p) && ThingSystem.Flat(p.Position, box.Position) > _reach) _sim.Fail(p.Id, FailReason.LabelTooFar);
                    Stop(p);
                    continue;
                }
                p.LabelTime += dt;
                if (p.LabelWait > 0f) p.LabelWait -= dt;
                p.LabelGauge -= Tuning.GaugeDrain * dt;
                if (p.LabelGauge > 0f) continue;
                Stop(p);
                _sim.Hands.LetGo(p, paper);   // 붙이던 한 장만 바닥에 떨어진다
                _sim.Emit(SimEventType.LabelDropped, p.Id, paper);
                _sim.Fail(p.Id, FailReason.LabelRanOut);
            }
        }
    }
}
