using UnityEngine;

namespace Assets.Scripts
{
    // 싸대기, 던진 것에 맞기, 달리다 부딪혀 넘어지기(SYS-09 35~40번, 51번). 수치는 DATA-04.
    // 플레이어의 몸은 각자 화면이 움직이므로(이동은 클라이언트 권한) 밀리는 방향을 사건으로 알리고, GameSession이 내 몸을 민다.
    public sealed class SlapSystem
    {
        private readonly GameSim _sim;

        public SlapSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        // 휘청이거나 넘어져 있거나 퇴근 버스에 앉아 있거나 지게차를 몰고 있으면 손을 못 쓴다.
        public static bool Helpless(SimPlayer p) => p.Down > 0f || p.Stun > 0f || p.Cough > 0f || p.Seated || p.Driving;

        public void Step()
        {
            float dt = _sim.TickDt;
            foreach (var p in State.Players)
            {
                if (!p.Present)
                {
                    p.AttackWas = false;
                    StopDig(p);
                    continue;
                }
                Pace(p, dt);
                if (p.Down > 0f)
                {
                    p.Down -= dt;
                    if (p.Down <= 0f) p.Safe = Tuning.SafeSeconds;
                }
                else if (p.Safe > 0f) p.Safe -= dt;
                if (p.Stun > 0f) p.Stun -= dt;
                if (p.SlapWait > 0f) p.SlapWait -= dt;
                if (p.SlapWindow > 0f) p.SlapWindow -= dt;
                bool pressed = p.Attack && !p.AttackWas;
                p.AttackWas = p.Attack;
                // 파다가 시선을 돌리거나 다 파도 같은 클릭으로 싸대기가 나가지 않는다.
                int target = DigTarget(p);
                if (p.DigThing != target) p.DigTime = 0f;
                p.DigThing = target;
                if (!pressed || target >= 0 || Helpless(p)) continue;
                var held = _sim.Hands.Held(p);
                if (held != null && held.Type == ThingType.Crowbar)
                {
                    if (p.SlapWait <= 0f) Swing(p);
                }
                else if (held != null && held.Type == ThingType.Carton) _sim.Pack.Untie(held, p.Id);   // 묶음을 푼다(P-244)
                else if (held != null && held.Type == ThingType.Tray) _sim.Cafe.Eat(p, held);   // 식판이면 먹는다(SYS-13 8번)
                else if (held != null) _sim.Vendors.Drink(p);   // 캔이면 마신다(SYS-10 14번)
                else if (p.SlapWait <= 0f) Slap(p);
            }
            Bumps();
            Slips();
            FlyingHits(dt);
            Dig(dt);
        }

        private int DigTarget(SimPlayer p)
        {
            if (!p.Attack || p.Held >= 0 || Helpless(p) || p.Drinking > 0f || p.Typing || p.LabelBox >= 0) return -1;
            var hit = _sim.Aim.Find(AimSystem.Eye(p.Position), AimSystem.Look(p.YawDeg, p.PitchDeg), null, Tuning.Reach);
            return hit.Kind == AimKind.Thing && _sim.Thing(hit.Thing).Buried ? hit.Thing : -1;
        }

        // 모두의 조준을 먼저 판정한다. 같이 파면 각자의 몫만큼 줄고, 도중에 멈춰도 물건에 남은 양은 유지된다.
        private void Dig(float dt)
        {
            foreach (var p in State.Players)
            {
                if (p.DigThing < 0) continue;
                var thing = _sim.Thing(p.DigThing);
                if (Helpless(p) || thing == null || !thing.Buried)
                {
                    StopDig(p);
                    continue;
                }
                p.DigTime += dt;
                thing.Cover -= dt / ThingSystem.DigSeconds;
                if (thing.Cover > 0.00001f) continue;
                thing.Cover = 0f;
                foreach (var other in State.Players) if (other.DigThing == thing.Id) StopDig(other);
            }
        }

        private static void StopDig(SimPlayer p)
        {
            p.DigThing = -1;
            p.DigTime = 0f;
        }

        // ---------- 싸대기 ----------

