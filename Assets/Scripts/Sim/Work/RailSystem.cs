using UnityEngine;

namespace Assets.Scripts
{
    // 레일: 검수와 포장(SYS-09 17~20번).
    public sealed class RailSystem
    {
        private readonly GameSim _sim;

        public RailSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;

        // 이 주문의 물건이 이미 레일 위에 있는지
        public bool Claimed(int orderId)
        {
            foreach (var thing in State.Things) if (thing.Place == ThingPlace.Rail && thing.Type == ThingType.Goods && thing.Order == orderId) return true;
            return false;
        }

        // 올린다. 공지된 주문과 맞으면 5초 뒤 상자가 되고, 아니면 1초 뒤에 뱉는다.
        public void Put(SimThing thing)
        {
            var order = thing.Type == ThingType.Goods ? _sim.Orders.Match(thing.Kind, OrderStage.Posted, true) : null;
            thing.Place = ThingPlace.Rail;
            thing.Holder = -1;
            thing.Slot = -1;
            thing.Position = WorkMap.RailPoint(0f);
            thing.YawDeg = 0f;
            if (order != null)
            {
                thing.Order = order.Id;
                thing.Timer = _sim.Tuning.PackSeconds;
                _sim.Emit(SimEventType.RailAccepted, -1, thing);
            }
            else thing.Timer = _sim.Tuning.RejectSeconds;
        }

        public void Step()
        {
            var shift = State.Shift;
            float dt = _sim.TickDt;
            if (shift.RailCooldown > 0f) shift.RailCooldown -= dt;
            bool full = SpillCount() >= _sim.Tuning.SpillHolds;
            for (int i = 0; i < State.Things.Count; i++)
            {
                var thing = State.Things[i];
                if (thing.Place != ThingPlace.Rail) continue;
                bool packing = thing.Type == ThingType.Goods && thing.Order >= 0;
                if (packing && full) continue;   // 앞바닥이 꽉 차면 멈춘다
                thing.Timer -= dt;
                if (thing.Timer > 0f) continue;
                if (!packing)
                {
                    Spit(thing);
                    continue;
                }
                if (shift.RailCooldown > 0f) continue;
                Pack(thing);
                shift.RailCooldown = _sim.Tuning.PackGapSeconds;
                full = SpillCount() >= _sim.Tuning.SpillHolds;
            }
        }

        private void Spit(SimThing thing)
        {
            var at = WorkMap.RailSpit + new Vector3(_sim.Things.Range(-0.5f, 0.5f), 0f, _sim.Things.Range(-0.5f, 0.2f));
            _sim.Things.Toss(thing, _sim.Things.RestPoint(thing, at), 0.55f, 0.6f, ThingPlace.Floor);
            _sim.Emit(SimEventType.RailRejected, -1, thing);
        }

        private void Pack(SimThing thing)
        {
            // 올린 뒤에 그 주문이 다른 상자로 채워졌으면 다른 주문을 찾는다. 없으면 뱉는다.
            var order = _sim.Orders.Get(thing.Order);
            if (order == null || order.Stage != OrderStage.Posted) order = _sim.Orders.Match(thing.Kind, OrderStage.Posted, true);
            thing.Order = -1;
            if (order == null)
            {
                Spit(thing);
                return;
            }
            order.Stage = OrderStage.Packed;
            thing.Type = ThingType.Box;
            thing.Position = WorkMap.RailOut;
            thing.Place = ThingPlace.Floor;
            Spill(thing);
            _sim.Emit(SimEventType.BoxPacked, -1, thing);
        }

        private int SpillCount()
        {
            int count = 0;
            foreach (var thing in State.Things) if (ThingSystem.OnFloor(thing) && WorkMap.InSpill(thing.Position)) count++;
            return count;
        }

        // 레일 앞바닥에 쏟는다. 빈 자리를 난수로 찾고, 없으면 다른 상자 위에 얹는다(2층까지).
        public void Spill(SimThing box)
        {
            var best = new Vector3(-10.5f, WorkMap.BoxHalf, 9.2f);
            float widest = -1f;
            for (int i = 0; i < 10; i++)
            {
                var at = new Vector3(_sim.Things.Range(WorkMap.SpillLeft + 0.45f, WorkMap.SpillRight - 0.45f), WorkMap.BoxHalf, _sim.Things.Range(WorkMap.SpillBottom + 0.45f, WorkMap.SpillTop - 0.45f));
                float room = float.MaxValue;
                foreach (var other in State.Things) if (other != box && ThingSystem.LowBox(other)) room = Mathf.Min(room, ThingSystem.Flat(other.Position, at));
                if (room <= widest) continue;
                widest = room;
                best = at;
                if (room > 1.6f) break;
            }
            if (widest < 0.85f) best = _sim.Things.RestPoint(box, best);
            box.YawDeg = _sim.Things.Range(360);
            _sim.Things.Toss(box, best, 0.7f, 0.45f, ThingPlace.Floor);
        }
    }
}
