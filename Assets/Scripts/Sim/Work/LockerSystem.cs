using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 빠루와 사물함 털기(SYS-11). 곡식창고의 문을 따고 꺼내는 것도 여기서 한다(SYS-14). 빠루를 휘두르는 것은 SlapSystem, 들켜서 쫓기는 것은 ChaseSystem이 맡는다.
    public sealed class LockerSystem
    {
        private readonly GameSim _sim;

        public LockerSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        public void Begin()
        {
            State.Lockers.Clear();
            for (int i = 0; i < WorkMap.AllLockers; i++) State.Lockers.Add(new SimLocker());
        }

        public bool IsOpen(int index) => index >= 0 && index < State.Lockers.Count && State.Lockers[index].Open;

        // 아직 이기지 못한 보스의 사물함. 잠겨 있어 빠루로도 열지 못한다.
        public bool Sealed(int index) => index >= WorkMap.LockerCount && _sim.Staff.Owner(index) == null;

        // 사물함에 든 것. 없으면 null.
        public SimThing Inside(int index)
        {
            foreach (var thing in State.Things) if (thing.Place == ThingPlace.Locker && thing.Slot == index) return thing;
            return null;
        }

        // from부터 count곳 가운데 지난번(last)과 다른 자리
        private int NextSpot(int last, int from, int count)
        {
            if (last < 0) return from + _sim.Things.Range(count);
            int spot = from + _sim.Things.Range(count - 1);
            return spot >= last ? spot + 1 : spot;
        }

        // ---------- 쉬는 시간과 근무의 시작 ----------

        // 사물함이 모두 닫히고 서너 칸에 물건이 생긴다. 빠루는 센터 안에 하나, 밖에 하나 새 자리에 놓인다(P-218). 안 가져간 것과 바닥의 잡동사니는 사라진다.
        public void BeginBreak()
        {
            for (int i = State.Things.Count - 1; i >= 0; i--)
            {
                var thing = State.Things[i];
                bool kept = thing.Place == ThingPlace.Held || thing.Place == ThingPlace.Pocket;
                if (thing.Type == ThingType.Crowbar || (thing.Type == ThingType.Loot && !kept)) _sim.Things.Remove(thing);
            }
            State.CrowbarRoom = NextSpot(State.CrowbarRoom, 0, WorkMap.CrowbarRooms);
            State.CrowbarYard = NextSpot(State.CrowbarYard, WorkMap.CrowbarRooms, WorkMap.CrowbarSpots.Length - WorkMap.CrowbarRooms);
            PlaceCrowbar(WorkMap.CrowbarSpots[State.CrowbarRoom], State.CrowbarRoom);
            PlaceCrowbar(WorkMap.CrowbarSpots[State.CrowbarYard], State.CrowbarYard);

            var free = new List<int>();
            for (int i = 0; i < State.Lockers.Count; i++)
            {
                var locker = State.Lockers[i];
                bool empty = _sim.Staff.Owner(i) == null;   // 주인 없는 사물함은 빈 채로 열려 있다. 고용하면 닫힌다(P-270)
                if (!locker.Had && !empty) free.Add(i);
                locker.Had = false;
                locker.Open = empty && !Sealed(i);
            }
            int count = 3 + _sim.Things.Range(2);
            bool sneakers = false;
            for (int n = 0; n < count && free.Count > 0; n++)
            {
                int pick = _sim.Things.Range(free.Count), index = free[pick];
                free.RemoveAt(pick);
                State.Lockers[index].Had = true;
                var loot = (LootKind)(1 + _sim.Things.Range((int)LootKind.DryCarrot));
                if (!sneakers && _sim.Things.Range(0f, 1f) < Tuning.SneakersChance)
                {
                    loot = LootKind.Sneakers;
                    sneakers = true;
                }
                Fill(index, loot);
            }
        }

        private SimThing Fill(int index, LootKind loot)
        {
            var thing = _sim.Things.Create(ThingType.Loot, GoodsKind.Carrot, ThingPlace.Locker, WorkMap.LockerInside(index));
            thing.Slot = index;
            thing.Loot = loot;
            thing.YawDeg = WorkMap.LockerYaw(index);
            return thing;
        }

        private void PlaceCrowbar(Vector3 at, int home)
        {
            var crowbar = _sim.Things.Create(ThingType.Crowbar, GoodsKind.Carrot, ThingPlace.Floor, new Vector3(at.x, WorkMap.CrowbarHalf, at.z));
            crowbar.YawDeg = _sim.Things.Range(360);
            crowbar.Home = home;
        }

        // 근무가 시작되면 훔친 것이 아니다.
        public void BeginShift()
        {
            foreach (var thing in State.Things) thing.Stolen = false;
        }

        // 개발자 모드(F8): 빠루가 발 앞에 놓이고, 다음에 따는 사물함에서 운동화가 나온다.
        public void Cheat(SimPlayer p)
        {
            SimThing old = null;   // 아무도 들고 있지 않은 것을 옮겨 온다. 없으면 하나 더 만든다
            foreach (var thing in State.Things) if (thing.Type == ThingType.Crowbar && thing.Place != ThingPlace.Held) old = thing;
            int home = old != null ? old.Home : -1;
            if (old != null) _sim.Things.Remove(old);
            PlaceCrowbar(p.Position + AimSystem.Look(p.YawDeg, 0f) * 0.9f, home);
            State.SneakersNext = true;
        }

        // ---------- 꺼내기 ----------

        // 빈손이면 손에, 빠루를 들었으면 바로 주머니에 들어간다. 주머니가 차 있으면 못 꺼낸다. 운동화는 바로 신는다.
        public void Take(SimPlayer p, SimThing thing)
        {
            if (thing == null || (thing.Place != ThingPlace.Locker && thing.Place != ThingPlace.Barn)) return;
            bool hand = p.Held < 0, shoes = thing.Loot == LootKind.Sneakers;
            if (!shoes && !hand && !_sim.Hands.PocketRoom(p))
            {
                _sim.Fail(p.Id, FailReason.PocketFull);
                return;
            }
            if (State.Shift.Phase == ShiftPhase.Break) p.Thefts++;
            State.Events.Add(new SimEvent { Type = SimEventType.LootTaken, PlayerId = p.Id, Id = thing.Id, Amount = (int)thing.Loot, To = thing.Position });
            if (shoes)
            {
                p.Sneakers = true;
                _sim.Things.Remove(thing);
                return;
            }
            thing.Slot = -1;
            thing.Timer = 0f;
            thing.YawDeg = 0f;
            thing.Holder = p.Id;
            thing.Stolen = State.Shift.Phase == ShiftPhase.Break;
            if (!hand)
            {
                HandSystem.Stow(p, thing);
                return;
            }
            thing.Place = ThingPlace.Held;
            p.Held = thing.Id;
        }

        // ---------- 한 틱 ----------

        public void Step()
        {
            float dt = _sim.TickDt;
            Pry(dt);
            if (State.Shift.Phase == ShiftPhase.Break) Watch(dt);
            FetchCrowbar(dt);
        }

        // 빠루를 들고 E를 누르고 있으면 문이 뜯긴다. 떼거나, 맞거나, 손이 닿지 않으면 처음부터다.
        private void Pry(float dt)
        {
            foreach (var p in State.Players)
            {
                var held = _sim.Hands.Held(p);
                int index = -1;
                if (State.Shift.Phase == ShiftPhase.Break && p.Present && p.InteractHeld && held != null && held.Type == ThingType.Crowbar && !SlapSystem.Helpless(p))
                {
                    var hit = _sim.Aim.Find(AimSystem.Eye(p.Position), AimSystem.Look(p.YawDeg, p.PitchDeg), held, Tuning.Reach);
                    if (hit.Kind == AimKind.Locker) index = hit.Lane;
                    else if (hit.Kind == AimKind.Barn) index = BarnSystem.Door;
                }
                if (index < 0 || index != p.PryLocker) p.PryHold = 0f;
                p.PryLocker = index;
                if (index < 0) continue;
                p.PryHold += dt;
                if (p.PryHold < (index == BarnSystem.Door ? Tuning.BarnPrySeconds : Tuning.PrySeconds)) continue;
                p.PryHold = 0f;
                p.PryLocker = -1;
                if (index == BarnSystem.Door) _sim.Barn.Open(p);
                else Open(p, index);
            }
        }

        private void Open(SimPlayer p, int index)
        {
            State.Lockers[index].Open = true;
            if (State.SneakersNext)
            {
                State.SneakersNext = false;
                (Inside(index) ?? Fill(index, LootKind.Sneakers)).Loot = LootKind.Sneakers;
            }
            State.Events.Add(new SimEvent { Type = SimEventType.LockerOpened, PlayerId = p.Id, Id = index, To = WorkMap.LockerInside(index) });
        }

        // 문을 따는 중이거나 훔친 것을 손에 들고 있다. 주머니에 넣은 것은 보이지 않는다.
        private bool Guilty(SimPlayer p)
        {
            if (!p.Present || p.Down > 0f) return false;
            var held = _sim.Hands.Held(p);
            return p.PryHold > 0f || (held != null && held.Stolen);
        }

        // 6m 안, 좌우 50도 안에서 벽에 가리지 않고 0.5초 보면 들킨다. 바로 쫓아온다.
        private void Watch(float dt)
        {
            foreach (var w in State.Workers)
            {
                SimPlayer thief = null;
                float best = Tuning.SightReach;
                if (w.Meal == DinerState.None && w.Mood == WorkerMood.Calm && w.Stun <= 0f && w.Down <= 0f)
                    foreach (var p in State.Players)
                    {
                        if (!Guilty(p)) continue;
                        var way = p.Position - w.Position;
                        way.y = 0f;
                        float d = way.magnitude;
                        if (d > best || (d > 0.05f && Vector3.Angle(way, AimSystem.Look(w.YawDeg, 0f)) > Tuning.NoticeDeg) || !ChaseSystem.Sees(w.Position, p.Position)) continue;
                        best = d;
                        thief = p;
                    }
                if (thief == null || thief.Id != w.Seeing) w.SeenFor = 0f;
                w.Seeing = thief != null ? thief.Id : -1;
                if (thief == null) continue;
                w.SeenFor += dt;
                if (w.SeenFor < Tuning.NoticeSeconds) continue;
                w.SeenFor = 0f;
                _sim.Chases.Anger(w, thief.Id, 0f);
            }
        }

        // 손이 닿지 않는 곳(닫힌 창고 안도)에 떨어진 빠루는 5초 뒤 처음 자리로 돌아간다.
        private void FetchCrowbar(float dt)
        {
            foreach (var crowbar in State.Things)
            {
                if (crowbar.Type != ThingType.Crowbar || crowbar.Place != ThingPlace.Floor) continue;
                if (crowbar.Home < 0 || !(WorkMap.OutOfReach(crowbar.Position, State.Trucks.Count > 0) || _sim.Barn.Shut(crowbar.Position)))
                {
                    crowbar.Timer = 0f;
                    continue;
                }
                crowbar.Timer += dt;
                if (crowbar.Timer < Tuning.LostSeconds) continue;
                var home = WorkMap.CrowbarSpots[crowbar.Home];
                crowbar.Timer = 0f;
                crowbar.Position = new Vector3(home.x, WorkMap.CrowbarHalf, home.z);
            }
        }
    }
}
