using UnityEngine;

namespace Assets.Scripts
{
    // 포장 테이블, 박스 묶음, 뽁뽁이, 채울 것의 더미(SYS-09 21번, 78~81번. P-234, P-235). 순서는 박스, 물건, 뽁뽁이, 송장이다.
    public sealed class PackSystem
    {
        private readonly GameSim _sim;

        public PackSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        public void Begin()
        {
            State.Table.Clear();
            for (int i = 0; i < WorkMap.TableSlots; i++) State.Table.Add(new SimTableSlot());
            State.CartonStock = State.PaperStock = Tuning.PileBundles;
        }

        // 근무가 끝났다. 테이블을 비운다(5번).
        public void Clear()
        {
            foreach (var slot in State.Table) slot.Open = slot.Wrap = false;
            State.SpareCartons = 0;
            State.Shift.NoCarton = 0f;
        }

        // 이 자리에 놓였거나 놓이는 중인 상자
        public SimThing BoxAt(int slot)
        {
            foreach (var thing in State.Things)
                if (thing.Type == ThingType.Box && thing.Slot == slot && (thing.Place == ThingPlace.Table || (thing.Place == ThingPlace.Toss && thing.Next == ThingPlace.Table))) return thing;
            return null;
        }

        public void Step()
        {
            float dt = _sim.TickDt;
            Restock(ref State.CartonStock, ref State.CartonRestock, dt);
            Restock(ref State.PaperStock, ref State.PaperRestock, dt);
            bool any = false, room = false;
            for (int i = 0; i < State.Table.Count; i++)
            {
                var slot = State.Table[i];
                if (!slot.Open && BoxAt(i) == null)
                {
                    if (State.SpareCartons > 0) Unfold(i);   // 남은 박스는 자리가 나면 저절로 펴진다
                    else room = true;
                }
                any |= slot.Open;
            }
            State.Shift.NoCarton = State.Shift.Phase == ShiftPhase.Working && room && !any ? State.Shift.NoCarton + dt : 0f;
        }

        private void Restock(ref int stock, ref float timer, float dt)
        {
            if (stock > 0) return;
            if (timer <= 0f) timer = Tuning.RestockSeconds;
            timer -= dt;
            if (timer > 0f) return;
            timer = 0f;
            stock = Tuning.PileBundles;
        }

        private void Unfold(int index)
        {
            State.SpareCartons--;
            State.Table[index].Open = true;
            State.Table[index].Wrap = false;
            State.Events.Add(new SimEvent { Type = SimEventType.CartonOpened, PlayerId = -1, Id = index, To = WorkMap.TableSlot(index) });
        }

        // ---------- 채울 것 ----------

        // 더미에서 하나 꺼낸다. 뽁뽁이는 떨어지지 않는다. 없으면 null.
        public SimThing TakeBundle(ThingType type)
        {
            if (type == ThingType.Carton && --State.CartonStock < 0)
            {
                State.CartonStock = 0;
                return null;
            }
            if (type == ThingType.PaperPack && --State.PaperStock < 0)
            {
                State.PaperStock = 0;
                return null;
            }
            var at = type == ThingType.Carton ? WorkMap.CartonPile : type == ThingType.PaperPack ? WorkMap.PaperPile : WorkMap.WrapPile;
            var thing = _sim.Things.Create(type, GoodsKind.Carrot, ThingPlace.Floor, at.center);
            thing.Count = type == ThingType.Carton ? Tuning.BundleSheets : 0;
            return thing;
        }

        // 든 것을 제 더미에 도로 놓는다.
        public void PutBack(SimThing thing)
        {
            if (thing.Type == ThingType.Carton && thing.Count >= Tuning.BundleSheets) State.CartonStock = Mathf.Min(Tuning.PileBundles, State.CartonStock + 1);
            if (thing.Type == ThingType.PaperPack) State.PaperStock = Mathf.Min(Tuning.PileBundles, State.PaperStock + 1);
            _sim.Things.Remove(thing);
        }

        // 박스 묶음을 테이블에 올린다. 올려 둔 것이 한 묶음 넘게 쌓이지는 않는다.
        public bool PutCartons(SimThing bundle)
        {
            if (State.SpareCartons >= Tuning.BundleSheets) return false;
            State.SpareCartons += bundle.Count;
            _sim.Things.Remove(bundle);
            return true;
        }

        // ---------- 포장 ----------

