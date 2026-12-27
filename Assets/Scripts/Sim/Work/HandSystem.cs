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

        public void Interact(SimPlayer p)
        {
            if (State.Shift.Phase == ShiftPhase.Ride)
            {
                _sim.Home.Finish(p);
                return;
            }
            if (SlapSystem.Helpless(p) || p.Drinking > 0f) return;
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
                    Pick(p, _sim.Orders.FirstPrinted());
                    break;
                case AimKind.Terminal:
                    p.Typing = true;
                    break;
                case AimKind.Board:
                    if (!_sim.Orders.Post(held)) break;
                    p.Held = -1;
                    _sim.Emit(SimEventType.InvoicePosted, p.Id, held);
                    break;
                case AimKind.Label:
                    var box = _sim.Thing(hit.Thing);
                    if (_sim.Orders.Label(held, box)) _sim.Emit(SimEventType.BoxLabeled, p.Id, box);
                    else _sim.Emit(SimEventType.LabelRefused, p.Id, held);
                    break;
                case AimKind.RailIn:
                    if (State.Shift.Phase != ShiftPhase.Working) break;   // 쉬는 시간에는 레일이 멈춰 있다
                    if (_sim.Rail.Broken)
                    {
                        PutDown(p, held, eye, look);   // 고장 났으면 앞에 내려놓는다. 빈손이 되어야 때린다(P-226)
                        break;
                    }
                    p.Held = -1;
                    _sim.Rail.Put(held);
                    break;
                case AimKind.Truck:
                    if (_sim.Trucks.Put(p, held, hit.Lane, hit.Point)) p.Held = -1;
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
                case AimKind.Bus:
                    _sim.Home.Touch(p, held);
                    break;
                case AimKind.Loot:
                    _sim.Lockers.Take(p, _sim.Thing(hit.Thing));
                    break;
                case AimKind.None:
                    if (held != null) PutDown(p, held, eye, look);
                    break;
            }
        }

        private void Pick(SimPlayer p, SimThing thing)
        {
            if (thing == null) return;
            _sim.Things.TakeAway(thing);
            thing.Place = ThingPlace.Held;
            thing.Holder = p.Id;
            thing.YawDeg = 0f;
            thing.Velocity = Vector3.zero;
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
            while (d > 0f && ThingSystem.Blocked(new Vector3(at.x, half, at.z), half))
            {
                d -= 0.1f;
                at = p.Position + way * Mathf.Max(0f, d);
            }
            if (ThingSystem.Blocked(new Vector3(at.x, half, at.z), half) && at.z > 13f) at = new Vector3(at.x, 0f, State.Trucks.Count == 0 && at.z > 15f ? 16.6f : WorkMap.RampFoot - 0.6f);   // 경사판과 짐칸에서는 그 앞바닥에. 닫힌 셔터 앞마당에서는 마당에
            held.Position = eye + way * 0.5f - Vector3.up * 0.3f;
            held.Place = ThingPlace.Floor;
            held.YawDeg = p.YawDeg;
            p.Held = -1;
            _sim.Things.Toss(held, _sim.Things.RestPoint(held, at), 0.16f, -1f, ThingPlace.Floor);
            _sim.Emit(SimEventType.ThingDropped, p.Id, held);
        }

        // 물건과 포장된 상자를 던진다(P-206). 사물함에서 나온 것도 던진다. 송장, 캔, 빠루는 못 던진다. 상자는 무거워서 덜 날아간다.
        // charge: 모은 힘 0~1. 바로 떼면 0이고 끝까지 모으면 1이다(P-207).
        public void Throw(SimPlayer p, float charge)
        {
            var held = Held(p);
            if (held == null || !Throwable(held) || SlapSystem.Helpless(p)) return;
            var eye = AimSystem.Eye(p.Position);
            var look = AimSystem.Look(p.YawDeg, p.PitchDeg - _sim.Tuning.ThrowUpDeg);
            var tuning = _sim.Tuning;
            float speed = held.Type == ThingType.Box ? Mathf.Lerp(tuning.BoxThrowSpeed, tuning.FullBoxThrowSpeed, charge) : Mathf.Lerp(tuning.ThrowSpeed, tuning.FullThrowSpeed, charge);
            p.Held = -1;
            _sim.Things.Throw(held, eye - Vector3.up * 0.15f + AimSystem.Look(p.YawDeg, 0f) * 0.25f, look * speed);
            held.Thrower = p.Id;
            held.YawDeg = p.YawDeg;
            _sim.Emit(SimEventType.ThingThrown, p.Id, held);
        }

        public static bool Throwable(SimThing thing) => thing.Type == ThingType.Goods || thing.Type == ThingType.Box || thing.Type == ThingType.Loot;

        // ---------- 조끼 주머니(SYS-10 8~11번) ----------

        // 손에 든 것을 넣거나, 든 것을 꺼내거나, 둘을 바꾼다. 안 들어가는 것을 들고 있으면 아무 일도 없다.
        public void Pocket(SimPlayer p)
        {
            if (p.Seated) _sim.Home.Stand(p);
            if (SlapSystem.Helpless(p) || p.Drinking > 0f) return;
            var held = Held(p);
            var kept = p.Pocket >= 0 ? _sim.Thing(p.Pocket) : null;
            if ((held == null && kept == null) || (held != null && held.Type != ThingType.Can && held.Type != ThingType.Loot)) return;
            p.Held = p.Pocket = -1;
            if (held != null)
            {
                held.Place = ThingPlace.Pocket;
                p.Pocket = held.Id;
            }
            if (kept != null)
            {
                kept.Place = ThingPlace.Held;
                p.Held = kept.Id;
            }
            State.Events.Add(new SimEvent { Type = SimEventType.PocketUsed, PlayerId = p.Id, Id = -1, To = p.Position });
        }

        // 자리를 비운 사람의 주머니에 든 것은 사라진다. 끊긴 동안에는 남아 있다(P-182).
        public void EmptyPocket(SimPlayer p)
        {
            var kept = p.Pocket >= 0 ? _sim.Thing(p.Pocket) : null;
            if (kept != null) _sim.Things.Remove(kept);
            p.Pocket = -1;
        }

        // 맞으면 주머니에 숨긴 훔친 것도 떨어진다(SYS-11).
        public void DropStolen(SimPlayer p, Vector3 push)
        {
            var kept = p.Pocket >= 0 ? _sim.Thing(p.Pocket) : null;
            if (kept == null || !kept.Stolen) return;
            p.Pocket = -1;
            kept.YawDeg = p.YawDeg + 90f;
            _sim.Things.Throw(kept, p.Position + Vector3.up * 0.6f, push * 2f + Vector3.up * 1.6f);
            kept.Thrower = p.Id;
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

        private bool Reachable(Vector3 at, SimThing thing) => !WorkMap.OutOfReach(at + Vector3.up * WorkMap.CrowbarHalf, State.Trucks.Count > 0) && !ThingSystem.Blocked(at + Vector3.up * WorkMap.CrowbarHalf, thing.Type == ThingType.Sack ? 0.3f : 0.12f);

        // 들고 있던 것을 떨어뜨린다. 망가지지 않고 굴러간다(P-110).
        public void Drop(SimPlayer p, Vector3 push)
        {
            var held = Held(p);
            p.Held = -1;
            p.Drinking = 0f;   // 마시다 떨어뜨린 캔은 속이 그대로다
            if (held == null) return;
            if (held.Type == ThingType.Crowbar || held.Type == ThingType.Sack)
            {
                Lay(p, held, push);
                return;
            }
            held.YawDeg = p.YawDeg;
            _sim.Things.Throw(held, p.Position + Vector3.up * 0.75f, push * 3f + Vector3.up * 1.2f);
            held.Thrower = p.Id;
        }
    }
}
