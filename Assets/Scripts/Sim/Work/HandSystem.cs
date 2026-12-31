using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 플레이어의 손: 집기, 놓기, 누르기(E), 던지기(마우스 오른쪽). SYS-09 33~35번, P-106, P-157.
    public sealed class HandSystem
    {
        private readonly GameSim _sim;

        public HandSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;

        public SimThing Held(SimPlayer p) => p.Held >= 0 ? _sim.Thing(p.Held) : null;

        // 든 송장 모두. 맨 위(Held)가 먼저다. 송장을 들고 있지 않으면 비어 있다.
        public List<SimThing> PapersOf(SimPlayer p)
        {
            var list = new List<SimThing>();
            var top = Held(p);
            if (top == null || top.Type != ThingType.Invoice) return list;
            list.Add(top);
            for (int i = p.Papers.Count - 1; i >= 0; i--)
            {
                var paper = _sim.Thing(p.Papers[i]);
                if (paper != null) list.Add(paper);
            }
            return list;
        }

        // 물건과 상자는 물건 들기를 올린 만큼 같은 종류끼리 함께 든다(P-269).
        public static bool Stacks(SimThing thing) => thing != null && !thing.Foreign && (thing.Type == ThingType.Goods || thing.Type == ThingType.Box);

        // 든 것 위에 이것을 더 들 수 있는지
        public bool CanAdd(SimPlayer p, SimThing top, SimThing thing) =>
            Stacks(top) && Stacks(thing) && top.Type == thing.Type && p.Papers.Count + 1 < _sim.Upgrades.CarryLimit;

        // 맨 위의 것이 손을 떠났다. 남은 것이 있으면 다음 것이 위로 온다.
        private static void Release(SimPlayer p)
        {
            int last = p.Papers.Count - 1;
            p.Held = last >= 0 ? p.Papers[last] : -1;
            if (last >= 0) p.Papers.RemoveAt(last);
        }

        // 이것이 손에 있으면 뺀다.
        public static void Forget(SimPlayer p, int id)
        {
            if (p.Held == id) Release(p);
            else p.Papers.Remove(id);
        }

        // 든 송장 가운데 한 장만 발 앞에 떨어뜨린다.
        public void LetGo(SimPlayer p, SimThing paper)
        {
            Forget(p, paper.Id);
            Scatter(paper, p, Vector3.zero, 0.8f);
        }

        // 종이 한 장을 흩날린다. way가 0이면 발치에 떨어진다.
        private void Scatter(SimThing paper, SimPlayer p, Vector3 way, float speed)
        {
            var aside = AimSystem.Look(p.YawDeg + _sim.Things.Range(-70f, 70f), 0f) * speed * _sim.Things.Range(0.4f, 1f);
            _sim.Things.Throw(paper, p.Position + Vector3.up * 0.7f + AimSystem.Look(p.YawDeg, 0f) * 0.3f, way + aside + Vector3.up * _sim.Things.Range(0.6f, 1.4f));
            paper.YawDeg = _sim.Things.Range(360);
            paper.Thrower = p.Id;
        }

        public void Interact(SimPlayer p)
        {
            if (State.Shift.Phase == ShiftPhase.Ride)
            {
                _sim.Home.Finish(p);
                return;
            }
            if (p.Driving)
            {
                if (p.Stun > 0f || p.Cargo >= 0) return;   // 실려 가는 짐칸에서는 못 내린다
                if (p.BusSeat >= 0) _sim.Buses.Leave(p);
                else _sim.Forklifts.Leave(p);
                return;
            }
            if (SlapSystem.Helpless(p) || p.Drinking > 0f || p.Typing) return;
            if (p.LabelBox >= 0)
            {
                LabelSystem.Stop(p);   // 붙이다 말고 손에 다시 든다
                return;
            }
            var held = Held(p);
            var eye = AimSystem.Eye(p.Position);
            var look = AimSystem.Look(p.YawDeg, p.PitchDeg);
            var hit = _sim.Aim.Find(eye, look, held, _sim.Tuning.Reach);
            switch (hit.Kind)
            {
                case AimKind.Thing:
                    Pick(p, _sim.Thing(hit.Thing));
                    break;
                case AimKind.Printer:
                    TakeInvoices(p, held);
                    break;
                case AimKind.Terminal:
                    if (State.Shift.Phase == ShiftPhase.Break || held == null || held.Type != ThingType.PaperPack) _sim.Printer.Open(p);
                    else if (!_sim.Printer.Fill(p, held)) _sim.Fail(p.Id, FailReason.SheetsLeft);
                    break;
                case AimKind.Upgrade:
                    _sim.Upgrades.Open(p, (SimPanel)hit.Lane);
                    break;
                case AimKind.Label:
                    _sim.Labels.Start(p, _sim.Thing(hit.Thing));
                    break;
                case AimKind.Table:
                    if (held != null) UseTable(p, held, hit.Lane);
                    break;
                case AimKind.CartonPile:
                    UsePile(p, held, ThingType.Carton);
                    break;
                case AimKind.PaperPile:
                    UsePile(p, held, ThingType.PaperPack);
                    break;
                case AimKind.WrapPile:
                    UsePile(p, held, ThingType.Wrap);
                    break;
                case AimKind.Trash:
                    foreach (var paper in PapersOf(p)) _sim.Printer.Trash(paper, p.Id);
                    break;
                case AimKind.RailIn:
                    if (State.Shift.Phase != ShiftPhase.Working)
                    {
                        _sim.Fail(p.Id, FailReason.NotWorking);   // 쉬는 시간에는 레일이 멈춰 있다
                        break;
                    }
                    if (_sim.Rail.Broken)
                    {
                        _sim.Fail(p.Id, FailReason.RailBroken);
                        PutDown(p, held, eye, look);   // 고장 났으면 앞에 내려놓는다. 빈손이 되어야 때린다(P-226)
                        break;
                    }
                    Release(p);
                    held.Thrower = p.Id;   // 레일이 뱉으면 이 사람에게 까닭을 알린다
                    _sim.Rail.Put(held);
                    break;
                case AimKind.Truck:
                    if (_sim.Trucks.Put(p, held, hit.Lane, hit.Point)) Release(p);
                    else _sim.Fail(p.Id, FailReason.TruckFull);
                    break;
                case AimKind.Vendor:
                    _sim.Vendors.Press(p, hit.Lane);
                    break;
                case AimKind.Cigar:
                    _sim.Chases.Steal(p, State.Workers[hit.Lane]);
                    break;
                case AimKind.Boss:
                    _sim.Bosses.Touch();
                    break;
                case AimKind.Locker:
                    if (held == null) _sim.Fail(p.Id, FailReason.LockerNeedsCrowbar);   // 따는 것은 LockerSystem이 맡는다
                    break;
                case AimKind.Barn:
                    if (held == null) _sim.Fail(p.Id, FailReason.LockerNeedsCrowbar);
                    break;
                case AimKind.Feed:
                    _sim.Barn.Feed(p, held, State.Workers[hit.Lane]);
                    break;
                case AimKind.Bus:
                    _sim.Home.Touch(p, held);
                    break;
                case AimKind.Forklift:
                    _sim.Forklifts.Mount(p);
                    break;
                case AimKind.BusCab:
                    _sim.Buses.Mount(p);
                    break;
                case AimKind.Counter:
                    _sim.Cafe.Serve(p);
                    break;
                case AimKind.Meal:
                    _sim.Cafe.Snatch(p, State.Workers[hit.Lane]);
                    break;
                case AimKind.Loot:
                    _sim.Lockers.Take(p, _sim.Thing(hit.Thing));
                    break;
                case AimKind.None:
                    if (held != null) PutDown(p, held, eye, look);
                    break;
            }
        }

        public int FreePaperSlots(SimPlayer p, SimThing held) =>
            held == null ? _sim.Tuning.HandPapers : held.Type == ThingType.Invoice ? Mathf.Max(0, _sim.Tuning.HandPapers - p.Papers.Count - 1) : 0;

        // 먼저 나온 것부터 손에 들어가는 만큼만 떼고 나머지는 입에 둔다.
        private void TakeInvoices(SimPlayer p, SimThing held)
        {
            if (_sim.Printer.Hanging == null) return;
            int free = FreePaperSlots(p, held);
            if (free <= 0)
            {
                _sim.Fail(p.Id, FailReason.HandsFull);
                return;
            }
            foreach (var paper in State.Things)
            {
                if (paper.Place != ThingPlace.Printer) continue;
                Pick(p, paper);
                if (--free == 0) break;
            }
        }

        // 더미에서 한 묶음을 집거나, 같은 것을 들고 있으면 도로 놓는다.
        private void UsePile(SimPlayer p, SimThing held, ThingType type)
        {
            if (held == null)
            {
                var bundle = _sim.Pack.TakeBundle(type);
                if (bundle == null) _sim.Fail(p.Id, FailReason.PileEmpty);
                Pick(p, bundle);
            }
            else if (held.Type == type) _sim.Pack.PutBack(held);
        }

        // 포장 테이블의 자리에 든 것을 놓는다.
        private void UseTable(SimPlayer p, SimThing held, int slot)
        {
            var labeled = _sim.Pack.BoxAt(slot);
            if (labeled != null && labeled.Order >= 0 && CanAdd(p, held, labeled))   // 송장까지 붙은 상자를 겹쳐 든다
            {
                Pick(p, labeled);
                return;
            }
            var why = _sim.Pack.Why(held, slot);
            if (why != FailReason.None)
            {
                if (held.Type == ThingType.Invoice) _sim.Emit(SimEventType.LabelRefused, p.Id, held);
                _sim.Fail(p.Id, why);
                return;
            }
            bool done = false;
            int id = held.Id;
            switch (held.Type)
            {
                case ThingType.Goods: done = _sim.Pack.PutGoods(held, slot, p.Id); break;
                case ThingType.Carton:
                    _sim.Pack.PutSheet(held, slot);   // 한 장씩 놓는다. 다 쓰면 손에서 사라진다(P-244)
                    return;
                case ThingType.Wrap: done = _sim.Pack.PutWrap(held, slot, p.Id); break;
                case ThingType.Box:
                    done = _sim.Pack.PutBox(held, slot);
                    if (done) _sim.Emit(SimEventType.ThingDropped, p.Id, held);
                    break;
            }
            if (done) Forget(p, id);
        }

        private void Pick(SimPlayer p, SimThing thing)
        {
            if (thing == null || thing.Cover > 0f) return;
            var top = Held(p);
            if (top != null)
            {
                if (top.Type == ThingType.Carton && thing.Type == ThingType.Carton)   // 바닥의 낱장을 주워 합친다(87번)
                {
                    if (_sim.Pack.Merge(top, thing)) _sim.Emit(SimEventType.ThingPicked, p.Id, top);
                    return;
                }
                // 송장은 5장까지 겹쳐 든다(71번)
                bool paper = thing.Type == ThingType.Invoice && top.Type == ThingType.Invoice && p.Papers.Count + 1 < _sim.Tuning.HandPapers;
                if (!paper && !CanAdd(p, top, thing))
                {
                    _sim.Fail(p.Id, FailReason.HandsFull);
                    return;
                }
                p.Papers.Add(p.Held);
            }
            _sim.Things.TakeAway(thing);
            thing.Place = ThingPlace.Held;
            thing.Holder = p.Id;
            thing.YawDeg = 0f;
            thing.Velocity = Vector3.zero;
            thing.Smash = thing.Brittle = false;
            p.Held = thing.Id;
            _sim.Emit(SimEventType.ThingPicked, p.Id, thing);
        }

        // 조준한 바닥에 내려놓는다. 벽이나 기계 안에는 놓지 않고 그 앞에 놓는다.
        private void PutDown(SimPlayer p, SimThing held, Vector3 eye, Vector3 look)
        {
            if (held.Foreign)
            {
                _sim.Trucks.BringBack(held);   // 다른 센터 상자는 센터 바닥에 내려놓지 못한다(P-216)
                return;
            }
            var way = AimSystem.Look(p.YawDeg, 0f);
            float far = look.y < -0.05f ? eye.y / -look.y * new Vector2(look.x, look.z).magnitude : 1.1f;
            float d = Mathf.Clamp(far, held.Type == ThingType.Box || held.Type == ThingType.Sack ? 0.8f : 0.55f, 1.5f);
            float half = held.Type == ThingType.Box || held.Type == ThingType.Sack ? WorkMap.BoxHalf : WorkMap.GoodsHalf;
            var at = p.Position + way * d;
            while (d > 0f && (_sim.Barn.Shut(at) || ThingSystem.Blocked(new Vector3(at.x, half, at.z), half)))
            {
                d -= 0.1f;
                at = p.Position + way * Mathf.Max(0f, d);
            }
            if (ThingSystem.Blocked(new Vector3(at.x, half, at.z), half) && at.z > 13f) at = new Vector3(at.x, 0f, State.Trucks.Count == 0 && at.z > 15f ? 16.6f : WorkMap.RampFoot - 0.6f);   // 경사판과 짐칸에서는 그 앞바닥에. 닫힌 셔터 앞마당에서는 마당에
            at = Clear(at, half, way);
            if (held.Type == ThingType.Invoice)
            {
                PutPapers(p, eye + way * 0.5f - Vector3.up * 0.3f, at);
                return;
            }
            held.Position = eye + way * 0.5f - Vector3.up * 0.3f;
            held.Place = ThingPlace.Floor;
            held.YawDeg = p.YawDeg;
            Release(p);
            _sim.Things.Toss(held, _sim.Things.RestPoint(held, at), 0.16f, -1f, ThingPlace.Floor);
            _sim.Emit(SimEventType.ThingDropped, p.Id, held);
        }

        // 설비나 더미 위에 서서 내려놓으면 발밑이 기계 안이다. 보는 쪽부터 둘러 가장 가까운 바닥을 찾는다(92번).
        private static Vector3 Clear(Vector3 at, float half, Vector3 way)
        {
            if (!ThingSystem.Blocked(new Vector3(at.x, half, at.z), half)) return at;
            for (int ring = 1; ring <= 16; ring++)
                for (int k = 0; k < 12; k++)
                {
                    var spot = at + Quaternion.Euler(0f, (k + 1) / 2 * (k % 2 == 0 ? 30f : -30f), 0f) * way * (ring * 0.25f);
                    if (!ThingSystem.Blocked(new Vector3(spot.x, half, spot.z), half)) return new Vector3(spot.x, 0f, spot.z);
                }
            return at;
        }

        // 든 송장을 한꺼번에 내려놓는다(71번). 조금씩 어긋나게 놓여 몇 장인지 보인다.
        private void PutPapers(SimPlayer p, Vector3 from, Vector3 at)
        {
            var papers = PapersOf(p);
            _sim.Emit(SimEventType.ThingDropped, p.Id, papers[0]);
            for (int i = 0; i < papers.Count; i++)
            {
                var paper = papers[i];
                var spot = i == 0 ? at : at + AimSystem.Look(p.YawDeg + i * 72f, 0f) * 0.17f;
                if (ThingSystem.Blocked(spot + Vector3.up * 0.1f, 0.05f)) spot = at;
                paper.Position = from;
                paper.Place = ThingPlace.Floor;
                paper.YawDeg = p.YawDeg + _sim.Things.Range(-25f, 25f);
                _sim.Things.Toss(paper, _sim.Things.RestPoint(paper, spot), 0.18f, -1f, ThingPlace.Floor);
            }
            p.Held = -1;
            p.Papers.Clear();
        }

        // 물건과 포장된 상자를 던진다(P-206). 사물함에서 나온 것도 던진다. 송장은 든 것이 한꺼번에 2m쯤 날아가 흩어진다(P-231). 접힌 박스 낱장도 한꺼번에 흩어진다(P-244). 캔, 빠루, 채울 것, 해바라기씨는 못 던진다.
        // 취급 주의 물건은 던지면 20%로 깨진다(P-235). 상자는 무거워서 덜 날아간다.
        // charge: 모은 힘 0~1. 바로 떼면 0이고 끝까지 모으면 1이다(P-207).
        public void Throw(SimPlayer p, float charge)
        {
            var held = Held(p);
            if (held == null || SlapSystem.Helpless(p)) return;
            if (!Throwable(held))
            {
                _sim.Fail(p.Id, FailReason.CannotThrow);
                return;
            }
            var eye = AimSystem.Eye(p.Position);
            var look = AimSystem.Look(p.YawDeg, p.PitchDeg - _sim.Tuning.ThrowUpDeg);
            var tuning = _sim.Tuning;
            LabelSystem.Stop(p);
            if (held.Type == ThingType.Invoice)
            {
                _sim.Emit(SimEventType.ThingThrown, p.Id, held);
                var ahead = AimSystem.Look(p.YawDeg, Mathf.Clamp(p.PitchDeg, -40f, 40f)) * tuning.PaperThrowSpeed;
                foreach (var paper in PapersOf(p)) Scatter(paper, p, ahead * _sim.Things.Range(0.8f, 1.15f), 0.9f);
                p.Held = -1;
                p.Papers.Clear();
                return;
            }
            if (held.Type == ThingType.Carton)
            {
                _sim.Emit(SimEventType.ThingThrown, p.Id, held);
                p.Held = -1;
                _sim.Pack.Scatter(held, eye - Vector3.up * 0.2f + AimSystem.Look(p.YawDeg, 0f) * 0.4f, look * tuning.PaperThrowSpeed, p.Id);
                return;
            }
            float speed = held.Type == ThingType.Box ? Mathf.Lerp(tuning.BoxThrowSpeed, tuning.FullBoxThrowSpeed, charge) : Mathf.Lerp(tuning.ThrowSpeed, tuning.FullThrowSpeed, charge);
            Release(p);
            _sim.Things.Throw(held, eye - Vector3.up * 0.15f + AimSystem.Look(p.YawDeg, 0f) * 0.25f, look * speed);
            held.Thrower = p.Id;
            held.Smash = true;
            held.Brittle = GoodsRules.Breaks(held) && _sim.Things.Range(0f, 1f) < tuning.SmashChance;
            held.YawDeg = p.YawDeg;
            _sim.Emit(SimEventType.ThingThrown, p.Id, held);
        }

        public static bool Throwable(SimThing thing) => thing.Type == ThingType.Goods || thing.Type == ThingType.Box || (thing.Type == ThingType.Loot && thing.Loot != LootKind.Seed) || thing.Type == ThingType.Invoice || thing.Type == ThingType.Tray || (thing.Type == ThingType.Carton && thing.Loose);

        // ---------- 조끼 주머니(SYS-10 8~11번) ----------

        // 손에 든 것을 넣거나, 든 것을 꺼내거나, 둘을 바꾼다. 안 들어가는 것을 들고 있으면 아무 일도 없다.
        public void Pocket(SimPlayer p)
        {
            if (p.Seated) _sim.Home.Stand(p);
            if (SlapSystem.Helpless(p) || p.Drinking > 0f) return;
            var held = Held(p);
            var kept = p.Pocket >= 0 ? _sim.Thing(p.Pocket) : null;
            if (held == null && kept == null) return;
            if (held != null && held.Type != ThingType.Can && held.Type != ThingType.Loot)
            {
                _sim.Fail(p.Id, FailReason.CannotPocket);
                return;
            }
            p.Held = -1;
            bool swap = kept != null && (held == null || !PocketRoom(p));   // 빈 칸이 있으면 넣기만 한다
            if (swap) Unpocket(p, kept.Id);
            if (held != null) Stow(p, held);
            if (swap)
            {
                kept.Place = ThingPlace.Held;
                p.Held = kept.Id;
            }
            State.Events.Add(new SimEvent { Type = SimEventType.PocketUsed, PlayerId = p.Id, Id = -1, To = p.Position });
        }

        public bool PocketRoom(SimPlayer p) => (p.Pocket >= 0 ? 1 : 0) + p.Pockets.Count < _sim.Upgrades.PocketLimit;

        public static void Stow(SimPlayer p, SimThing thing)
        {
            if (p.Pocket >= 0) p.Pockets.Add(p.Pocket);
            thing.Place = ThingPlace.Pocket;
            p.Pocket = thing.Id;
        }

        // 이것이 주머니에 있으면 뺀다. 다음 것이 앞으로 온다.
        public static void Unpocket(SimPlayer p, int id)
        {
            if (p.Pocket != id)
            {
                p.Pockets.Remove(id);
                return;
            }
            int last = p.Pockets.Count - 1;
            p.Pocket = last >= 0 ? p.Pockets[last] : -1;
            if (last >= 0) p.Pockets.RemoveAt(last);
        }

        // 자리를 비운 사람의 주머니에 든 것은 사라진다. 끊긴 동안에는 남아 있다(P-182).
        public void EmptyPocket(SimPlayer p)
        {
            while (p.Pocket >= 0)
            {
                int id = p.Pocket;
                var kept = _sim.Thing(id);
                if (kept != null) _sim.Things.Remove(kept);   // 지우면 주머니에서도 빠진다
                else Unpocket(p, id);
            }
        }

        // 맞으면 주머니에 숨긴 훔친 것도 떨어진다(SYS-11).
        public void DropStolen(SimPlayer p, Vector3 push)
        {
            var ids = new List<int>(p.Pockets);
            if (p.Pocket >= 0) ids.Add(p.Pocket);
            foreach (int id in ids)
            {
                var kept = _sim.Thing(id);
                if (kept == null || !kept.Stolen) continue;
                Unpocket(p, id);
                kept.YawDeg = p.YawDeg + 90f;
                _sim.Things.Throw(kept, p.Position + Vector3.up * 0.6f, push * 2f + Vector3.up * 1.6f);
                kept.Thrower = p.Id;
            }
        }

        // 나가거나 끊긴 사람이 들고 있던 것을 떨어뜨린다.
        public void DropAll(SimPlayer p) => Drop(p, Vector3.zero);

        // 맞아서 놓친 빠루와 해바라기씨 자루는 구르지 않고 보는 쪽의 발 앞에 떨어진다(P-217). 등 뒤로 날아가거나 손이 안 닿는 곳에 떨어져 잃어버리지 않게 한다.
        private void Lay(SimPlayer p, SimThing thing, Vector3 push)
        {
            Vector3 way = AimSystem.Look(p.YawDeg, 0f), line = way * 0.95f + new Vector3(push.x, 0f, push.z), feet = new Vector3(p.Position.x, 0f, p.Position.z), at = feet;
            if (Reachable(at, thing))
                for (int i = 1; i <= 10; i++)   // 벽을 넘지 않게 조금씩 나아간다
                {
                    var next = feet + line * (i * 0.1f);
                    if (!Reachable(next, thing)) break;
                    at = next;
                }
            else if (State.Trucks.Count > 0 && feet.x > WorkMap.DockLeft && feet.x < WorkMap.DockRight && feet.z > 13f && feet.z < 27f) at = new Vector3(feet.x, 0f, WorkMap.RampFoot - 0.6f);   // 짐칸과 경사판에서는 그 앞바닥에
            else
                for (int i = 0; i < 240 && !Reachable(at, thing); i++) at = feet + AimSystem.Look(p.YawDeg + i % 12 * 30f, 0f) * ((i / 12 + 1) * 0.2f);
            thing.Place = ThingPlace.Floor;
            thing.Position = p.Position + Vector3.up * 0.6f + way * 0.35f;
            thing.YawDeg = p.YawDeg + (thing.Type == ThingType.Crowbar ? 70f : 0f);
            thing.Velocity = Vector3.zero;
            _sim.Things.Toss(thing, _sim.Things.RestPoint(thing, at), 0.35f, 0.25f, ThingPlace.Floor);
        }

        private bool Reachable(Vector3 at, SimThing thing) => !_sim.Barn.Shut(at) && !WorkMap.OutOfReach(at + Vector3.up * WorkMap.CrowbarHalf, State.Trucks.Count > 0) && !ThingSystem.Blocked(at + Vector3.up * WorkMap.CrowbarHalf, thing.Type == ThingType.Sack ? 0.3f : 0.12f);

        // 들고 있던 것을 떨어뜨린다. 망가지지 않고 굴러간다(P-110).
        public void Drop(SimPlayer p, Vector3 push)
        {
            var held = Held(p);
            var papers = PapersOf(p);
            if (papers.Count == 0)
                foreach (int id in p.Papers)   // 함께 든 물건과 상자도 흩어진다
                {
                    var extra = _sim.Thing(id);
                    if (extra != null) Fumble(p, extra, push + AimSystem.Look(p.YawDeg + _sim.Things.Range(-60f, 60f), 0f) * 0.3f);
                }
            p.Held = -1;
            p.Papers.Clear();
            p.Drinking = 0f;   // 마시다 떨어뜨린 캔은 속이 그대로다
            LabelSystem.Stop(p);
            if (held == null) return;
            if (papers.Count > 0)
            {
                foreach (var paper in papers) Scatter(paper, p, push * 2f, 1.6f);   // 전부 흩어진다(72번)
                return;
            }
            if (held.Type == ThingType.Crowbar || held.Type == ThingType.Sack)
            {
                Lay(p, held, push);
                return;
            }
            if (held.Type == ThingType.Carton && held.Loose)
            {
                _sim.Pack.Scatter(held, p.Position + Vector3.up * 0.75f, push * 2f, p.Id);
                return;
            }
            Fumble(p, held, push);
            if (held.Type == ThingType.Tray) _sim.Cafe.Spill(held, p.Id);   // 맞으면 엎어진다
        }

        private void Fumble(SimPlayer p, SimThing thing, Vector3 push)
        {
            thing.YawDeg = p.YawDeg;
            _sim.Things.Throw(thing, p.Position + Vector3.up * 0.75f, push * 3f + Vector3.up * 1.2f);
            thing.Thrower = p.Id;
        }
    }
}
