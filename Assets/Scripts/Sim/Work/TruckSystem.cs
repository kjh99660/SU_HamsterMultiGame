using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 트럭과 짐칸(SYS-09 24~32번, P-205). 쌓이고 무너지는 것을 계산으로 정한다(P-199).
    // 짐칸은 폭 2.45m, 높이 2.5m이고 안쪽 3.8m는 더미가 막아 1.6m만 쓴다(P-215). 플레이어가 경사판으로 걸어 들어간다. 상자는 앞뒤·좌우 아무 데나 놓이고 3층까지 쌓인다.
    // 위 상자의 가운데를 아래 상자가 받치지 못하면 무너져 짐칸 바닥으로 떨어진다. 문 밖으로 삐져나온 상자는 문에 걸린다.
    public sealed class TruckSystem
    {
        public const int Layers = 3;
        private const float _slack = 0.006f;
        private const float _parkSeconds = 3f, _rollOut = 2.4f;   // 트럭이 들어와 서기까지, 실려 갔던 사람이 굴러 나오는 거리
        private const int _mostPushed = 12;   // 제한 시간이 다 됐을 때 밀어내는 상자의 수. 무너진 상자가 다시 걸려도 끝나게 한다
        private static readonly Vector2[] _near = Spiral(0.24f, 0.06f), _wide = Spiral(2.4f, 0.2f);

        private readonly GameSim _sim;

        public TruckSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;

        public SimTruck Get(int serial)
        {
            foreach (var truck in State.Trucks) if (truck.Serial == serial) return truck;
            return null;
        }

        public SimTruck At(int lane)
        {
            foreach (var truck in State.Trucks) if (truck.Lane == lane) return truck;
            return null;
        }

        // 문이 열려 있어 상자를 넣고 뺄 수 있는지
        public bool CanTouch(int serial)
        {
            var truck = Get(serial);
            return truck != null && (truck.Stage == TruckStage.Loading || truck.Stage == TruckStage.Horn || truck.Stage == TruckStage.Jammed);
        }

        // x가 문이 열린 트럭 앞이면 그 자리(0~2), 아니면 -1
        public int OpenLane(float x)
        {
            for (int lane = 0; lane < WorkMap.Lanes; lane++)
            {
                var truck = At(lane);
                if (truck != null && Mathf.Abs(x - WorkMap.LaneX(lane)) < WorkMap.BedHalf + 0.05f && CanTouch(truck.Serial)) return lane;
            }
            return -1;
        }

        public void Begin()
        {
            State.Trucks.Clear();
            State.Orders.Clear();
            State.Shift.Arrived = 0;
            State.Shift.Loads.Clear();
            PickGolden();
            for (int lane = 0; lane < WorkMap.Lanes; lane++) Arrive(lane, lane * _sim.Tuning.TruckStaggerSeconds);
        }

        // 황금 상자가 나올 트럭을 고른다. 못 온 트럭에 걸리지 않게 앞쪽 3분의 2에서만 나온다(P-267).
        private void PickGolden()
        {
            var golden = State.Shift.GoldenTrucks;
            golden.Clear();
            int from = Mathf.Max(1, State.Shift.Goal * 2 / 3), count = Mathf.Min(from, _sim.Upgrades.GoldenOrders);
            while (golden.Count < count)
            {
                int index = _sim.Things.Range(from);
                if (!golden.Contains(index)) golden.Add(index);
            }
        }

        // extra: 제한 시간에 더하는 초
        private void Arrive(int lane, float extra = 0f)
        {
            if (State.Shift.Arrived >= State.Shift.Goal) return;   // 보낼 만큼 왔으면 더 오지 않는다
            State.Shift.Arrived++;
            State.Shift.Loads.Add(0);
            var truck = new SimTruck { Index = State.Shift.Loads.Count - 1, Serial = State.NextTruckSerial++, Lane = lane, Stage = TruckStage.Loading, Limit = _sim.Tuning.TruckLimit(State.Shift.Crew) };
            if (truck.Limit > 0f) truck.Limit += extra + _sim.Upgrades.ExtraSeconds;
            truck.TimeLeft = truck.Limit;
            State.Trucks.Add(truck);
            _sim.Orders.Request(truck);
            BringFreight(truck);
            State.Events.Add(new SimEvent { Type = SimEventType.TruckArrived, PlayerId = -1, Id = lane });
        }

        // ---------- 다른 센터 상자(P-216) ----------

        // 두 번째 근무부터 문쪽에 한두 개가 실려 온다. 옮기고 던질 수 있지만 주문으로 세지 않고, 트럭 밖으로는 나가지 않는다.
        private void BringFreight(SimTruck truck)
        {
            var tuning = _sim.Tuning;
            if (State.Shift.Number < tuning.FreightFrom || tuning.MaxFreight <= 0) return;
            int count = 1 + _sim.Things.Range(tuning.MaxFreight);
            for (int i = 0; i < count; i++)
            {
                var box = _sim.Things.Create(ThingType.Box, GoodsKind.Carrot, ThingPlace.Truck, Vector3.zero);
                box.Home = truck.Serial;
                box.Truck = truck.Serial;
                box.Position = DoorSpot(truck, box);
            }
        }

        // 문쪽의 빈 자리. 문턱 줄부터, 바닥부터 본다. 각도도 정한다.
        private Vector3 DoorSpot(SimTruck truck, SimThing box)
        {
            box.YawDeg = _sim.Things.Range(-8f, 8f);
            var inside = Inside(truck.Serial, box);
            float centre = WorkMap.LaneX(truck.Lane);
            int first = _sim.Things.Range(3);
            for (int layer = 0; layer < Layers; layer++)
                for (int row = 0; row < 2; row++)
                    for (int i = 0; i < 3; i++)
                    {
                        float z = row == 0 ? WorkMap.TruckBack + 0.43f : WorkMap.BedEnd - 0.4f;
                        var at = new Vector3(centre + ((first + i) % 3 - 1) * 0.8f, LayerY(layer), z);
                        if (Clear(inside, at, box.YawDeg, layer) && Supported(inside, at, box.YawDeg, layer)) return at;
                    }
            // 비뚤어진 상자로 어지럽다. 맨 위층의 덜 겹치는 곳에 얹는다.
            foreach (var shift in _wide)
            {
                var at = Clamp(truck.Lane, new Vector3(centre + shift.x, 0f, WorkMap.TruckBack + 0.45f + shift.y), box.YawDeg);
                at.y = LayerY(Layers - 1);
                if (Clear(inside, at, box.YawDeg, Layers - 1)) return at;
            }
            return new Vector3(centre, LayerY(Layers - 1), WorkMap.TruckBack + 0.45f);
        }

        // 트럭 밖으로 나가려는 상자를 짐칸으로 돌려보낸다. 들고 있던 사람의 손에서도 빠져나간다.
        public void BringBack(SimThing box)
        {
            var truck = Get(box.Home);
            if (truck == null) return;
            int who = box.Place == ThingPlace.Held ? box.Holder : box.Place == ThingPlace.Fly ? box.Thrower : -1;
            if (box.Place == ThingPlace.Held && who >= 0 && who < State.Players.Count)
            {
                var p = State.Players[who];
                HandSystem.Forget(p, box.Id);
                box.Position = p.Position + Vector3.up * 0.5f + AimSystem.Look(p.YawDeg, 0f) * 0.6f;
            }
            box.Place = ThingPlace.Floor;
            box.Velocity = Vector3.zero;
            _sim.Emit(SimEventType.FreightReturned, who, box);
            Slide(box, truck, DoorSpot(truck, box), 0.5f, 0.45f);
        }

        // 든 채로 트럭과 경사판을 벗어나거나 문이 닫히면 돌려보낸다.
        private void KeepFreight()
        {
            foreach (var thing in State.Things)
            {
                if (!thing.Foreign || InBed(thing)) continue;
                var truck = Get(thing.Home);
                if (truck == null) continue;
                bool leaving = !CanTouch(truck.Serial);
                if (thing.Place == ThingPlace.Held && thing.Holder >= 0 && thing.Holder < State.Players.Count)
                {
                    var p = State.Players[thing.Holder].Position;
                    leaving |= p.z < WorkMap.RampFoot - 0.35f || Mathf.Abs(p.x - WorkMap.LaneX(truck.Lane)) > WorkMap.BedHalf + 0.15f;
                }
                if (leaving) BringBack(thing);
            }
        }

        // ---------- 모양 계산 ----------

        // 가까운 순서로 늘어놓은 자리 옮기기
        private static Vector2[] Spiral(float radius, float step)
        {
            var list = new List<Vector2>();
            int n = Mathf.RoundToInt(radius / step);
            for (int z = -n; z <= n; z++) for (int x = -n; x <= n; x++) if (x * x + z * z <= n * n) list.Add(new Vector2(x, z));
            list.Sort((a, b) =>
            {
                int byRing = a.sqrMagnitude.CompareTo(b.sqrMagnitude);
                if (byRing != 0) return byRing;
                int byDepth = b.y.CompareTo(a.y);   // 같은 거리면 안쪽부터
                return byDepth != 0 ? byDepth : a.x.CompareTo(b.x);
            });
            var result = new Vector2[list.Count];
            for (int i = 0; i < result.Length; i++) result[i] = list[i] * step;
            return result;
        }

        // yaw만큼 돌아간 상자가 angle 방향으로 차지하는 반쪽 길이
        private static float Reach(float yaw, float angle)
        {
            float a = (yaw - angle) * Mathf.Deg2Rad;
            return WorkMap.BoxHalf * (Mathf.Abs(Mathf.Cos(a)) + Mathf.Abs(Mathf.Sin(a)));
        }

        private static bool Overlap(Vector3 a, float yawA, Vector3 b, float yawB)
        {
            float dx = b.x - a.x, dz = b.z - a.z;
            for (int i = 0; i < 4; i++)
            {
                float angle = (i < 2 ? yawA : yawB) + (i % 2) * 90f, r = angle * Mathf.Deg2Rad;
                if (Mathf.Abs(dx * Mathf.Sin(r) + dz * Mathf.Cos(r)) >= Reach(yawA, angle) + Reach(yawB, angle) - _slack) return false;
            }
            return true;
        }

        private static bool Covers(SimThing box, float x, float z)
        {
            float r = box.YawDeg * Mathf.Deg2Rad, dx = x - box.Position.x, dz = z - box.Position.z;
            return Mathf.Abs(dx * Mathf.Cos(r) - dz * Mathf.Sin(r)) <= WorkMap.BoxHalf + 0.01f && Mathf.Abs(dx * Mathf.Sin(r) + dz * Mathf.Cos(r)) <= WorkMap.BoxHalf + 0.01f;
        }

        public static float LayerY(int layer) => WorkMap.BedFloor + WorkMap.BoxHalf + layer * WorkMap.BoxSize;
        private static int LayerOf(SimThing box) => Mathf.RoundToInt((box.Position.y - LayerY(0)) / WorkMap.BoxSize);

        // 짐칸에 있거나 짐칸으로 움직이는 중인지
        public static bool InBed(SimThing thing) => thing.Place == ThingPlace.Truck || (thing.Place == ThingPlace.Toss && thing.Next == ThingPlace.Truck);

        private List<SimThing> Inside(int serial, SimThing except)
        {
            var list = new List<SimThing>();
            foreach (var thing in State.Things) if (thing != except && thing.Truck == serial && InBed(thing)) list.Add(thing);
            return list;
        }

        private static bool Clear(List<SimThing> inside, Vector3 at, float yaw, int layer)
        {
            foreach (var other in inside) if (LayerOf(other) == layer && Overlap(at, yaw, other.Position, other.YawDeg)) return false;
            return true;
        }

        private static bool Under(List<SimThing> inside, float x, float z, int layer)
        {
            foreach (var other in inside) if (LayerOf(other) == layer && Covers(other, x, z)) return true;
            return false;
        }

        // 가운데가 받쳐지거나, 마주 보는 두 모서리가 받쳐지면 서 있는다.
        private static bool Supported(List<SimThing> inside, Vector3 at, float yaw, int layer)
        {
            if (layer == 0) return true;
            if (Under(inside, at.x, at.z, layer - 1)) return true;
            var on = new bool[4];
            for (int i = 0; i < 4; i++)
            {
                float r = (yaw + 45f + i * 90f) * Mathf.Deg2Rad;
                on[i] = Under(inside, at.x + Mathf.Sin(r) * 0.4f, at.z + Mathf.Cos(r) * 0.4f, layer - 1);
            }
            return (on[0] && on[2]) || (on[1] && on[3]);
        }

        // 벽 안으로 맞춘다. 문 쪽으로는 삐져나올 수 있다(문에 걸린다).
        private static Vector3 Clamp(int lane, Vector3 at, float yaw)
        {
            float half = Reach(yaw, 0f), centre = WorkMap.LaneX(lane), side = WorkMap.BedHalf - half;
            at.x = centre + Mathf.Clamp(at.x - centre, -side, side);
            at.z = Mathf.Clamp(at.z, WorkMap.TruckBack + 0.1f, WorkMap.BedEnd - half);
            float inner = WorkMap.TruckBack + half + 0.02f;
            if (at.z < inner && at.z > inner - 0.15f) at.z = inner;   // 조금 삐져나오는 것은 안으로 넣어 준다
            return at;
        }

        private static bool SticksOut(Vector3 at, float yaw) => at.z - Reach(yaw, 0f) < WorkMap.TruckBack - 0.01f;

        // ---------- 쌓기 ----------

        // 플레이어가 point에 놓으면 어떻게 될지. 상태를 바꾸지 않는다. 35도 안으로 어긋나면 반듯하게 맞춘다(P-158). 상자는 네모라 90도마다 같다.
        public StackPlan Plan(SimThing thing, int lane, Vector3 point, float playerYaw)
        {
            float yaw = Fold(playerYaw);
            return PlanAt(thing, lane, point, Mathf.Abs(yaw) <= _sim.Tuning.SnapDeg ? 0f : yaw);
        }

        private static float Fold(float yaw) => Mathf.Repeat(yaw + 45f, 90f) - 45f;

        private bool Belongs(SimThing thing, SimTruck truck)
        {
            if (thing.Foreign) return thing.Home == truck.Serial;
            var order = thing.Type == ThingType.Box ? _sim.Orders.Get(thing.Order) : null;
            return order != null && order.Truck == truck.Serial;
        }

        private StackPlan PlanAt(SimThing thing, int lane, Vector3 point, float yaw)
        {
            var at = Clamp(lane, point, yaw);
            at.y = LayerY(0);
            var plan = new StackPlan { Outcome = StackOutcome.NoRoom, YawDeg = yaw, Position = at };
            var truck = At(lane);
            if (truck == null || !CanTouch(truck.Serial)) return plan;
            if (!Belongs(thing, truck))
            {
                plan.Outcome = StackOutcome.Rejected;
                return plan;
            }
            var inside = Inside(truck.Serial, thing);
            // 상자 위를 가리켰으면 그 위층부터 본다.
            int first = 0;
            for (int layer = 0; layer < Layers; layer++)
                if (Under(inside, at.x, at.z, layer) && point.y >= LayerY(layer) + WorkMap.BoxHalf - 0.12f) first = layer + 1;
            for (int layer = first; layer < Layers; layer++)
            {
                bool loose = false;
                foreach (var shift in _near)
                {
                    var spot = Clamp(lane, new Vector3(at.x + shift.x, 0f, at.z + shift.y), yaw);
                    spot.y = LayerY(layer);
                    if (!Clear(inside, spot, yaw, layer)) continue;
                    if (Supported(inside, spot, yaw, layer))
                    {
                        plan.Outcome = StackOutcome.Fits;
                        plan.Position = spot;
                        plan.Jams = SticksOut(spot, yaw);
                        return plan;
                    }
                    if (loose || !Any(inside, spot, yaw, layer - 1)) continue;
                    loose = true;
                    plan.Outcome = StackOutcome.Falls;
                    plan.Position = spot;
                }
                if (loose) return plan;
            }
            return plan;
        }

        private static bool Any(List<SimThing> inside, Vector3 at, float yaw, int layer)
        {
            foreach (var other in inside) if (LayerOf(other) == layer && Overlap(at, yaw, other.Position, other.YawDeg)) return true;
            return false;
        }

        // 든 상자를 놓는다. 놓을 자리가 없으면 false(손에 남는다).
        public bool Put(SimPlayer p, SimThing thing, int lane, Vector3 point)
        {
            var plan = Plan(thing, lane, point, p.YawDeg);
            if (plan.Outcome == StackOutcome.NoRoom) return false;
            Follow(thing, lane, plan, p.Id);
            return true;
        }

        // 던져서 짐칸 안에 멈췄다. 굴러온 각도 그대로 선다.
        public void Land(SimThing thing, int lane)
        {
            var plan = PlanAt(thing, lane, thing.Position + Vector3.down * WorkMap.BoxHalf, Fold(thing.YawDeg));
            bool full = plan.Outcome == StackOutcome.NoRoom;
            if (full) plan.Outcome = StackOutcome.Rejected;
            Follow(thing, lane, plan, -1, full);
        }

        private void Follow(SimThing thing, int lane, StackPlan plan, int playerId, bool full = false)
        {
            if (plan.Outcome == StackOutcome.Rejected)
            {
                if (thing.Foreign)
                {
                    BringBack(thing);
                    return;
                }
                // 번호가 다른 상자, 송장이 없는 상자, 상자가 아닌 것은 밖으로 튀어나온다(P-133)
                if (thing.Place != ThingPlace.Fly) thing.Position = new Vector3(WorkMap.LaneX(lane), LayerY(0), WorkMap.TruckBack + 0.5f);
                thing.Place = ThingPlace.Floor;
                Expel(thing, lane);
                _sim.Emit(SimEventType.TruckRejected, playerId, thing);
                _sim.Fail(playerId >= 0 ? playerId : thing.Thrower, full ? FailReason.TruckFull : thing.Type != ThingType.Box ? FailReason.TruckNotBox : thing.Order < 0 ? FailReason.TruckNoLabel : thing.Number == lane + 1 ? FailReason.TruckNoOrder : FailReason.TruckOtherNumber);
                return;
            }
            var truck = At(lane);
            bool flying = thing.Place == ThingPlace.Fly;
            thing.YawDeg = plan.YawDeg;
            if (plan.Outcome == StackOutcome.Falls) Topple(thing, truck, plan.Position);
            else if (flying) Slide(thing, truck, plan.Position, 0.12f, 0f);
            else Settle(thing, truck, plan.Position);
        }

        private void Settle(SimThing thing, SimTruck truck, Vector3 at)
        {
            thing.Place = ThingPlace.Truck;
            thing.Truck = truck.Serial;
            thing.Holder = -1;
            thing.Position = at;
            thing.Timer = 0f;
            thing.Loaded = false;
        }

        private void Slide(SimThing thing, SimTruck truck, Vector3 at, float seconds, float arc)
        {
            thing.Truck = truck.Serial;
            thing.Loaded = false;
            _sim.Things.Toss(thing, at, seconds, arc, ThingPlace.Truck);
        }

        // 받침이 모자라 무너진다. 짐칸 바닥의 가까운 빈 곳으로 떨어지고, 빈 곳이 없으면 밖으로 나간다.
        private void Topple(SimThing thing, SimTruck truck, Vector3 from)
        {
            Unload(thing);
            thing.Place = ThingPlace.Floor;
            thing.Position = from;
            float yaw = _sim.Things.Range(-40f, 40f);
            var inside = Inside(truck.Serial, thing);
            _sim.Emit(SimEventType.StackFell, -1, thing);
            foreach (var shift in _wide)
            {
                var spot = Clamp(truck.Lane, new Vector3(from.x + shift.x, 0f, from.z + shift.y), yaw);
                spot.y = LayerY(0);
                if (!Clear(inside, spot, yaw, 0)) continue;
                thing.YawDeg = yaw;
                Slide(thing, truck, spot, 0.4f, 0.12f);
                return;
            }
            Expel(thing, truck.Lane);
        }

        // 경사판 앞바닥으로 내보낸다.
        private void Expel(SimThing thing, int lane)
        {
            if (thing.Foreign)
            {
                BringBack(thing);
                return;
            }
            var at = new Vector3(WorkMap.LaneX(lane) + _sim.Things.Range(-0.6f, 0.6f), 0f, WorkMap.RampFoot - 0.6f - _sim.Things.Range(0f, 0.5f));
            thing.Truck = -1;
            thing.Loaded = false;
            thing.YawDeg = thing.Type == ThingType.Box ? _sim.Things.Range(360) : 0f;
            _sim.Things.Toss(thing, _sim.Things.RestPoint(thing, at), 0.7f, 0.5f, ThingPlace.Floor);
        }

        // 짐칸에서 하나를 뺐다. 받침을 잃은 위쪽 상자는 내려앉거나 무너진다.
        public void TakeOut(SimThing thing)
        {
            var truck = Get(thing.Truck);
            Unload(thing);
            thing.Truck = -1;
            if (truck == null) return;
            for (int layer = 1; layer < Layers; layer++)
                foreach (var top in Inside(truck.Serial, thing))
                {
                    if (LayerOf(top) != layer) continue;
                    var others = Inside(truck.Serial, thing);
                    others.Remove(top);
                    if (Supported(others, top.Position, top.YawDeg, layer)) continue;
                    int down = layer;
                    while (down > 0)
                    {
                        var below = top.Position;
                        below.y = LayerY(down - 1);
                        if (!Clear(others, below, top.YawDeg, down - 1)) break;
                        down--;
                        if (Supported(others, below, top.YawDeg, down)) break;
                    }
                    var rest = top.Position;
                    rest.y = LayerY(down);
                    Unload(top);
                    if (down < layer && Supported(others, rest, top.YawDeg, down)) Slide(top, truck, rest, 0.22f, -1f);
                    else Topple(top, truck, top.Position);
                }
        }

        private void Unload(SimThing thing)
        {
            var truck = Get(thing.Truck);
            if (truck != null && (truck.Stage == TruckStage.Horn || truck.Stage == TruckStage.Jammed)) truck.Stage = TruckStage.Loading;
            var order = _sim.Orders.Get(thing.Order);
            if (order != null && order.Stage == OrderStage.Loaded) order.Stage = OrderStage.Labeled;
            thing.Loaded = false;
        }

        // ---------- 빨강 AI ----------

        // 안쪽 줄부터 2층씩 채우고, 다 차면 3층에 얹는다. 다른 센터 상자 위에도 얹는다.
        private bool FindSpot(SimTruck truck, SimThing thing, out Vector3 at)
        {
            var inside = Inside(truck.Serial, thing);
            float centre = WorkMap.LaneX(truck.Lane);
            for (int pass = 0; pass < 2; pass++)
                for (float z = WorkMap.BedEnd - WorkMap.BoxHalf - 0.03f; z > WorkMap.TruckBack + WorkMap.BoxHalf; z -= 0.74f)
                    for (int layer = pass * 2; layer < (pass == 0 ? 2 : Layers); layer++)
                        for (int column = 0; column < 3; column++)
                        {
                            at = new Vector3(centre + (column - 1) * 0.8f, LayerY(layer), z);
                            if (Clear(inside, at, 0f, layer) && Supported(inside, at, 0f, layer)) return true;
                        }
            at = Vector3.zero;
            return false;
        }

        public bool HasRoom(int lane)
        {
            var truck = At(lane);
            return truck != null && CanTouch(truck.Serial) && FindSpot(truck, null, out _);
        }

        // 문턱에 삐뚤게 걸칠 자리. 바닥의 빈 곳부터 보고, 없으면 다른 센터 상자나 이미 실린 상자 위에 걸친다(P-221). 문에 걸리게 문턱 밖으로 삐져나온다.
        // 이미 걸릴 상자가 있으면 더 만들지 않는다. 고칠 것이 한 트럭에 하나면 된다.
        private bool FindCrooked(SimTruck truck, SimThing thing, out Vector3 at, out float yaw)
        {
            at = Vector3.zero;
            yaw = _sim.Things.Range(25f, 35f) * (_sim.Things.Range(2) == 0 ? -1f : 1f);
            if (Jams(truck)) return false;
            var inside = Inside(truck.Serial, thing);
            float centre = WorkMap.LaneX(truck.Lane), side = WorkMap.BedHalf - Reach(yaw, 90f), first = _sim.Things.Range(0f, side * 2f);
            const int tries = 16;
            for (int layer = 0; layer < Layers; layer++)
                for (int i = 0; i < tries; i++)
                {
                    float x = Mathf.Repeat(first + side * 2f * i / tries, side * 2f) - side;
                    at = new Vector3(centre + x, LayerY(layer), WorkMap.TruckBack + 0.15f);
                    if (Clear(inside, at, yaw, layer) && Supported(inside, at, yaw, layer)) return true;
                }
            return false;
        }

        // 경사판 앞에서 짐칸 안으로 던져 넣는다. 15%는 문턱에 삐뚤게 걸쳐 놓는다. 고치는 것은 플레이어의 몫이다(SYS-09 47번).
        public bool PutByWorker(SimThing thing, int lane, bool careful = false)
        {
            var truck = At(lane);
            if (truck == null || !Belongs(thing, truck) || !FindSpot(truck, thing, out var at)) return false;
            float yaw = 0f;
            if (!careful && State.Random.Next() < _sim.Tuning.CrookedChance)
            {
                if (FindCrooked(truck, thing, out var sill, out float crooked))
                {
                    at = sill;
                    yaw = crooked;
                }
            }
            thing.Position = new Vector3(WorkMap.LaneX(lane), 0.6f, WorkMap.RampFoot - 0.1f);
            thing.Place = ThingPlace.Floor;
            thing.YawDeg = yaw;
            Slide(thing, truck, at, 0.35f + (at.z - WorkMap.RampFoot) * 0.07f, 0.55f);
            return true;
        }

        // ---------- 문과 출발 ----------

        public void Step()
        {
            float dt = _sim.TickDt;
            KeepFreight();
            foreach (var thing in State.Things)
            {
                if (thing.Place != ThingPlace.Truck || thing.Loaded || thing.Foreign) continue;
                thing.Timer += dt;
                if (thing.Timer < _sim.Tuning.LoadedSeconds) continue;
                thing.Loaded = true;
                var order = _sim.Orders.Get(thing.Order);
                if (order != null) order.Stage = OrderStage.Loaded;
                _sim.Emit(SimEventType.BoxLoaded, -1, thing);
            }
            for (int i = State.Trucks.Count - 1; i >= 0; i--) StepTruck(State.Trucks[i], dt);
            if (State.Shift.Phase == ShiftPhase.Working) foreach (var truck in State.Trucks) Tally(truck);
            foreach (var p in State.Players) if (p.Cargo >= 0) StepCargo(p, dt);
        }

        // ---------- 짐칸에 탄 채 실려 가기(P-262) ----------

        // 문이 닫힌 짐칸에 남은 사람. AI는 짐칸에 들어가지 않는다(WorkGrid). 손에 든 것은 돌아와 넘어질 때 떨어뜨린다.
        private void RideOff(SimPlayer p, int lane)
        {
            p.Cargo = lane;
            p.CargoTime = 0f;
            p.Driving = true;
            p.Drive = 0;
            p.Position = p.LastPosition = WorkMap.OnTheRoad;
            p.Velocity = Vector3.zero;
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerRodeOff, PlayerId = p.Id, Id = lane });
        }

        private void StepCargo(SimPlayer p, float dt)
        {
            p.CargoTime += dt;
            var phase = State.Shift.Phase;
            bool working = phase == ShiftPhase.Working;
            if ((working || phase == ShiftPhase.Clearing) && p.CargoTime < _sim.Tuning.CargoSeconds) return;
            var truck = working ? At(p.Cargo) : null;
            if (truck != null)
            {
                // 같은 자리의 다음 트럭을 기다린다. 막 들어온 트럭은 자리에 설 때까지 기다린다.
                if (truck.Stage == TruckStage.Left && State.Shift.Arrived < State.Shift.Goal) return;
                if (truck.Stage == TruckStage.Loading && truck.Limit > 0f && truck.Limit - truck.TimeLeft < _parkSeconds) return;
            }
            bool ramp = truck != null && CanTouch(truck.Serial);
            // 더 올 트럭이 없거나 문이 닫혀 있거나 근무가 끝났으면 셔터 앞이다.
            var at = ramp ? WorkMap.RampTop(p.Cargo) : WorkMap.TruckStand(p.Cargo);
            at.x += (p.Id - 1.5f) * 0.45f;   // 함께 실려 간 사람과 겹치지 않는다
            p.Cargo = -1;
            p.Driving = false;
            p.Position = p.LastPosition = at;
            p.YawDeg = 180f;
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerRodeBack, PlayerId = p.Id, Id = -1, To = at, Amount = 180f });
            _sim.Slaps.Fall(p, Vector3.back * (ramp ? _rollOut : 1f));
        }

        private void StepTruck(SimTruck truck, float dt)
        {
            truck.Timer -= dt;
            var tuning = _sim.Tuning;
            if (TimeUp(truck, dt)) return;
            switch (truck.Stage)
            {
                case TruckStage.Loading:
                    if (State.Shift.Phase == ShiftPhase.Working && Full(truck)) Go(truck, TruckStage.Horn, tuning.HornSeconds, SimEventType.TruckHorn);
                    break;
                case TruckStage.Horn:
                    if (truck.Timer <= 0f) Go(truck, TruckStage.Closing, tuning.DoorSeconds, SimEventType.TruckClosing);
                    break;
                case TruckStage.Closing:
                    if (!truck.Counted && !truck.Late && Jams(truck) && truck.Timer <= tuning.DoorSeconds * 0.4f) Go(truck, TruckStage.Jammed, tuning.JamSeconds, SimEventType.TruckJammed);
                    else if (truck.Timer <= 0f) Leave(truck);
                    break;
                case TruckStage.Jammed:   // 종이 울린 뒤에는 다시 닫지 않는다. 세지 않을 트럭이 떠나는 것처럼 보인다
                    if (truck.Timer <= 0f && State.Shift.Phase == ShiftPhase.Working) Go(truck, TruckStage.Closing, tuning.DoorSeconds, SimEventType.TruckClosing);
                    break;
                case TruckStage.Left:
                    if (truck.Timer > 0f) break;
                    int lane = truck.Lane;
                    State.Trucks.Remove(truck);
                    if (State.Shift.Phase == ShiftPhase.Working) Arrive(lane);
                    break;
            }
        }

        private void Go(SimTruck truck, TruckStage stage, float seconds, SimEventType type)
        {
            truck.Stage = stage;
            truck.Timer = seconds;
            State.Events.Add(new SimEvent { Type = type, PlayerId = -1, Id = truck.Lane });
        }

        // 제한 시간을 센다. 다 되면 덜 찼어도 문을 닫고, 걸려 있던 상자는 밖으로 밀어낸다(P-261). 다 실려 경적을 울리거나 문을 닫던 트럭은 그대로 떠난다.
        private bool TimeUp(SimTruck truck, float dt)
        {
            if (truck.Limit <= 0f || truck.Late || truck.Stage == TruckStage.Left || State.Shift.Phase != ShiftPhase.Working) return false;
            float before = truck.TimeLeft;
            truck.TimeLeft = Mathf.Max(0f, before - dt);
            if (Soon(truck) && before > _sim.Tuning.TruckSoonSeconds) State.Events.Add(new SimEvent { Type = SimEventType.TruckSoon, PlayerId = -1, Id = truck.Lane });
            if (truck.TimeLeft > 0f || (truck.Stage != TruckStage.Loading && truck.Stage != TruckStage.Jammed)) return false;
            if (Full(truck) && !Jams(truck)) return false;   // 마지막 상자가 막 실렸다. 경적부터 울린다
            for (int i = 0; i < _mostPushed; i++)
            {
                var stuck = State.Things.Find(x => x.Truck == truck.Serial && InBed(x) && SticksOut(x.Position, x.YawDeg));
                if (stuck == null) break;
                TakeOut(stuck);
                Expel(stuck, truck.Lane);
            }
            truck.Late = true;
            Go(truck, TruckStage.Closing, _sim.Tuning.DoorSeconds, SimEventType.TruckClosing);
            return true;
        }

        // 곧 떠나는지. 떨림, 비상등, 주문 목록이 이 값을 따른다(P-262).
        public bool Soon(SimTruck truck) => truck.Limit > 0f && !truck.Late && truck.Stage != TruckStage.Left && truck.TimeLeft <= _sim.Tuning.TruckSoonSeconds;

        // 올 트럭이 모두 왔다가 떠났는지(P-263)
        public bool AllGone()
        {
            if (State.Shift.Arrived < State.Shift.Goal) return false;
            foreach (var truck in State.Trucks) if (truck.Stage != TruckStage.Left) return false;
            return true;
        }

        private bool Full(SimTruck truck) => LoadedCount(truck) >= _sim.Tuning.Orders(State.Shift.Number);

        private int LoadedCount(SimTruck truck)
        {
            int count = 0;
            foreach (var thing in State.Things) if (thing.Place == ThingPlace.Truck && thing.Truck == truck.Serial && thing.Loaded) count++;
            return count;
        }

        // 문 밖으로 삐져나온 상자가 있으면 문이 걸린다(P-133).
        private bool Jams(SimTruck truck)
        {
            foreach (var thing in State.Things) if (thing.Truck == truck.Serial && InBed(thing) && SticksOut(thing.Position, thing.YawDeg)) return true;
            return false;
        }

        private void Leave(SimTruck truck)
        {
            bool full = Full(truck);
            // 종이 울린 뒤에 떠나는 트럭은 CountClosing에서 이미 셌다
            if (State.Shift.Phase == ShiftPhase.Working)
            {
                Tally(truck);
                State.Shift.Golden += GoldenIn(truck);
            }
            State.Things.RemoveAll(x => InBed(x) && x.Truck == truck.Serial);
            State.Orders.RemoveAll(x => x.Truck == truck.Serial);   // 못 채운 주문은 트럭과 함께 사라진다
            RemoveFreight(truck.Serial);
            Go(truck, TruckStage.Left, _sim.Tuning.NextTruckSeconds, SimEventType.TruckLeft);
            foreach (var p in State.Players) if (p.Present && !p.Driving && !p.Seated && WorkMap.Inside(truck.Lane, p.Position)) RideOff(p, truck.Lane);
            if (full && !truck.Counted && State.Shift.Phase == ShiftPhase.Working) CountSent();
        }

        // 트럭과 함께 떠난다. 짐칸 밖에 남은 것도 없앤다.
        private void RemoveFreight(int serial)
        {
            for (int i = State.Things.Count - 1; i >= 0; i--)
                if (State.Things[i].Foreign && (serial < 0 || State.Things[i].Home == serial)) _sim.Things.Remove(State.Things[i]);
        }

        // 이 트럭에 실은 상자 수를 적는다. 떠난 트럭의 수는 바꾸지 않는다.
        private void Tally(SimTruck truck)
        {
            if (truck.Stage != TruckStage.Left && truck.Index < State.Shift.Loads.Count) State.Shift.Loads[truck.Index] = LoadedCount(truck);
        }

        private int GoldenIn(SimTruck truck)
        {
            int count = 0;
            foreach (var thing in State.Things)
                if (thing.Place == ThingPlace.Truck && thing.Truck == truck.Serial && thing.Loaded && _sim.Orders.Get(thing.Order)?.Golden == true) count++;
            return count;
        }

        private void CountSent() => State.Shift.Sent = Mathf.Min(State.Shift.Goal, State.Shift.Sent + 1);

        // 종이 울린다: 경적을 울리거나 문을 닫던 트럭은 바로 보낸 것으로 센다(P-220). 4분의 3을 채웠는지(P-263)가 종소리와 함께 정해져야 해서 문이 다 닫히기를 기다리지 않는다.
        // 삐져나온 상자에 걸렸거나 걸릴 트럭은 세지 않는다. 센 트럭은 치우는 동안 문을 닫고 떠난다.
        // 상자는 덜 찬 트럭에 실린 것도 센다(P-264).
        public void CountClosing()
        {
            foreach (var truck in State.Trucks)
            {
                Tally(truck);
                if (truck.Stage != TruckStage.Left) State.Shift.Golden += GoldenIn(truck);
                if ((truck.Stage != TruckStage.Horn && truck.Stage != TruckStage.Closing) || !Full(truck) || Jams(truck)) continue;
                truck.Counted = true;
                CountSent();
                if (truck.Stage == TruckStage.Horn) Go(truck, TruckStage.Closing, _sim.Tuning.DoorSeconds, SimEventType.TruckClosing);   // 그사이 상자를 뺄 수 없게 한다
            }
        }

        // 치우는 것이 끝나면 남은 트럭은 사라진다. 세는 것은 CountClosing에서 끝났다.
        public void Clear()
        {
            State.Things.RemoveAll(InBed);
            RemoveFreight(-1);
            State.Trucks.Clear();
        }
    }
}