        // 왼손, 오른손 2타(P-111). 앞에 있는 가장 가까운 하나가 맞는다.
        private void Slap(SimPlayer p)
        {
            bool second = p.SlapWindow > 0f;
            p.SlapWindow = second ? 0f : Tuning.SlapWindowSeconds;
            p.SlapWait = second ? Tuning.SlapRestSeconds : Tuning.SlapGapSeconds;
            State.Events.Add(new SimEvent { Type = SimEventType.Slapped, PlayerId = p.Id, Id = -1, Amount = second ? 1f : -1f, To = p.Position });
            if (_sim.Rail.Strike(p, Tuning.SlapReach, RailSystem.Fist)) return;   // 고장 난 검수기(P-233)

            var look = AimSystem.Look(p.YawDeg, 0f);
            Front(p, look, Tuning.SlapReach, out var friend, out var worker, out bool boss, out bool lady);
            if (boss || lady || friend != null || worker != null) p.Slaps++;
            if (boss) _sim.Bosses.Hurt(1);
            else if (lady) _sim.Ladies.Hurt(1, p.Position);
            else if (friend != null && friend.Out) _sim.Bosses.Wake(friend, 1);
            else if (friend != null) Hit(friend, Push(p.Position, friend.Position, look), true);
            else if (worker != null) _sim.Workers.Hit(worker, Push(p.Position, worker.Position, look), false, p.Id);
            if (friend != null || worker != null) _sim.Workers.Startle(p.Position, worker);
            else if (!boss && !lady) HitMachine(p, Tuning.SlapReach);
        }

        // 빠루를 휘두른다. 앞의 하나가 6m 날아간다. 동료도 날아간다(SYS-11).
        private void Swing(SimPlayer p)
        {
            p.SlapWait = Tuning.CrowbarSeconds;
            if (_sim.Rail.Strike(p, Tuning.CrowbarReach, RailSystem.Crowbar))
            {
                State.Events.Add(new SimEvent { Type = SimEventType.CrowbarSwung, PlayerId = p.Id, Id = -1, Amount = 1f, To = p.Position });
                return;
            }
            var look = AimSystem.Look(p.YawDeg, 0f);
            Front(p, look, Tuning.CrowbarReach, out var friend, out var worker, out bool boss, out bool lady);
            if (boss || lady || friend != null || worker != null) p.Slaps++;
            State.Events.Add(new SimEvent { Type = SimEventType.CrowbarSwung, PlayerId = p.Id, Id = -1, Amount = boss || lady || friend != null || worker != null ? 1f : 0f, To = p.Position });
            if (boss) _sim.Bosses.Hurt(Tuning.CrowbarHits);   // 빠루 한 대는 싸대기 세 대다(SYS-12 33번)
            else if (lady) _sim.Ladies.Hurt(Tuning.CrowbarHits, p.Position);
            else if (friend != null && friend.Out) _sim.Bosses.Wake(friend, Tuning.WakeSlaps);
            else if (friend != null) Fling(friend, Push(p.Position, friend.Position, look).normalized * Tuning.CrowbarPush);
            else if (worker != null) _sim.Workers.Fling(worker, Push(p.Position, worker.Position, look).normalized * Tuning.CrowbarPush, p.Id);
            if (friend != null || worker != null) _sim.Workers.Startle(p.Position, worker);
            else if (!boss && !lady) HitMachine(p, Tuning.CrowbarReach);
        }

        // ---------- 기계 때리기 ----------

        public const int ScannerMachine = 0, PrinterMachine = 1, VendorMachine = 2;   // MachineHit의 Id. 자판기는 VendorMachine + 번호

        // 앞에 맞을 햄스터가 없고 기계가 있으면 기계가 맞는다. 들썩이기만 하고 규칙은 바뀌지 않는다. 고장 난 검수기를 고치는 것은 RailSystem.Strike다.
        private void HitMachine(SimPlayer p, float reach)
        {
            if (Mathf.Abs(p.Position.y) > 1f) return;
            var ray = new Ray(new Vector3(p.Position.x, 0.5f, p.Position.z), AimSystem.Look(p.YawDeg, 0f));
            int hit = -1;
            float best = reach;
            var at = Vector3.zero;
            for (int i = 0; i < VendorMachine + WorkMap.VendorZ.Length; i++)
            {
                var body = i == ScannerMachine ? WorkMap.Scanner : i == PrinterMachine ? WorkMap.Printer : WorkMap.Vendor(i - VendorMachine);
                if (!body.IntersectRay(ray, out float far) || far > best) continue;
                best = far;
                hit = i;
                at = body.center;
            }
            if (hit >= 0) State.Events.Add(new SimEvent { Type = SimEventType.MachineHit, PlayerId = p.Id, Id = hit, To = at });
        }

