using UnityEngine;

namespace Assets.Scripts
{
    // 자판기, 음료 용기, 마시기와 음료의 효과(SYS-10). 주머니에 넣고 꺼내는 것은 HandSystem.Pocket이다.
    // 빨라지고 비틀거리는 것은 내 몸이 하는 일이라 화면(GameSession.WorkInput)이 남은 초를 읽어 적용한다.
    public sealed class VendorSystem
    {
        private readonly GameSim _sim;

        public VendorSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        public void Begin()
        {
            State.Vendors.Clear();
            for (int i = 0; i < WorkMap.VendorZ.Length; i++) State.Vendors.Add(new SimVendor());
        }

        // ---------- 뽑기 ----------

        // 불이 켜져 있으면 뽑는다. 꺼져 있으면 딸깍 소리만 난다(2~4번).
        public void Press(SimPlayer p, int index)
        {
            var vendor = State.Vendors[index];
            bool ready = vendor.Wait <= 0f;
            if (ready)
            {
                vendor.Wait = Tuning.VendorSeconds;
                vendor.Out = Tuning.VendorOutSeconds;
            }
            if (!ready) _sim.Fail(p.Id, FailReason.VendorWaiting);
            State.Events.Add(new SimEvent { Type = ready ? SimEventType.VendorPressed : SimEventType.VendorClicked, PlayerId = p.Id, Id = index });
        }

        private void Dispense(int index)
        {
            float luck = _sim.Things.Range(0f, 1f);
            var drink = luck < Tuning.CoffeeChance ? DrinkKind.Coffee : luck < Tuning.CoffeeChance + Tuning.BeerChance ? DrinkKind.Beer : DrinkKind.Soju;
            if (State.SojuNext) drink = DrinkKind.Soju;
            State.SojuNext = false;
            var from = new Vector3(WorkMap.VendorFront, 0.32f, WorkMap.VendorZ[index] - 0.12f);
            var can = _sim.Things.Create(ThingType.Can, GoodsKind.Carrot, ThingPlace.Floor, from);
            can.Drink = drink;
            can.YawDeg = _sim.Things.Range(360);
            _sim.Things.Toss(can, new Vector3(WorkMap.VendorFront + _sim.Things.Range(0.55f, 0.85f), WorkMap.CanHalf, from.z + _sim.Things.Range(-0.35f, 0.35f)), 0.5f, 0.05f, ThingPlace.Floor);
        }

        // ---------- 마시기 ----------

        public void Drink(SimPlayer p)
        {
            var can = _sim.Hands.Held(p);
            if (can == null || can.Type != ThingType.Can || p.Drinking > 0f) return;
            p.Drinking = Tuning.DrinkSeconds;
            p.Cigar = 0f;   // 물고 있던 담배는 사라진다(SYS-12 §7)
            _sim.Emit(SimEventType.DrinkStarted, p.Id, can);
        }

        private void Finish(SimPlayer p)
        {
            var can = _sim.Hands.Held(p);
            p.Drinking = 0f;
            if (can == null || can.Type != ThingType.Can) return;
            // 같은 효과가 겹치면 더 긴 쪽을 쓴다. 맥주와 소주는 같은 효과다(21번).
            if (can.Drink == DrinkKind.Coffee) p.Coffee = Mathf.Max(p.Coffee, Tuning.CoffeeSeconds);
            else p.Drunk = Mathf.Max(p.Drunk, can.Drink == DrinkKind.Beer ? Tuning.BeerSeconds : Tuning.SojuSeconds);
            can.Drink = can.IsSojuBottle ? DrinkKind.EmptySoju : can.IsCoffeeCan ? DrinkKind.EmptyCoffee : DrinkKind.Empty;
            p.Held = -1;
            can.Position = p.Position + Vector3.up * 0.6f;
            can.Place = ThingPlace.Floor;
            _sim.Things.Throw(can, can.Position, AimSystem.Look(p.YawDeg + 70f, 0f) * 1.2f + Vector3.up);
            _sim.Emit(SimEventType.DrinkFinished, p.Id, can);
        }

        // 어지러운 정도 0~1. 1초에 걸쳐 시작하고 1초에 걸쳐 가라앉는다(19번).
        public static float Dizzy(SimPlayer p) => p.Drunk > 0f ? Mathf.Min(Mathf.Clamp01(p.DrunkAge), Mathf.Clamp01(p.Drunk)) : 0f;

        // ---------- 한 틱 ----------

        public void Step()
        {
            float dt = _sim.TickDt;
            for (int i = 0; i < State.Vendors.Count; i++)
            {
                var vendor = State.Vendors[i];
                if (vendor.Wait > 0f) vendor.Wait -= dt;
                if (vendor.Out <= 0f) continue;
                vendor.Out -= dt;
                if (vendor.Out <= 0f) Dispense(i);
            }
            foreach (var p in State.Players)
            {
                if (!p.Present) continue;
                if (p.Coffee > 0f) p.Coffee -= dt;
                if (p.Drunk > 0f)
                {
                    p.Drunk -= dt;
                    p.DrunkAge += dt;
                }
                else p.DrunkAge = 0f;
                if (p.Drinking <= 0f) continue;
                p.Drinking -= dt;
                if (p.Drinking <= 0f) Finish(p);
            }
            Tidy(dt);
        }

        // 빈 캔과 빈 병은 5초 뒤에, 바닥의 음료는 8개를 넘으면 오래된 것부터 사라진다(13번, 16번).
        private void Tidy(float dt)
        {
            int count = 0;
            SimThing oldest = null;
            for (int i = State.Things.Count - 1; i >= 0; i--)
            {
                var thing = State.Things[i];
                if (thing.Type != ThingType.Can || thing.Place != ThingPlace.Floor) continue;
                if (thing.EmptyDrink)
                {
                    thing.Timer += dt;
                    if (thing.Timer >= Tuning.EmptyCanSeconds) _sim.Things.Remove(thing);
                    continue;
                }
                count++;
                if (oldest == null || thing.RestTick < oldest.RestTick) oldest = thing;
            }
            if (count > Tuning.FloorCans && oldest != null) _sim.Things.Remove(oldest);
        }
    }
}
