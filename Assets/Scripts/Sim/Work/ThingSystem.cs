using UnityEngine;

namespace Assets.Scripts
{
    // 물건·상자·송장의 자리와 움직임. 멈출 자리는 여기서 계산으로 정하고, 구르고 흔들리는 모습은 화면(WorkView)이 만든다(P-199).
    // Unity 물리를 쓰지 않으므로 모두의 판에서 같은 자리에 멈춘다.
    public sealed class ThingSystem
    {
        private const float _gravity = 14f;
        private const float _ceiling = 9f;
        private const float _paperGravity = 5f;
        public const float DigSeconds = 1.1f;   // 앞발 세 번으로 한 자리를 다 판다

        private readonly GameSim _sim;

        public ThingSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;

        // ---------- 만들기와 더미 ----------

        public SimThing Create(ThingType type, GoodsKind kind, ThingPlace place, Vector3 position)
        {
            var thing = new SimThing { Id = State.NextThingId++, Type = type, Kind = kind, Place = place, Position = position, RestTick = State.Tick };
            State.Things.Add(thing);
            return thing;
        }

        public void Remove(SimThing thing)
        {
            foreach (var p in State.Players)
            {
                HandSystem.Forget(p, thing.Id);
                if (p.Pocket == thing.Id) p.Pocket = -1;
            }
            var worker = _sim.Workers.Holding(thing);
            if (worker != null && worker.Held == thing.Id) worker.Held = -1;
            State.Things.Remove(thing);
        }