        public void Fling(SimPlayer p, Vector3 push)
        {
            if (p.Down > 0f) return;
            var way = push.normalized * Tuning.SlapPush;
            _sim.Chases.Knock(p, way);
            p.Down = Tuning.CrowbarDownSeconds;
            p.Falls++;
            p.Stun = 0f;
            _sim.Hands.Drop(p, way);
            _sim.Hands.DropStolen(p, way);
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerFlung, PlayerId = p.Id, Id = -1, To = push });
        }

        // 앞쪽에서 가장 가까운 하나. 플레이어, AI, 흡연장 아저씨, 식당 아주머니 가운데 하나만 돌려준다.
        private void Front(SimPlayer p, Vector3 look, float reach, out SimPlayer friend, out SimWorker worker, out bool boss, out bool lady)
        {
            float best = reach;
            friend = null;
            worker = null;
            boss = lady = false;
            foreach (var other in State.Players)
                if (other != p && other.Present && !other.Seated && other.Cargo < 0 && InFront(p.Position, look, other.Position, ref best)) friend = other;
            foreach (var w in State.Workers)
                if (!CafeSystem.Hidden(w) && InFront(p.Position, look, w.Position, ref best))
                {
                    worker = w;
                    friend = null;
                }
            best += 0.15f;   // 몸이 커서 조금 더 멀리서도 맞는다
            if (State.Boss.Here && InFront(p.Position, look, State.Boss.Position, ref best)) boss = true;
            else if (State.Lady.Here && InFront(p.Position, look, State.Lady.Position, ref best)) lady = true;
            if (!boss && !lady) return;
            friend = null;
            worker = null;
        }

        private static bool InFront(Vector3 from, Vector3 look, Vector3 to, ref float best)
        {
            var way = to - from;
            if (Mathf.Abs(way.y) > 1f) return false;
            way.y = 0f;
            float d = way.magnitude;
            if (d >= best || (d > 0.2f && Vector3.Dot(way / d, look) < 0.707f)) return false;   // 앞쪽 좌우 45도
            best = d;
            return true;
        }

        public Vector3 Push(Vector3 from, Vector3 to, Vector3 fallback)
        {
            var way = to - from;
            way.y = 0f;
            return (way.sqrMagnitude > 0.01f ? way.normalized : fallback) * Tuning.SlapPush;
        }

        // 휘청이며 들고 있던 것을 떨어뜨린다. 연달아 맞아도 1.5초를 넘기지 않는다.
        // slap: 싸대기다. 물고 있던 담배가 날아간다.
        public void Hit(SimPlayer p, Vector3 push, bool slap)
        {
            if (p.Down > 0f) return;
            if (slap) _sim.Chases.Knock(p, push);
            p.Stun = Mathf.Min(Tuning.MaxStunSeconds, Mathf.Max(0f, p.Stun) + Tuning.StunSeconds);
            _sim.Hands.Drop(p, push);
            _sim.Hands.DropStolen(p, push);
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerHit, PlayerId = p.Id, Id = -1, To = push });
        }

        // ---------- 달리다 부딪히기 ----------

        // 둘 가운데 하나라도 달리고 있고 서로 초속 2.5m 넘게 다가가면 둘 다 넘어진다(39번).
        private void Bumps()
        {
            var players = State.Players;
            for (int i = 0; i < players.Count; i++)
            {
                var a = players[i];
                if (!Standing(a)) continue;
                for (int j = i + 1; j < players.Count; j++)
                {
                    var b = players[j];
                    if (!Standing(b) || !Crash(a.Position, a.Velocity, b.Position, b.Velocity, Running(a) || Running(b), out var push)) continue;
                    Fall(a, -push);
                    Fall(b, push);
                    _sim.Workers.Startle(a.Position, null);
                    break;
                }
                if (!Standing(a)) continue;
                foreach (var w in State.Workers)
                {
                    if (w.Down > 0f || w.Safe > 0f || CafeSystem.Hidden(w) || !Crash(a.Position, a.Velocity, w.Position, _sim.Workers.VelocityOf(w), Running(a) || Running(w), out var push)) continue;
                    Fall(a, -push);
                    _sim.Workers.Hit(w, push, true);
                    _sim.Workers.Startle(a.Position, w);
                    break;
                }
            }
        }

        // 커피를 마시고 걷는 것은 달리는 것이 아니다.
        private const int _paceTicks = 8;
        private const float _jump = 1.5f, _fastest = 9f;   // 한 틱에 이만큼(m) 넘게 옮겨 가면 순간이동이다, 속도의 한도(m/s)

        // 최근 8틱 동안 움직인 거리로 속도를 잰다. 참가자의 위치는 호스트의 틱과 박자가 달라서 어떤 틱에는 안 오고 다음 틱에 한꺼번에 온다.
        // 한 틱의 거리만 보면 계속 달려도 속도가 0으로 떨어져 달리는 동작이 풀리고, 걸어도 달리는 것으로 튄다.
        private void Pace(SimPlayer p, float dt)
        {
            if (p.Velocity == Vector3.zero) p.Steps.Clear();   // 서 있었거나, 다른 규칙이 옮기며 멈췄다
            while (p.Steps.Count < _paceTicks) p.Steps.Add(Vector3.zero);
            var moved = p.Position - p.LastPosition;
            moved.y = 0f;
            p.LastPosition = p.Position;
            p.Steps[State.Tick % _paceTicks] = moved.magnitude > _jump ? Vector3.zero : moved;
            var sum = Vector3.zero;
            foreach (var step in p.Steps) sum += step;
            p.Velocity = sum.magnitude < 0.001f ? Vector3.zero : Vector3.ClampMagnitude(sum / (_paceTicks * dt), _fastest);
        }
        private bool Running(SimPlayer p) => p.Velocity.magnitude >= Tuning.RunningSpeed * (p.Coffee > 0f ? Tuning.CoffeeSpeed : 1f);

        // 해바라기씨를 먹고 빨리 걷는 것도 달리는 것이 아니다. 밀리기만 한다(SYS-14).
        private bool Running(SimWorker w) => _sim.Workers.VelocityOf(w).magnitude >= Mathf.Max(Tuning.RunningSpeed, BarnSystem.Boosted(w) ? Tuning.WorkerWalk * Tuning.BoostRate + 0.05f : 0f);

        private static bool Standing(SimPlayer p) => p.Present && !p.Seated && !p.Driving && p.Down <= 0f && p.Safe <= 0f;

        private bool Crash(Vector3 a, Vector3 va, Vector3 b, Vector3 vb, bool running, out Vector3 push)
        {
            push = b - a;
            if (!running) return false;
            if (Mathf.Abs(push.y) > 0.8f) return false;
            push.y = 0f;
            float d = push.magnitude;
            if (d > 0.82f || d < 0.01f) return false;
            push /= d;
            if (Vector3.Dot(va - vb, push) < Tuning.CrashSpeed) return false;
            push *= Tuning.CrashPush;
            return true;
        }

        public void Fall(SimPlayer p, Vector3 push)
        {
            p.Down = Tuning.DownSeconds;
            p.Falls++;
            p.Stun = 0f;
            _sim.Hands.Drop(p, push);
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerFell, PlayerId = p.Id, Id = -1, To = push });
        }

        // ---------- 바닥의 송장 밟기(73번, P-232) ----------

        // 걷다가 밟으면 플레이어도 AI도 넘어지고, 밟힌 송장은 1m쯤 날아간다. 뛰어넘으면 밟지 않는다. 주우러 온 AI는 제 송장을 밟지 않는다.
        private void Slips()
        {
            for (int i = State.Things.Count - 1; i >= 0; i--)   // 넘어지며 흩어진 것이 목록에 더해질 수 있어 뒤에서부터 번호로 센다
            {
                if (i >= State.Things.Count) continue;
                var paper = State.Things[i];
                if (paper.Type != ThingType.Invoice || paper.Place != ThingPlace.Floor) continue;
                bool gone = false;
                foreach (var p in State.Players)
                {
                    if (!Standing(p) || p.Position.y > 0.25f || p.Velocity.magnitude < Tuning.PaperStepSpeed || ThingSystem.Flat(p.Position, paper.Position) > Tuning.PaperStepReach) continue;
                    var way = p.Velocity.normalized;
                    Fall(p, way * Tuning.SlapPush);
                    _sim.Workers.Startle(p.Position, null);
                    Kick(paper, way, p.Id);
                    gone = true;
                    break;
                }
                if (gone) continue;
                foreach (var w in State.Workers)
                {
                    var moved = _sim.Workers.VelocityOf(w);
                    if (w.Down > 0f || w.Safe > 0f || w.Target == paper.Id || moved.magnitude < Tuning.PaperStepSpeed || ThingSystem.Flat(w.Position, paper.Position) > Tuning.PaperStepReach) continue;
                    var way = moved.normalized;
                    _sim.Workers.Hit(w, way * Tuning.SlapPush, true);
                    _sim.Workers.Startle(w.Position, w);
                    Kick(paper, way, -1);
                    break;
                }
            }
        }

        private void Kick(SimThing paper, Vector3 way, int playerId)
        {
            _sim.Emit(SimEventType.InvoiceStepped, playerId, paper);
            _sim.Things.Throw(paper, paper.Position + Vector3.up * 0.08f, Quaternion.Euler(0f, _sim.Things.Range(-35f, 35f), 0f) * way * 1.6f + Vector3.up * 1.5f);
        }

        // ---------- 던진 것에 맞기 ----------

        private void FlyingHits(float dt)
        {
            for (int i = State.Things.Count - 1; i >= 0; i--)
            {
                var thing = State.Things[i];
                if (thing.Place != ThingPlace.Fly || thing.Type == ThingType.Invoice || thing.Type == ThingType.Carton || !HandSystem.Throwable(thing)) continue;
                thing.Timer += dt;
                if (thing.Velocity.sqrMagnitude < 9f || thing.Position.y > 1.5f) continue;
                float reach = thing.Type == ThingType.Box ? 0.62f : 0.48f;
                bool hit = false;
                foreach (var p in State.Players)
                {
                    if (!p.Present || p.Seated || (p.Id == thing.Thrower && thing.Timer < 0.4f) || p.Down > 0f || !Touches(p.Position, thing, reach)) continue;
                    Hit(p, Along(thing), false);
                    hit = true;
                    break;
                }
                if (!hit)
                    foreach (var w in State.Workers)
                    {
                        if (w.Down > 0f || CafeSystem.Hidden(w) || !Touches(w.Position, thing, reach)) continue;
                        _sim.Workers.Hit(w, Along(thing), false);
                        _sim.Workers.Startle(w.Position, w);
                        hit = true;
                        break;
                    }
                if (!hit && State.Boss.Here && Touches(State.Boss.Position, thing, reach + 0.15f))
                {
                    _sim.Bosses.Hurt(1);
                    hit = true;
                }
                if (!hit && thing.Thrower >= 0 && State.Lady.Here && Touches(State.Lady.Position, thing, reach + 0.15f))
                {
                    _sim.Ladies.Hurt(1, State.Lady.Position - Along(thing));
                    hit = true;
                }
                if (hit && thing.Type == ThingType.Tray) _sim.Cafe.Spill(thing, thing.Thrower);
                if (hit && thing.Brittle) _sim.Things.Shatter(thing);   // 맞은 사람도 휘청이고 물건도 깨진다
                else if (hit) thing.Velocity = new Vector3(-thing.Velocity.x * 0.25f, 1.2f, -thing.Velocity.z * 0.25f);
            }
        }

        private static bool Touches(Vector3 feet, SimThing thing, float reach) => ThingSystem.Flat(feet, thing.Position) < reach && thing.Position.y > feet.y - 0.1f && thing.Position.y < feet.y + 1.25f;

        private Vector3 Along(SimThing thing)
        {
            var way = thing.Velocity;
            way.y = 0f;
            return way.normalized * Tuning.SlapPush;
        }
    }
}
