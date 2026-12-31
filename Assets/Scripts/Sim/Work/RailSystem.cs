using UnityEngine;

namespace Assets.Scripts
{
    // 검수 레일과 검수기(SYS-09 17~20번, 76번, 77번. P-228, P-233). 포장은 하지 않는다.
    public sealed class RailSystem
    {
        public const int Fist = 0, Thrown = 1, Crowbar = 2;   // 고치는 방법. WorkTuning.FixChance의 순서

        private readonly GameSim _sim;

        public RailSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        // 올린다. 주문에 있고 아직 포장되지 않은 물건이면 받는 자리로 가고, 아니면 1초 뒤에 뱉는다.
        public void Put(SimThing thing)
        {
            thing.Checked = false;   // 검수한 것을 다시 올려도 처음부터 본다
            bool wanted = thing.Type == ThingType.Goods && _sim.Orders.Need(thing.Kind) > 0;
            thing.Place = ThingPlace.Rail;
            thing.Holder = -1;
            thing.Slot = -1;
            thing.Smash = thing.Brittle = false;
            thing.Position = WorkMap.RailPoint(0f);
            thing.YawDeg = 0f;
            if (Broken)   // 고장 난 기계는 던져 넣은 것을 받지 않는다
            {
                Spit(thing, FailReason.RailBroken);
                return;
            }
            thing.Checked = wanted;
            thing.Timer = wanted ? _sim.Upgrades.InspectSeconds : Tuning.RejectSeconds;
            if (wanted) _sim.Emit(SimEventType.RailAccepted, -1, thing);
        }

        public void Step()
        {
            var shift = State.Shift;
            float dt = _sim.TickDt;
            if (shift.RailCooldown > 0f) shift.RailCooldown -= dt;
            for (int i = 0; i < State.Things.Count; i++)
            {
                var thing = State.Things[i];
                if (thing.Place != ThingPlace.Rail || Broken) continue;   // 고장 나면 레일이 멈춘다
                thing.Timer -= dt;
                if (thing.Timer > 0f) continue;
                if (!thing.Checked)
                {
                    Spit(thing, Why(thing));
                    continue;
                }
                if (shift.RailCooldown > 0f) continue;
                shift.RailCooldown = Tuning.InspectGapSeconds;
                ComeOut(thing);
                // 물건이 나간 뒤에 고장이 난다. 안 나면 다음 물건은 확률이 오른다.
                if (_sim.Things.Range(0f, 1f) < _sim.Upgrades.JamChance + _sim.Upgrades.JamStep * shift.RailPassed) Break();
                else shift.RailPassed++;
            }
        }

        // 받는 자리에 놓인다. 꽉 찼으면 옆 바닥에 떨어진다(20번). 던진 것이 아니라 깨지지 않는다.
        private void ComeOut(SimThing thing)
        {
            thing.Position = WorkMap.RailPoint(1f);
            thing.Place = ThingPlace.Floor;
            thing.YawDeg = _sim.Things.Range(360);
            int slot = FreeTray();
            if (slot >= 0)
            {
                thing.Slot = slot;
                _sim.Things.Toss(thing, WorkMap.TraySlot(slot), 0.35f, 0.25f, ThingPlace.Tray);
            }
            else
            {
                var at = WorkMap.TraySide + new Vector3(_sim.Things.Range(-0.4f, 0.1f), 0f, _sim.Things.Range(-0.4f, 0.8f));
                _sim.Things.Toss(thing, _sim.Things.RestPoint(thing, at), 0.6f, 0.4f, ThingPlace.Floor);
            }
            _sim.Emit(SimEventType.GoodsInspected, -1, thing);
        }

        private int FreeTray()
        {
            for (int slot = 0; slot < WorkMap.TraySlots; slot++)
            {
                bool used = false;
                foreach (var thing in State.Things) if (thing.Slot == slot && (thing.Place == ThingPlace.Tray || (thing.Place == ThingPlace.Toss && thing.Next == ThingPlace.Tray))) used = true;
                if (!used) return slot;
            }
            return -1;
        }

        // 받지 않는 까닭
        private FailReason Why(SimThing thing)
        {
            if (thing.Type != ThingType.Goods) return FailReason.RailNotGoods;
            foreach (var order in State.Orders) if (order.Stage == OrderStage.Waiting && order.Kind == thing.Kind) return FailReason.RailEnough;
            return FailReason.RailNotOrdered;
        }

        private void Spit(SimThing thing, FailReason why)
        {
            _sim.Fail(thing.Thrower, why);
            var at = WorkMap.RailSpit + new Vector3(_sim.Things.Range(0f, 0.7f), 0f, _sim.Things.Range(-0.5f, 0.5f));
            thing.Place = ThingPlace.Floor;
            _sim.Things.Toss(thing, _sim.Things.RestPoint(thing, at), 0.55f, 0.6f, ThingPlace.Floor);
            _sim.Emit(SimEventType.RailRejected, -1, thing);
        }

        // ---------- 고장(P-233) ----------

        public bool Broken => State.Shift.RailBroken;
        public bool Running => State.Shift.Phase == ShiftPhase.Working && !Broken;   // 벨트가 돌고 있다

        public void Break()
        {
            if (Broken || State.Shift.Phase != ShiftPhase.Working) return;
            State.Shift.RailBroken = true;
            State.Shift.RailHits = 0;
            Tell(SimEventType.RailBroke, -1);
        }

        // 고장 난 검수기가 때리면 맞는 거리와 방향에 있는지. 화면(WorkHud)도 같은 계산을 쓴다. 높낮이는 보지 않는다.
        public bool InReach(Vector3 feet, float yaw, float reach)
        {
            if (!Broken || Mathf.Abs(feet.y) > 1f) return false;
            var ray = new Ray(new Vector3(feet.x, 0.5f, feet.z), AimSystem.Look(yaw, 0f));
            return WorkMap.Scanner.IntersectRay(ray, out float far) && far <= reach;
        }

        // 때렸다. 닿았으면 true. 고장 난 동안은 옆에 누가 있어도 기계가 먼저 맞는다.
        public bool Strike(SimPlayer p, float reach, int how)
        {
            if (!InReach(p.Position, p.YawDeg, reach)) return false;
            Knock(p.Id, how);
            return true;
        }

        // 한 번에 고칠 확률은 방법마다 다르고, 못 고치면 누가 때렸든 함께 오른다. 고치면 두 확률이 처음 값으로 돌아간다(77번).
        public void Knock(int playerId, int how)
        {
            if (!Broken) return;
            State.Events.Add(new SimEvent { Type = SimEventType.MachineHit, PlayerId = playerId, Id = SlapSystem.ScannerMachine, Amount = 1f, To = WorkMap.ScannerTop });
            var shift = State.Shift;
            if (_sim.Things.Range(0f, 1f) >= _sim.Upgrades.FixChance(how) + Tuning.FixStep[how] * shift.RailHits)
            {
                shift.RailHits++;
                Tell(SimEventType.RailStruck, playerId);
                return;
            }
            Reset();
            Tell(SimEventType.RailFixed, playerId);
        }

        public void Reset()
        {
            var shift = State.Shift;
            shift.RailBroken = false;
            shift.RailPassed = shift.RailHits = 0;
        }

        private void Tell(SimEventType type, int playerId) => State.Events.Add(new SimEvent { Type = type, PlayerId = playerId, Id = -1, To = WorkMap.ScannerTop });
    }
}