        // 일곱 가지를 열 개씩 섞어 70자리를 채운다.
        public void FillPile()
        {
            int kinds = GoodsKinds;
            var order = new int[WorkMap.PileSlots];
            for (int i = 0; i < order.Length; i++) order[i] = i % kinds;
            for (int i = order.Length - 1; i > 0; i--)
            {
                int j = Range(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }
            for (int slot = 0; slot < order.Length; slot++)
            {
                var thing = Create(ThingType.Goods, (GoodsKind)order[slot], ThingPlace.Pile, WorkMap.PileSlot(slot));
                SetPileSlot(thing, slot);
                thing.YawDeg = Range(360);
            }
        }

        public static int GoodsKinds => (int)GoodsKind.Sawdust + 1;

        // 톱밥이 두꺼운 위쪽 세 자리 중 무더기마다 다른 한 곳만 깊게 묻는다.
        private static void SetPileSlot(SimThing thing, int slot)
        {
            thing.Slot = slot;
            thing.Cover = slot < WorkMap.MoundSlots && slot == SawdustLayout.DeepSlot(slot / WorkMap.PerMound) ? 1f : 0f;
        }

        // 더미에 있거나 더미로 떨어지는 중인지.
        private static bool InPile(SimThing thing) => thing.Place == ThingPlace.Pile || (thing.Place == ThingPlace.Toss && thing.Next == ThingPlace.Pile);

        private SimThing AtSlot(int slot)
        {
            foreach (var thing in State.Things) if (thing.Slot == slot && InPile(thing)) return thing;
            return null;
        }

        // 빈 자리. 물건이 가장 적은 무더기의 위쪽부터 본다(SYS-09 15번). 없으면 -1.
        private int FreeSlot()
        {
            int best = -1, fewest = int.MaxValue;
            for (int mound = 0; mound < WorkMap.Mounds.Length; mound++)
            {
                int count = 0, free = -1;
                for (int k = 0; k < WorkMap.PerMound; k++)
                {
                    int slot = mound * WorkMap.PerMound + k;
                    if (AtSlot(slot) != null) count++;
                    else if (free < 0) free = slot;
                }
                if (free < 0 || count >= fewest) continue;
                fewest = count;
                best = free;
            }
            if (best >= 0) return best;
            for (int slot = WorkMap.MoundSlots; slot < WorkMap.PileSlots; slot++) if (AtSlot(slot) == null) return slot;
            return -1;
        }

        // 더미에서 하나가 빠졌다. 위쪽에 있던 것이 내려앉고(P-132), 조금 뒤 천장에서 하나가 떨어진다.
        private void LeavePile(int slot)
        {
            State.Shift.Refills.Add(_sim.Tuning.RefillSeconds);
            if (slot >= WorkMap.MoundSlots || slot % WorkMap.PerMound < WorkMap.UpperPerMound) return;
            var hole = WorkMap.PileSlot(slot);
            SimThing nearest = null;
            float best = float.MaxValue;
            int first = slot / WorkMap.PerMound * WorkMap.PerMound;
            for (int k = 0; k < WorkMap.UpperPerMound; k++)
            {
                var above = AtSlot(first + k);
                if (above == null || above.Place != ThingPlace.Pile || above.Buried) continue;
                float d = (above.Position - hole).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                nearest = above;
            }
            if (nearest == null) return;
            SetPileSlot(nearest, slot);
            Toss(nearest, hole, 0.35f, 0.08f, ThingPlace.Pile);
        }

        private void UpdateRefills()
        {
            var refills = State.Shift.Refills;
            for (int i = refills.Count - 1; i >= 0; i--)
            {
                refills[i] -= _sim.TickDt;
                if (refills[i] > 0f) continue;
                refills.RemoveAt(i);
                int slot = FreeSlot();
                if (slot < 0) continue;
                var to = WorkMap.PileSlot(slot);
                var thing = Create(ThingType.Goods, NextKind(), ThingPlace.Floor, new Vector3(to.x, _ceiling, to.z));
                SetPileSlot(thing, slot);
                thing.YawDeg = Range(360);
                Toss(thing, to, 1.1f, -1f, ThingPlace.Pile);
            }
        }

        // 묻혀서 당장 집을 수 없는 것은 재고에서 빼고 주문에 필요한 것부터 보충한다.
        private GoodsKind NextKind()
        {
            var counts = new int[GoodsKinds];
            foreach (var thing in State.Things) if (thing.Type == ThingType.Goods && InPile(thing) && thing.Cover <= 0f) counts[(int)thing.Kind]++;
            foreach (var order in State.Orders) if (order.Stage == OrderStage.Waiting && counts[(int)order.Kind] == 0) return order.Kind;
            int least = 0;
            for (int i = 1; i < counts.Length; i++) if (counts[i] < counts[least]) least = i;
            return (GoodsKind)least;
        }

        // ---------- 움직이기 ----------

        // 지금 보이는 자리. 움직이는 중이면 그 사이의 자리다.
        public static Vector3 Where(SimThing thing)
        {
            if (thing.Place == ThingPlace.Rail) return WorkMap.RailPoint(0f);
            if (thing.Place != ThingPlace.Toss) return thing.Position;
            float k = thing.Duration > 0f ? Mathf.Clamp01(thing.Time / thing.Duration) : 1f;
            var at = Vector3.Lerp(thing.From, thing.Position, k);
            if (thing.Arc >= 0f) at.y += thing.Arc * 4f * k * (1f - k);
            else at.y = Mathf.Lerp(thing.From.y, thing.Position.y, k * k);
            return at;
        }

        public void Toss(SimThing thing, Vector3 to, float seconds, float arc, ThingPlace next)
        {
            thing.From = Where(thing);
            thing.Position = to;
            thing.Time = 0f;
            thing.Duration = seconds;
            thing.Arc = arc;
            thing.Next = next;
            thing.Place = ThingPlace.Toss;
            thing.Holder = -1;
        }

        public void Throw(SimThing thing, Vector3 from, Vector3 velocity)
        {
            thing.Place = ThingPlace.Fly;
            thing.Position = from;
            thing.Velocity = velocity;
            thing.Holder = -1;
            thing.Slot = -1;
            thing.Truck = -1;
            thing.Timer = 0f;
            thing.Thrower = -1;
            thing.Smash = thing.Brittle = false;
        }

        private static float Radius(SimThing thing) => thing.Type == ThingType.Box ? WorkMap.BoxHalf : thing.Type == ThingType.Goods ? WorkMap.GoodsHalf : Bundle(thing) ? BundleHalf : thing.Type == ThingType.Can ? WorkMap.CanHalf : thing.Type == ThingType.Loot ? LootHalf : thing.Type == ThingType.Crowbar ? WorkMap.CrowbarHalf : thing.Type == ThingType.Sack ? thing.Size * 0.5f : 0.03f;
        public const float LootHalf = 0.12f, BundleHalf = 0.12f;
        public static bool Bundle(SimThing thing) => thing.Type == ThingType.Carton || thing.Type == ThingType.PaperPack || thing.Type == ThingType.Wrap;

        // 센터 밖에 두면 되돌려 놓는 것: 상자와 송장
        public static bool Paperwork(SimThing thing) => thing.Type == ThingType.Box || thing.Type == ThingType.Invoice;
        private static bool Odd(SimThing thing) => thing.Type == ThingType.Loot || thing.Type == ThingType.Crowbar || thing.Type == ThingType.Sack || thing.Type == ThingType.Tray;

        public void Step()
        {
            UpdateRefills();
            float dt = _sim.TickDt;
            for (int i = State.Things.Count - 1; i >= 0; i--)
            {
                var thing = State.Things[i];
                if (thing.Place == ThingPlace.Toss)
                {
                    thing.Time += dt;
                    if (thing.Time < thing.Duration) continue;
                    thing.Place = thing.Next;
                    Rested(thing);
                }
                else if (thing.Place == ThingPlace.Fly)
                {
                    // 세게 던진 것은 한 틱을 둘로 나눠 얇은 것을 뚫지 않게 한다.
                    int parts = thing.Velocity.sqrMagnitude > 64f ? 2 : 1;
                    for (int k = 0; k < parts && thing.Place == ThingPlace.Fly; k++) Fly(thing, dt / parts);
                }
            }
            PushBoxes();
            ComeHome(dt);
            TidyFloor();
        }

        private void Rested(SimThing thing)
        {
            thing.RestTick = State.Tick;
            thing.Timer = 0f;
            thing.Velocity = Vector3.zero;
        }

        // 던진 물건: 날고, 막는 것에 튕기고, 구르다 멈춘다. 레일 입구에 들어가면 올린 것으로 본다(SYS-09 17번).
        private void Fly(SimThing thing, float dt)
        {
            float radius = Radius(thing);
            bool paper = thing.Type == ThingType.Invoice;
            thing.Velocity.y -= (paper ? _paperGravity : _gravity) * dt;
            if (paper) thing.Velocity *= Mathf.Exp(-0.9f * dt);   // 종이는 팔랑거리며 천천히 떨어진다
            var p = thing.Position + thing.Velocity * dt;
            var v = thing.Velocity;
            if (paper && WorkMap.TrashMouth.Contains(p))
            {
                _sim.Printer.Trash(thing, thing.Thrower);   // 던져 넣어도 버려진다(75번)
                return;
            }
            foreach (var solid in WorkMap.Solids) Bounce(solid, radius, ref p, ref v);
            foreach (var fence in WorkMap.Fences) Bounce(fence, radius, ref p, ref v);
            if (!State.BarnOpen) Bounce(WorkMap.BarnDoor, radius, ref p, ref v);
            int lane = Dock(radius, ref p, ref v);
            // 다른 센터 상자는 문에 보이지 않는 막이 있는 것처럼 안으로 되튄다(P-216).
            const float sill = WorkMap.TruckBack + WorkMap.BoxHalf;
            if (thing.Foreign && thing.Position.z >= sill && p.z < sill)
            {
                p.z = sill;
                v.z = Mathf.Abs(v.z) * 0.3f;
            }
            if (p.x < -WorkMap.MapX || p.x > WorkMap.MapX) v.x = -v.x * 0.3f;
            if (p.z < WorkMap.MapBottom || p.z > WorkMap.MapTop) v.z = -v.z * 0.3f;
            bool touched = v != thing.Velocity;
            p.x = Mathf.Clamp(p.x, -WorkMap.MapX, WorkMap.MapX);
            p.z = Mathf.Clamp(p.z, WorkMap.MapBottom, WorkMap.MapTop);

            bool ramp = OnRamp(p);
            float ground = Surface(thing, p, lane, ramp, out var under);
            // 물건은 상자 위에 멈추지 않고, 상자는 바닥에서 2층까지만 얹힌다. 나머지는 옆으로 굴러 떨어진다.
            bool perch = under != null && lane < 0 && (thing.Type != ThingType.Box || under.Position.y > 0.6f);
            bool onGround = p.y <= ground + radius;
            if (onGround)
            {
                p.y = ground + radius;
                v.y = v.y < -1.2f ? -v.y * 0.35f : 0f;
                float slow = Mathf.Exp(-3.2f * dt);   // 떨어진 뒤 1~2m 구른다(DATA-04)
                v.x *= slow;
                v.z *= slow;
                if (ramp) v.z -= 6f * dt;   // 경사판에서는 아래로 구른다
                if (perch)
                {
                    float x = p.x - under.Position.x, z = p.z - under.Position.z, far = Mathf.Sqrt(x * x + z * z);
                    v.x += (far > 0.01f ? x / far : 1f) * 9f * dt;
                    v.z += (far > 0.01f ? z / far : 0f) * 9f * dt;
                }
            }
            if (thing.Smash && touched && _sim.Rail.Broken && Near(WorkMap.Scanner, p, radius + 0.1f))
            {
                _sim.Rail.Knock(thing.Thrower, RailSystem.Thrown);   // 물건을 던져서도 고친다(77번)
                if (!thing.Brittle) thing.Smash = false;
            }
            thing.Position = p;
            thing.Velocity = v;
            if (thing.Type == ThingType.Tray && (touched || onGround)) _sim.Cafe.Spill(thing, thing.Thrower);   // 던진 식판은 닿는 곳에서 엎어진다
            if (thing.Brittle && (touched || onGround))
            {
                Shatter(thing);
                return;
            }
            if (v.y <= 0f && _sim.Pack.Catch(thing)) return;   // 빈 박스에 들어갔거나 튕겨 나왔다
            thing.YawDeg += new Vector2(v.x, v.z).magnitude * 60f * dt;

            if (thing.Foreign && onGround && (lane < 0 || p.z < WorkMap.TruckBack))
            {
                _sim.Trucks.BringBack(thing);
                return;
            }
            if (!Odd(thing) && !thing.Foreign && WorkMap.RailIn.Contains(p) && v.y <= 0f && _sim.State.Shift.Phase == ShiftPhase.Working)
            {
                if (thing.Brittle) Shatter(thing);
                else _sim.Rail.Put(thing);
                return;
            }
            if (!onGround || ramp || perch || v.y != 0f || v.x * v.x + v.z * v.z > 0.12f) return;
            if (lane >= 0 && p.z > WorkMap.TruckBack)
            {
                _sim.Trucks.Land(thing, lane);
                return;
            }
            thing.Place = ThingPlace.Floor;
            Rested(thing);
        }

        private static bool Near(Bounds area, Vector3 p, float margin)
        {
            area.Expand(margin * 2f);
            return area.Contains(p);
        }

        // 취급 주의 물건이 깨졌다(80번). 상자 안에서 깨지면 상자와 송장도 못 쓰고, 주문은 처음으로 돌아간다.
        public void Shatter(SimThing thing)
        {
            var order = thing.Type == ThingType.Box ? _sim.Orders.Get(thing.Order) : null;
            if (order != null) order.Stage = OrderStage.Waiting;
            State.Events.Add(new SimEvent { Type = SimEventType.GoodsBroke, PlayerId = thing.Thrower, Id = thing.Id, Amount = (int)thing.Kind, Key = thing.Type == ThingType.Box ? "Box" : null, To = thing.Position });
            Remove(thing);
        }

        // 셔터 자리: 문이 열린 짐칸이면 그 안의 벽과 천장에서 튕기고 자리 번호를 돌려준다. 아니면 셔터 앞에서 튕기고 -1.
        private int Dock(float radius, ref Vector3 p, ref Vector3 v)
        {
            if (p.x < WorkMap.DockLeft || p.x > WorkMap.DockRight || p.z < WorkMap.DockFront - radius) return -1;
            int lane = _sim.Trucks.OpenLane(p.x);
            if (lane < 0 || p.y < WorkMap.BedFloor - 0.3f || p.y > WorkMap.BedFloor + WorkMap.BedHeight + 0.2f)
            {
                p.z = WorkMap.DockFront - radius;
                v.z = -Mathf.Abs(v.z) * 0.35f;
                return -1;
            }
            float centre = WorkMap.LaneX(lane), side = WorkMap.BedHalf - radius, end = WorkMap.BedEnd - radius, top = WorkMap.BedFloor + WorkMap.BedHeight - radius;
            if (p.x < centre - side) { p.x = centre - side; v.x = Mathf.Abs(v.x) * 0.35f; }
            if (p.x > centre + side) { p.x = centre + side; v.x = -Mathf.Abs(v.x) * 0.35f; }
            if (p.z > end) { p.z = end; v.z = -Mathf.Abs(v.z) * 0.3f; }
            if (p.y > top) { p.y = top; v.y = -Mathf.Abs(v.y) * 0.3f; }
            return lane;
        }

        private bool OnRamp(Vector3 p)
        {
            if (p.z < WorkMap.RampFoot || p.z >= WorkMap.TruckBack) return false;
            int lane = _sim.Trucks.OpenLane(p.x);
            return lane >= 0 && Mathf.Abs(p.x - WorkMap.LaneX(lane)) < WorkMap.RampHalf;
        }

        // 날아온 것이 닿는 면의 높이: 짐칸 바닥, 경사판, 쌓인 상자, 무더기, 바닥
        private float Surface(SimThing thing, Vector3 p, int lane, bool ramp, out SimThing under)
        {
            under = null;
            float height = Ground(p);
            if (lane >= 0 && p.z >= WorkMap.TruckBack) height = WorkMap.BedFloor;
            else if (ramp) height = WorkMap.BedFloor * (p.z - WorkMap.RampFoot) / (WorkMap.TruckBack - WorkMap.RampFoot);
            if (thing.Type == ThingType.Invoice) return height;
            float bottom = p.y - Radius(thing) + 0.2f;
            foreach (var other in State.Things)
            {
                if (other == thing || other.Type != ThingType.Box || (other.Place != ThingPlace.Truck && other.Place != ThingPlace.Floor && other.Place != ThingPlace.Table)) continue;
                float top = other.Position.y + WorkMap.BoxHalf;
                if (top <= height || top > bottom || Flat(other.Position, p) >= 0.45f) continue;
                height = top;
                under = other;
            }
            return height;
        }

        // 바닥의 높이. 무더기 위에 떨어지면 비탈을 따라 놓인다.
        private static float Ground(Vector3 p) => SawdustLayout.Height(p.x, p.z);

        private static void Bounce(Bounds solid, float radius, ref Vector3 p, ref Vector3 v)
        {
            solid.Expand(radius * 2f);
            if (!solid.Contains(p)) return;
            Vector3 min = solid.min, max = solid.max;
            float left = p.x - min.x, right = max.x - p.x, back = p.z - min.z, front = max.z - p.z, top = max.y - p.y;
            float least = Mathf.Min(Mathf.Min(Mathf.Min(left, right), Mathf.Min(back, front)), top);
            const float keep = 0.35f;
            if (least == top)
            {
                // 위에 얹히면 멈추지 않고 옆으로 굴러 내려온다.
                p.y = max.y;
                v.y = Mathf.Abs(v.y) * keep;
                if (max.x - min.x > (max.z - min.z) * 3f)
                {
                    if (Mathf.Abs(v.z) < 1.2f) v.z = p.z < solid.center.z ? -1.2f : 1.2f;   // 가로로 긴 울타리는 앞뒤로
                }
                else if (Mathf.Abs(v.x) < 1.2f) v.x = p.x < solid.center.x ? -1.2f : 1.2f;
            }
            else if (least == left) { p.x = min.x; v.x = -Mathf.Abs(v.x) * keep; }
            else if (least == right) { p.x = max.x; v.x = Mathf.Abs(v.x) * keep; }
            else if (least == back) { p.z = min.z; v.z = -Mathf.Abs(v.z) * keep; }
            else { p.z = max.z; v.z = Mathf.Abs(v.z) * keep; }
        }

        // ---------- 바닥의 상자 ----------

        // from 근처의 바닥에 내려놓을 자리. 상자는 다른 상자 위에 2층까지 얹힌다.
        public Vector3 RestPoint(SimThing thing, Vector3 at)
        {
            float half = thing.Type == ThingType.Box ? WorkMap.BoxHalf : thing.Type == ThingType.Goods ? WorkMap.GoodsHalf : Bundle(thing) ? BundleHalf : thing.Type == ThingType.Can ? WorkMap.CanHalf : thing.Type == ThingType.Loot ? LootHalf : thing.Type == ThingType.Crowbar ? WorkMap.CrowbarHalf : thing.Type == ThingType.Sack ? thing.Size * 0.5f : 0.02f;
            var rest = new Vector3(at.x, Ground(at) + half, at.z);
            if (thing.Type != ThingType.Box) return rest;
            foreach (var other in State.Things)
            {
                if (other == thing || !LowBox(other) || Flat(other.Position, at) > 0.5f || Above(other, thing) != null) continue;
                return new Vector3(Mathf.Lerp(at.x, other.Position.x, 0.6f), WorkMap.BoxHalf + WorkMap.BoxSize, Mathf.Lerp(at.z, other.Position.z, 0.6f));
            }
            return rest;
        }

        public static float Flat(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x, z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }

        // 바닥에 있거나 바닥으로 가는 상자
        public static bool OnFloor(SimThing thing) => thing.Type == ThingType.Box && (thing.Place == ThingPlace.Floor || (thing.Place == ThingPlace.Toss && thing.Next == ThingPlace.Floor));
        public static bool LowBox(SimThing thing) => OnFloor(thing) && thing.Position.y < 0.6f;

        // low 위에 얹힌 상자
        public SimThing Above(SimThing low, SimThing except)
        {
            foreach (var thing in State.Things)
                if (thing != except && thing != low && OnFloor(thing) && thing.Position.y > 0.6f && Flat(thing.Position, low.Position) < 0.5f) return thing;
            return null;
        }

        // 걷거나 달리다 상자에 닿으면 상자만 밀린다(SYS-09 20번). 위에 얹힌 상자도 같이 간다.
        private void PushBoxes()
        {
            foreach (var p in State.Players) if (p.Present && p.Position.y < 0.6f) PushFrom(p.Position, p.YawDeg);
            foreach (var w in State.Workers) if (w.Path.Count > 0) PushFrom(w.Position, w.YawDeg);
        }

        private void PushFrom(Vector3 body, float yaw)
        {
            const float touch = WorkMap.BodyRadius + 0.38f;
            foreach (var box in State.Things)
            {
                if (box.Type != ThingType.Box || box.Place != ThingPlace.Floor || box.Position.y > 0.6f) continue;
                float d = Flat(box.Position, body);
                if (d >= touch) continue;
                var way = d > 0.01f ? new Vector3(box.Position.x - body.x, 0f, box.Position.z - body.z) / d : AimSystem.Look(yaw, 0f);
                var to = body + way * touch;
                to.y = box.Position.y;
                if (Blocked(to, WorkMap.BoxHalf)) continue;   // 벽에 닿은 상자는 그대로 둔다. 플레이어는 지나간다
                var top = Above(box, null);
                if (top != null && top.Place == ThingPlace.Floor) top.Position += to - box.Position;
                box.Position = to;
            }
        }

        // 막는 것 안인지. 바닥에 놓을 자리를 볼 때 쓴다.
        public static bool Blocked(Vector3 at, float half)
        {
            foreach (var solid in WorkMap.Solids)
            {
                var wide = solid;
                wide.Expand(half * 2f);
                if (wide.Contains(at)) return true;
            }
            foreach (var fence in WorkMap.Fences)
            {
                var wide = fence;
                wide.Expand(half * 2f);
                if (wide.Contains(at)) return true;
            }
            var dock = WorkMap.Dock;
            dock.Expand(half * 2f);
            return dock.Contains(at);
        }

        // ---------- 집어 갔을 때 ----------

        // 있던 곳에서 뺀다. 집은 사람의 손에 들어가기 직전에 부른다.
        public void TakeAway(SimThing thing)
        {
            if (InPile(thing) && thing.Slot >= 0)
            {
                int slot = thing.Slot;
                thing.Slot = -1;
                LeavePile(slot);
            }
            else if (TruckSystem.InBed(thing)) _sim.Trucks.TakeOut(thing);
            else if (LowBox(thing))
            {
                var top = Above(thing, null);   // 밑의 상자를 빼면 위의 상자가 내려앉는다
                if (top != null) Toss(top, new Vector3(top.Position.x, WorkMap.BoxHalf, top.Position.z), 0.25f, -1f, ThingPlace.Floor);
            }
            thing.Slot = -1;
            thing.Cover = 0f;
            thing.Timer = 0f;
        }

        // ---------- 치우기 ----------

        // 상자나 송장을 센터 밖에 두면 10초 뒤, 물건·상자·송장이 벽이나 기계에 끼면 2초 뒤 제자리로 돌아온다(SYS-09 §7).
        private void ComeHome(float dt)
        {
            bool trucks = State.Trucks.Count > 0;
            for (int i = State.Things.Count - 1; i >= 0; i--)
            {
                var thing = State.Things[i];
                bool goods = thing.Type == ThingType.Goods;
                if ((!goods && !Paperwork(thing)) || thing.Place != ThingPlace.Floor) continue;
                bool inside = WorkMap.InHall(thing.Position), stuck = inside && WorkMap.OutOfReach(thing.Position, trucks);
                if (stuck ? false : inside || goods)
                {
                    thing.Timer = 0f;
                    continue;
                }
                thing.Timer += dt;
                if (thing.Timer < (stuck ? 2f : _sim.Tuning.OutsideSeconds)) continue;
                thing.Timer = 0f;
                if (goods) ReturnToPile(thing);
                else if (thing.Type == ThingType.Invoice) _sim.Printer.Fall(thing);
                else
                {
                    // 상자는 포장 테이블 오른쪽 바닥으로
                    thing.Position = WorkMap.TableBack(2) + Vector3.up * 2.5f;
                    var at = new Vector3(-7.9f + Range(-0.3f, 0.5f), 0f, Range(5.2f, 9.6f));
                    Toss(thing, RestPoint(thing, at), 0.6f, -1f, ThingPlace.Floor);
                }
            }
        }

        // 바닥에 남는 수(16번, 74번): 물건은 15개까지이고 넘으면 오래된 것부터 더미로 돌아간다. 송장은 50장, 접힌 박스 낱장은 20장, 박스 묶음·종이·뽁뽁이는 6개씩이고 넘으면 오래된 것부터 사라진다.
        private void TidyFloor()
        {
            var goods = Oldest(ThingType.Goods, _sim.Tuning.FloorGoods);
            if (goods != null)
            {
                int slot = FreeSlot();
                if (slot >= 0) goods.Position = new Vector3(WorkMap.PileSlot(slot).x, _ceiling, WorkMap.PileSlot(slot).z);
                ReturnToPile(goods);
            }
            Drop(Oldest(ThingType.Invoice, _sim.Tuning.FloorPapers));
            Drop(Oldest(ThingType.Carton, _bundles));
            Drop(OldSheet());
            Drop(Oldest(ThingType.PaperPack, _bundles));
            Drop(Oldest(ThingType.Wrap, _bundles));
            Drop(Oldest(ThingType.Tray, _sim.Tuning.FloorTrays));
        }

        private const int _bundles = 6;

        private void Drop(SimThing thing)
        {
            if (thing != null) Remove(thing);
        }

        // 바닥에 most개보다 많으면 가장 오래된 것. 아니면 null.
        private SimThing Oldest(ThingType type, int most)
        {
            int count = 0;
            SimThing oldest = null;
            foreach (var thing in State.Things)
            {
                if (thing.Type != type || thing.Loose || thing.Place != ThingPlace.Floor) continue;
                count++;
                if (oldest == null || thing.RestTick < oldest.RestTick) oldest = thing;
            }
            return count > most ? oldest : null;
        }

        // 바닥의 낱장이 모두 20장을 넘으면 가장 오래된 것(88번). 아니면 null.
        private SimThing OldSheet()
        {
            int count = 0;
            SimThing oldest = null;
            foreach (var thing in State.Things)
            {
                if (!thing.Loose || thing.Place != ThingPlace.Floor) continue;
                count += thing.Count;
                if (oldest == null || thing.RestTick < oldest.RestTick) oldest = thing;
            }
            return count > _sim.Tuning.FloorCartons ? oldest : null;
        }

        // 더미의 빈 자리로 보낸다. 자리가 없으면 사라진다.
        public void ReturnToPile(SimThing thing)
        {
            thing.Checked = false;
            int slot = FreeSlot();
            if (slot < 0)
            {
                Remove(thing);
                return;
            }
            if (State.Shift.Refills.Count > 0) State.Shift.Refills.RemoveAt(State.Shift.Refills.Count - 1);   // 돌아온 만큼 천장에서 덜 떨어진다
            bool drop = thing.Position.y > 5f;
            var to = WorkMap.PileSlot(slot);
            Toss(thing, to, drop ? 1.1f : 0.8f, drop ? -1f : 1.6f, ThingPlace.Pile);
            SetPileSlot(thing, slot);
        }

        // 0 이상 max 미만의 정수. 판의 난수를 쓴다.
        public int Range(int max) => Mathf.Min(max - 1, (int)(State.Random.Next() * max));
        public float Range(float from, float to) => from + (to - from) * (float)State.Random.Next();
    }
}
