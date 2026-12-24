using UnityEngine;

namespace Assets.Scripts
{
    // 송장과 주문(SYS-09 7~12번, 21~23번).
    public sealed class OrderSystem
    {
        private readonly GameSim _sim;

        public OrderSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;

        public SimOrder Get(int id)
        {
            foreach (var order in State.Orders) if (order.Id == id) return order;
            return null;
        }

        // 먼저 온 트럭부터, 같은 트럭이면 먼저 나온 것부터(SYS-09 §7). wanted 단계의 주문 가운데 물건이 같은 것.
        public SimOrder Match(GoodsKind kind, OrderStage stage, bool skipOnRail)
        {
            SimOrder best = null;
            foreach (var order in State.Orders)
            {
                if (order.Kind != kind || order.Stage != stage || (skipOnRail && _sim.Rail.Claimed(order.Id))) continue;
                if (best == null || order.Truck < best.Truck || (order.Truck == best.Truck && order.Id < best.Id)) best = order;
            }
            return best;
        }

        // ---------- 인쇄기 ----------

        public void Step()
        {
            var shift = State.Shift;
            if (shift.Phase != ShiftPhase.Working) return;
            shift.PrintTimer -= _sim.TickDt;
            if (shift.PrintTimer > 0f) return;
            var truck = PickTruck();
            if (truck == null) return;   // 서 있는 트럭의 송장이 다 나왔으면 다음 트럭이 설 때까지 기다린다
            shift.PrintTimer = _sim.Tuning.PrintGap(shift.Number, shift.Crew);
            truck.Printed++;
            var order = new SimOrder { Id = State.NextOrderId++, Kind = (GoodsKind)_sim.Things.Range(ThingSystem.GoodsKinds), Truck = truck.Serial, Stage = OrderStage.Printed };
            State.Orders.Add(order);
            var paper = _sim.Things.Create(ThingType.Invoice, order.Kind, ThingPlace.Printer, WorkMap.PrinterSlot);
            paper.Order = order.Id;
            _sim.Emit(SimEventType.InvoicePrinted, -1, paper);

            int hanging = 0;
            foreach (var thing in State.Things) if (thing.Place == ThingPlace.Printer) hanging++;
            if (hanging <= _sim.Tuning.PrinterHolds) return;
            var first = FirstPrinted();   // 10장이 넘으면 먼저 나온 것부터 바닥에 떨어진다
            var at = new Vector3(-13f + _sim.Things.Range(-0.6f, 0.6f), 0.02f, -1.1f - _sim.Things.Range(0f, 0.6f));
            _sim.Things.Toss(first, at, 0.5f, 0.1f, ThingPlace.Floor);
        }

        // 85%는 먼저 온 트럭, 나머지는 다른 트럭. 송장이 덜 나온 트럭만 본다.
        private SimTruck PickTruck()
        {
            int perTruck = _sim.Tuning.Orders(State.Shift.Number);
            SimTruck first = null;
            int open = 0;
            foreach (var truck in State.Trucks)
            {
                if (truck.Stage == TruckStage.Left || truck.Printed >= perTruck) continue;
                open++;
                if (first == null || truck.Serial < first.Serial) first = truck;
            }
            if (open <= 1 || State.Random.Next() < _sim.Tuning.EarliestTruckChance) return first;
            int pick = _sim.Things.Range(open - 1);
            foreach (var truck in State.Trucks)
            {
                if (truck == first || truck.Stage == TruckStage.Left || truck.Printed >= perTruck) continue;
                if (pick-- == 0) return truck;
            }
            return first;
        }

        // 인쇄기에서 가장 먼저 나온 송장
        public SimThing FirstPrinted()
        {
            SimThing first = null;
            foreach (var thing in State.Things)
                if (thing.Place == ThingPlace.Printer && (first == null || thing.Order < first.Order)) first = thing;
            return first;
        }

        // ---------- 게시판 ----------

        public bool Post(SimThing paper)
        {
            int slot = FreeBoardSlot();
            if (slot < 0) return false;
            paper.Place = ThingPlace.Board;
            paper.Slot = slot;
            paper.Position = WorkMap.BoardSlot(slot);
            paper.YawDeg = 0f;
            paper.Holder = -1;
            var order = Get(paper.Order);
            if (order != null && order.Stage == OrderStage.Printed) order.Stage = OrderStage.Posted;
            return true;
        }

        public void ReturnToBoard(SimThing paper)
        {
            if (Post(paper)) return;
            paper.Position = new Vector3(-7.7f, 0.02f, -1.7f);   // 게시판이 꽉 찼으면 그 옆 바닥
            paper.Place = ThingPlace.Floor;
            paper.Holder = -1;
        }

        private int FreeBoardSlot()
        {
            for (int slot = 0; slot < WorkMap.BoardSlots; slot++)
            {
                bool used = false;
                foreach (var thing in State.Things) if (thing.Place == ThingPlace.Board && thing.Slot == slot) used = true;
                if (!used) return slot;
            }
            return -1;
        }

        // ---------- 상자에 붙이기 ----------

        // 물건이 같을 때만 붙는다. 다른 트럭의 송장을 붙이면 포장된 칸도 그쪽으로 옮긴다(SYS-09 §7).
        public bool Label(SimThing paper, SimThing box)
        {
            var order = Get(paper.Order);
            if (order == null || box.Order >= 0 || box.Kind != order.Kind) return false;
            if (order.Stage != OrderStage.Packed)
            {
                var other = Match(order.Kind, OrderStage.Packed, false);
                if (other != null) other.Stage = OrderStage.Posted;
            }
            order.Stage = OrderStage.Labeled;
            box.Order = order.Id;
            _sim.Things.Remove(paper);
            return true;
        }

        // 송장에 적힌 트럭 자리의 번호(1~3). 트럭이 떠났으면 0.
        public int TruckNumber(int orderId)
        {
            var order = Get(orderId);
            var truck = order != null ? _sim.Trucks.Get(order.Truck) : null;
            return truck != null ? truck.Lane + 1 : 0;
        }
    }
}