        // 든 것을 이 자리에 놓을 수 없는 까닭. 놓을 수 있으면 None이다. 규칙과 화면이 같이 쓴다.
        public FailReason Why(SimThing held, int index)
        {
            var slot = State.Table[index];
            var box = BoxAt(index);
            switch (held.Type)
            {
                case ThingType.Goods:
                    if (!held.Checked && Tuning.MustInspect) return FailReason.NotInspected;
                    return slot.Open ? FailReason.None : box != null ? FailReason.SlotFilled : FailReason.NoCarton;
                case ThingType.Carton: return State.SpareCartons >= Tuning.BundleSheets ? FailReason.CartonsLeft : FailReason.None;
                case ThingType.Wrap:
                    if (box != null) return box.Order >= 0 ? FailReason.AlreadyLabeled : box.Wrapped ? FailReason.AlreadyWrapped : FailReason.None;
                    return !slot.Open ? FailReason.NoCarton : slot.Wrap ? FailReason.AlreadyWrapped : FailReason.None;
                case ThingType.Box: return box != null ? FailReason.SlotFilled : FailReason.None;
                default: return box != null && box.Order >= 0 ? FailReason.AlreadyLabeled : FailReason.LabelNeedsGoods;   // 송장
            }
        }

        // 이 물건을 이 자리의 빈 박스에 넣을 수 있는지
        public bool Fits(SimThing goods, int index) => goods.Type == ThingType.Goods && (goods.Checked || !Tuning.MustInspect) && index >= 0 && index < State.Table.Count && State.Table[index].Open;

        // 빈 박스에 물건을 넣는다. 박스는 물건이 든 상자가 된다(78번).
        public bool PutGoods(SimThing goods, int index, int playerId)
        {
            if (!Fits(goods, index)) return false;
            var slot = State.Table[index];
            goods.Type = ThingType.Box;
            goods.Wrapped = slot.Wrap;
            goods.Checked = goods.Smash = goods.Brittle = false;
            goods.Order = -1;
            slot.Open = slot.Wrap = false;
            Settle(goods, index);
            _sim.Emit(SimEventType.GoodsPacked, playerId, goods);
            return true;
        }

        private static void Settle(SimThing box, int index)
        {
            box.Place = ThingPlace.Table;
            box.Slot = index;
            box.Holder = -1;
            box.Position = WorkMap.TableSlot(index);
            box.Velocity = Vector3.zero;
            box.YawDeg = 0f;
            box.Timer = 0f;
        }

        // 들고 나갔던 상자를 테이블에 다시 올린다. 빈 박스가 있던 자리면 그 박스는 접어서 남은 박스에 더한다.
        public bool PutBox(SimThing box, int index)
        {
            if (box.Foreign || BoxAt(index) != null) return false;
            var slot = State.Table[index];
            if (slot.Open) State.SpareCartons++;
            slot.Open = slot.Wrap = false;
            Settle(box, index);
            return true;
        }

        // 뽁뽁이를 넣는다. 물건보다 먼저 넣어도 된다(79번).
        public bool PutWrap(SimThing wrap, int index, int playerId)
        {
            var slot = State.Table[index];
            var box = BoxAt(index);
            if (box != null ? box.Wrapped || box.Order >= 0 : !slot.Open || slot.Wrap) return false;
            if (box != null) box.Wrapped = true;
            else slot.Wrap = true;
            _sim.Things.Remove(wrap);
            State.Events.Add(new SimEvent { Type = SimEventType.WrapAdded, PlayerId = playerId, Id = index, To = WorkMap.TableSlot(index) });
            return true;
        }

        // 던져 넣은 물건. 깨지기로 정해진 것은 깨지고, 못 들어가는 것은 튕겨 나온다.
        public bool Catch(SimThing goods)
        {
            if (goods.Type != ThingType.Goods) return false;
            for (int i = 0; i < State.Table.Count; i++)
            {
                if (!State.Table[i].Open) continue;
                var mouth = WorkMap.TableSlot(i);
                if (Mathf.Abs(goods.Position.x - mouth.x) > 0.42f || Mathf.Abs(goods.Position.z - mouth.z) > 0.42f || goods.Position.y > 1.1f) continue;
                if (goods.Brittle)
                {
                    _sim.Things.Shatter(goods);   // 박스에 던져 넣어도 깨질 수 있다
                    return true;
                }
                if (PutGoods(goods, i, goods.Thrower)) return true;
                _sim.Fail(goods.Thrower, Why(goods, i));
                goods.Position = new Vector3(goods.Position.x, 1.12f, goods.Position.z);
                goods.Velocity = new Vector3(1.6f, 2.2f, 0f);
                return true;
            }
            return false;
        }
    }
}
