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

        // 아직 상자가 되지 않아 물건을 기다리는 주문. 공지하기 전이어도 받는다(P-227).
        public static bool NeedsGoods(SimOrder order) => order.Stage <= OrderStage.Posted && !order.Boxed;

        // 레일에 올린 물건이 갈 주문. 공지된 것부터, 그다음은 먼저 온 트럭, 먼저 나온 것부터(SYS-09 §7).
        public SimOrder Wanting(GoodsKind kind)
        {
            SimOrder best = null;
            foreach (var order in State.Orders)
            {
                if (order.Kind != kind || !NeedsGoods(order) || _sim.Rail.Claimed(order.Id)) continue;
                bool posted = order.Stage == OrderStage.Posted;
                if (best == null || (posted && best.Stage != OrderStage.Posted) || (posted == (best.Stage == OrderStage.Posted) && Before(order, best))) best = order;
            }
            return best;
        }

        // 물건이 상자가 됐다.
        public void Pack(SimOrder order)
        {
            if (order.Stage == OrderStage.Posted) order.Stage = OrderStage.Packed;
            else order.Boxed = true;
        }

        private static bool Before(SimOrder a, SimOrder b) => a.Truck < b.Truck || (a.Truck == b.Truck && a.Id < b.Id);

        // ---------- 송장 기계(P-225) ----------

        // 트럭이 들어왔다. 필요한 물건을 한꺼번에 모두 정해 화면 목록과 송장 기계에 올린다(P-227). 송장은 누가 글을 쳐야 나온다.
        public void Request(SimTruck truck)
        {
            truck.Printed = _sim.Tuning.Orders(State.Shift.Number);
            for (int i = 0; i < truck.Printed; i++)
                State.Orders.Add(new SimOrder { Id = State.NextOrderId++, Kind = (GoodsKind)_sim.Things.Range(ThingSystem.GoodsKinds), Truck = truck.Serial, Stage = OrderStage.Requested });
        }

        public void Step()
        {
            var shift = State.Shift;
            foreach (var p in State.Players)
                if (p.Typing && !CanType(p)) p.Typing = false;
            if (shift.Phase == ShiftPhase.Working) shift.PrintTimer = Mathf.Max(0f, shift.PrintTimer - _sim.TickDt);
        }

        // 자판 앞에 서 있고, 빈손이고, 맞거나 넘어지지 않았다.
        private bool CanType(SimPlayer p) => p.Present && State.Shift.Phase == ShiftPhase.Working && p.Held < 0 && !SlapSystem.Helpless(p) && ThingSystem.Flat(p.Position, WorkMap.PrinterStand) < 3f;

        // 플레이어가 목록의 글을 다 쳤다. 친구가 먼저 뽑았으면 아무 일도 없다.
        public void Print(SimPlayer p, int id)
        {
            if (!p.Typing || !CanType(p)) return;
            var order = Get(id);
            if (order != null && order.Stage == OrderStage.Requested) Issue(order, p.Id);
        }

        // 파랑 AI가 치러 가도 되는지. 플레이어가 치고 있거나, 방금 누가 뽑았거나, 아직 떼지 않은 송장이 있으면 가지 않는다.
        public bool ClerkMayType
        {
            get
            {
                if (!_sim.Tuning.ClerksType || State.Shift.PrintTimer > 0f || FirstPrinted() != null || PlayerTyping) return false;
                return FirstRequested() != null;
            }
        }

        public bool PlayerTyping
        {
            get
            {
                foreach (var p in State.Players) if (p.Typing) return true;
                return false;
            }
        }

        private SimOrder FirstRequested()
        {
            SimOrder first = null;
            foreach (var order in State.Orders)
                if (order.Stage == OrderStage.Requested && (first == null || order.Id < first.Id)) first = order;
            return first;
        }

        public void PrintByClerk()
        {
            var order = FirstRequested();
            if (order != null) Issue(order, -1);
        }

        private void Issue(SimOrder order, int playerId)
        {
            State.Shift.PrintTimer = _sim.Tuning.PrintGap(State.Shift.Number, State.Shift.Crew);
            order.Stage = OrderStage.Printed;
            var paper = _sim.Things.Create(ThingType.Invoice, order.Kind, ThingPlace.Printer, WorkMap.PrinterSlot);
            paper.Order = order.Id;
            _sim.Emit(SimEventType.InvoicePrinted, playerId, paper);

            int hanging = 0;
            foreach (var thing in State.Things) if (thing.Place == ThingPlace.Printer) hanging++;
            if (hanging <= _sim.Tuning.PrinterHolds) return;
            var first = FirstPrinted();   // 10장이 넘으면 먼저 나온 것부터 바닥에 떨어진다
            var at = new Vector3(-13f + _sim.Things.Range(-0.6f, 0.6f), 0.02f, -1.1f - _sim.Things.Range(0f, 0.6f));
            _sim.Things.Toss(first, at, 0.5f, 0.1f, ThingPlace.Floor);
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
            if (order != null && order.Stage == OrderStage.Printed) order.Stage = order.Boxed ? OrderStage.Packed : OrderStage.Posted;
            if (order != null && order.Stage == OrderStage.Packed) order.Boxed = false;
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
            if (order.Stage != OrderStage.Packed && !order.Boxed)
            {
                // 이 상자를 기다리던 다른 주문은 다시 물건을 기다린다.
                SimOrder other = null;
                foreach (var one in State.Orders)
                    if (one.Kind == order.Kind && (one.Stage == OrderStage.Packed || one.Boxed) && (other == null || Before(one, other))) other = one;
                if (other != null && other.Stage == OrderStage.Packed) other.Stage = OrderStage.Posted;
                if (other != null) other.Boxed = false;
            }
            order.Boxed = false;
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
