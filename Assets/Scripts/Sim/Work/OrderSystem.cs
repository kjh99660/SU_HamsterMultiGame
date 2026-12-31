using UnityEngine;

namespace Assets.Scripts
{
    // 주문과, 주문에 맞는 송장·물건을 세는 것(SYS-09 7~12번, 18번, 84번). 송장을 뽑는 것은 PrinterSystem, 붙이는 것은 LabelSystem이 맡는다.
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

        private static bool Before(SimOrder a, SimOrder b) => a.Truck < b.Truck || (a.Truck == b.Truck && a.Id < b.Id);

        // 트럭이 들어왔다. 필요한 물건을 한꺼번에 모두 정해 화면 목록에 올린다(P-227).
        public void Request(SimTruck truck)
        {
            truck.Printed = _sim.Tuning.Orders(State.Shift.Number);
            for (int i = 0; i < truck.Printed; i++)
                State.Orders.Add(new SimOrder { Id = State.NextOrderId++, Kind = (GoodsKind)_sim.Things.Range(ThingSystem.GoodsKinds), Truck = truck.Serial, Stage = OrderStage.Waiting });
            if (State.Shift.GoldenTrucks.Contains(truck.Index)) State.Orders[State.Orders.Count - 1 - _sim.Things.Range(truck.Printed)].Golden = true;
            Reuse(truck);
        }

        // 앞 트럭이 못 싣고 간 상자는, 번호가 같은 이 트럭의 주문과 맞으면 그대로 쓴다(P-262).
        private void Reuse(SimTruck truck)
        {
            foreach (var box in State.Things)
            {
                if (!Left(box) || box.Number != truck.Lane + 1) continue;
                foreach (var order in State.Orders)
                {
                    if (order.Truck != truck.Serial || order.Stage != OrderStage.Waiting || order.Kind != box.Kind) continue;
                    order.Stage = OrderStage.Labeled;
                    box.Order = order.Id;
                    break;
                }
            }
        }

        // 송장은 붙었는데 그 트럭이 이미 떠난 상자
        private bool Left(SimThing box) => box.Type == ThingType.Box && !box.Foreign && box.Order >= 0 && Get(box.Order) == null;

        // ---------- 물건 ----------

        // 검수기가 더 받아야 하는 수: 송장이 안 붙은 주문에서, 이미 검수를 지나 포장되고 있는 것을 뺀다(18번).
        public int Need(GoodsKind kind)
        {
            int count = 0;
            foreach (var order in State.Orders) if (order.Stage == OrderStage.Waiting && order.Kind == kind) count++;
            foreach (var thing in State.Things)
                if (thing.Kind == kind && ((thing.Type == ThingType.Goods && thing.Checked) || (thing.Type == ThingType.Box && !thing.Foreign && thing.Order < 0))) count--;
            return count;
        }

        // ---------- 송장 ----------

        // 이 주문에 쓸 송장이 어디엔가 있는지. 같은 트럭의 같은 물건이 여럿이면 앞의 칸부터 찬다.
        public bool Papered(SimOrder order)
        {
            int number = TruckNumber(order.Id), papers = 0;
            if (number == 0 || order.Stage != OrderStage.Waiting) return false;
            foreach (var thing in State.Things) if (Fits(thing, number, order.Kind)) papers++;
            foreach (var other in State.Orders)
                if (other.Truck == order.Truck && other.Kind == order.Kind && other.Stage == OrderStage.Waiting && other.Id < order.Id) papers--;
            return papers > 0;
        }

        private static bool Fits(SimThing paper, int number, GoodsKind kind) => paper.Type == ThingType.Invoice && paper.Good && paper.Number == number && paper.Kind == kind;

        // 이 송장을 이 물건의 상자에 붙이면 채워질 주문. 맞지 않으면 null.
        public SimOrder Match(SimThing paper, GoodsKind kind)
        {
            SimOrder best = null;
            foreach (var order in State.Orders)
                if (order.Stage == OrderStage.Waiting && order.Kind == kind && Fits(paper, TruckNumber(order.Id), kind) && (best == null || Before(order, best))) best = order;
            return best;
        }

        // 송장이 붙었다(80~84번).
        public bool Label(SimThing paper, SimThing box)
        {
            if (box == null || box.Type != ThingType.Box || box.Foreign || box.Order >= 0) return false;
            var order = Match(paper, box.Kind);
            if (order == null) return false;
            order.Stage = OrderStage.Labeled;
            box.Order = order.Id;
            box.Number = paper.Number;
            _sim.Things.Remove(paper);
            return true;
        }

        // 서 있는 트럭 자리의 번호(1~3). 트럭이 떠났으면 0.
        public int TruckNumber(int orderId)
        {
            var order = Get(orderId);
            var truck = order != null ? _sim.Trucks.Get(order.Truck) : null;
            return truck != null && truck.Stage != TruckStage.Left ? truck.Lane + 1 : 0;
        }
    }
}
