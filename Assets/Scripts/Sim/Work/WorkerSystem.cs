using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 일을 돕는 AI 햄스터: 직원과 도우미(SYS-09 42~52번, 56번).
    // 일 하나에 쓰는 시간이 정해져 있다(48번): 걷는 시간을 뺀 나머지를 집고 놓는 데 쓴다. 그래서 맵이 달라져도 하는 일의 양은 같다.
    public sealed class WorkerSystem
    {
        public const int HolderBase = 100;   // SimThing.Holder에 AI를 적을 때 더하는 수
        private const float _flingSeconds = 0.8f;   // 빠루에 맞아 떠 있는 초
        private const float _spread = 0.62f; // 서로 이만큼 떨어진다

        private readonly GameSim _sim;
        private readonly List<Vector3> _scratch = new List<Vector3>();

        public WorkerSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        public SimWorker Holding(SimThing thing)
        {
            int id = thing.Holder - HolderBase;
            return id >= 0 && id < State.Workers.Count ? State.Workers[id] : null;
        }

        // ---------- 근무의 시작과 끝 ----------

        public void Begin()
        {
            State.Workers.Clear();
            var crew = _sim.Room ? Tuning.RoomStaff : Tuning.SoloStaff;   // 혼자 하면 3마리, 방이면 0마리에서 시작한다
            for (int i = 0; i < crew.x + crew.y + crew.z; i++)
                State.Workers.Add(new SimWorker { Id = i, Position = RandomPlace(), YawDeg = _sim.Things.Range(360) });
            _sim.Staff.Adopt(crew);
            // 일하지 않는 AI: 흡연장의 세 마리, 자판기 앞의 한 마리(P-169)
            for (int i = 0; i < WorkMap.SmokerSpots.Length; i++)
                State.Workers.Add(new SimWorker { Id = State.Workers.Count, Role = WorkerRole.Smoker, Position = WorkMap.SmokerSpots[i], YawDeg = WorkMap.SmokerYaws[i], Smoking = true });
            State.Workers.Add(new SimWorker { Id = State.Workers.Count, Role = WorkerRole.Buyer, Position = WorkMap.BuyerSpot, YawDeg = WorkMap.BuyerYaw, Stroll = 40f });
        }

        public static bool Rests(SimWorker w) => w.Role == WorkerRole.Smoker || w.Role == WorkerRole.Buyer || w.Role == WorkerRole.Guest || w.Role == WorkerRole.Filler;

        // 색은 배치한 1순위 업무를 따른다(P-271). 첫 일까지 0~15초 기다린다.
        public void Ready()
        {
            Remove(WorkerRole.Filler);
            CallHelpers();
            foreach (var w in State.Workers)
            {
                if (w.Away) Return(w);
                w.Hurry = 0f;
                BarnSystem.Digest(w);
                _sim.Chases.End(w);   // 근무가 시작되면 쫓던 것을 그만둔다(SYS-12 §5)
                if (Rests(w)) continue;
                Free(w, _sim.Things.Range(0f, 15f));
                w.Role = StaffSystem.RoleOf(w);
                WorkGrid.Find(w.Position, Home(w), 1.5f, w.Path);
            }
        }

        // 종이 울렸다. 들고 있던 물건은 더미로 돌려놓는다. 송장과 상자는 근무가 치운다.
        public void StopAll()
        {
            foreach (var w in State.Workers)
            {
                BarnSystem.Digest(w);
                if (!Rests(w)) GiveUp(w);
            }
        }

        // 이 역할의 AI를 뺀다. 번호가 자리와 같아야 해서 다시 맞춘다. AI가 아무것도 들지 않은, 쉬는 시간과 근무 사이에만 부른다.
        public void Remove(WorkerRole role)
        {
            State.Workers.RemoveAll(w => w.Role == role);
            for (int i = 0; i < State.Workers.Count; i++) State.Workers[i].Id = i;
        }

        // ---------- 빈자리 ----------

        // 직원이 10마리보다 적으면 쉬는 시간의 빈자리를 일하지 않는 햄스터로 채운다. 마당에서 걸어 들어오고, 근무가 시작되면 사라진다.
        private void FillSeats()
        {
            Remove(WorkerRole.Filler);
            for (int i = _sim.Staff.Count; i < WorkMap.Seats; i++)
            {
                var at = new Vector3(22.6f, 0f, 3f);
                for (int k = 0; k < 12; k++)
                {
                    var spot = YardPlace();
                    if (!WorkGrid.Open(spot)) continue;
                    at = spot;
                    break;
                }
                State.Workers.Add(new SimWorker { Id = State.Workers.Count, Role = WorkerRole.Filler, Position = at, YawDeg = _sim.Things.Range(360), Stroll = _sim.Things.Range(0f, 8f) });
            }
        }

        // ---------- 도우미 ----------

        // 이긴 아저씨와 아주머니가 엔딩까지 일한다. 이긴 쉬는 시간에는 보스의 모습이 아직 남아 있어서, 목록에만 넣고(Away) 다음 근무부터 나온다.
        private void CallHelpers()
        {
            if (State.Boss.Won) Call(HelperKind.Uncle, StaffTask.Load);
            if (State.Lady.Won) Call(HelperKind.Lady, StaffTask.Pack);
        }

        private void Call(HelperKind kind, StaffTask best)
        {
            if (Helper(kind) != null) return;
            int index = (int)kind - 1, locker = WorkMap.LockerCount + index;
            var w = new SimWorker { Id = State.Workers.Count, Helper = kind, Name = StaffSystem.HelperName + index, Locker = locker };
            StaffSystem.SetBest(w.Ranks, best);
            w.Role = StaffSystem.RoleOf(w);
            State.Workers.Add(w);
            Leave(w);
            State.Lockers[locker].Open = true;   // 전용 사물함이 열린다. 다음 쉬는 시간부터는 직원의 것처럼 닫혀 있다
        }

        public SimWorker Helper(HelperKind kind)
        {
            foreach (var w in State.Workers) if (w.Helper == kind) return w;
            return null;
        }

        // 도우미가 판에서 빠진다. 아무것도 닿지 않는 곳에 둔다.
        public void Leave(SimWorker w)
        {
            _sim.Chases.End(w);
            Free(w, 1f);
            w.Away = true;
            w.Position = WorkMap.Nowhere;
            w.Moved = Vector3.zero;
            w.Stun = w.Down = w.FlingTime = w.Panic = 0f;
            w.Seeing = -1;
        }

        public void Return(SimWorker w)
        {
            w.Away = false;
            w.Position = new Vector3(w.Helper == HelperKind.Lady ? 7.8f : 8.6f, 0f, 12.6f);
            w.YawDeg = 220f;
        }

        // 기다리는 자리. 담당하는 일터 근처다.
        private Vector3 Home(SimWorker w)
        {
            float x = _sim.Things.Range(-1.6f, 1.6f), z = _sim.Things.Range(-1.2f, 1.2f);
            switch (w.Role)
            {
                case WorkerRole.Finder: return new Vector3(-7f + x * 3f, 0f, -6.6f + z * 3f);
                case WorkerRole.Clerk: return new Vector3(-13f + x, 0f, 6f + z);
                default: return new Vector3(-4.5f + x * 1.5f, 0f, 9.5f + z);
            }
        }

        private Vector3 RandomPlace()
        {
            for (int i = 0; i < 12; i++)
            {
                var at = new Vector3(_sim.Things.Range(-16f, 11f), 0f, _sim.Things.Range(-13f, 13f));
                if (WorkGrid.Open(at) && !WorkMap.InCafe(at)) return at;
            }
            return new Vector3(2f, 0f, 4f);
        }

        // ---------- 한 틱 ----------

        public void Step()
        {
            float dt = _sim.TickDt;
            bool working = State.Shift.Phase == ShiftPhase.Working;
            CallHelpers();
            foreach (var w in State.Workers)
            {
                if (w.Away) continue;
                w.Moved = Vector3.zero;
                if (w.SparedTime > 0f) w.SparedTime -= dt;
                if (w.Safe > 0f) w.Safe -= dt;
                if (w.Panic > 0f) w.Panic -= dt;
                if (w.PanicRest > 0f) w.PanicRest -= dt;
                if (w.TypeRest > 0f) w.TypeRest -= dt;
                bool chewing = _sim.Barn.StepFed(w, dt);
                if (w.Down > 0f || w.Stun > 0f)
                {
                    if (w.FlingTime > 0f) StepFling(w, dt);
                    if (w.Down > 0f && w.Down <= dt) w.Safe = Tuning.SafeSeconds;
                    w.Down -= dt;
                    w.Stun -= dt;
                    continue;
                }
                if (chewing) continue;   // 해바라기씨를 볼에 넣는 동안은 하던 일도 멈춘다. 든 것은 그대로다(SYS-14)
                if (w.Mood != WorkerMood.Calm) _sim.Chases.Step(w, dt);
                else if (State.Shift.Lunch && CafeSystem.Diner(w)) _sim.Cafe.StepDiner(w, dt);
                else if (w.Role == WorkerRole.Guest || w.Role == WorkerRole.Filler) StepIdle(w, dt, false);
                else if (Rests(w)) StepRest(w, dt);
                else if (w.Stage == WorkerStage.Idle) StepIdle(w, dt, working);
                else if (working) StepJob(w, dt);
                else GiveUp(w);
            }
            KeepApart();
        }

        private void StepIdle(SimWorker w, float dt, bool working)
        {
            bool late = State.Shift.Phase != ShiftPhase.Break && !WorkMap.InHall(w.Position);   // 밖에 있다 근무가 시작되면 뛰어 들어온다
            if (working)
            {
                if (w.Hurry > 0f) w.Hurry -= dt;
                if (w.Loaf > 0f)
                {
                    StepLoaf(w, dt);
                    return;
                }
                w.Timer -= dt;
                if (w.Timer <= 0f)
                {
                    if (Choose(w)) return;
                    w.Timer = 1f;   // 할 일이 없으면 1초마다 다시 본다
                }
                StepChore(w, dt, w.Panic > 0f || late || w.Hurry > 0f ? Tuning.WorkerRun : Tuning.WorkerWalk * _sim.Barn.Rate(w));
                return;
            }
            if (State.Shift.Phase == ShiftPhase.Clearing)   // 종이 울리면 그 자리에 서서 환호하거나 고개를 숙인다(P-220)
            {
                w.Path.Clear();
                return;
            }
            bool rest = State.Shift.Phase == ShiftPhase.Break;
            if (rest && StepLocker(w, dt)) return;
            if (w.Path.Count > 0) Walk(w, dt, w.Panic > 0f || late ? Tuning.WorkerRun : Tuning.WorkerWalk * 0.7f);
            if (rest && w.Path.Count == 0) LookAround(w, dt);
            w.Stroll -= dt;
            if (w.Stroll > 0f || w.Path.Count > 0) return;
            // 가만히 서 있지 않는다. 쉬는 시간에는 40~60초마다 멀리 자리를 옮긴다.
            w.Stroll = rest ? _sim.Things.Range(40f, 60f) : _sim.Things.Range(7f, 13f);
            var to = !rest ? Home(w) : _sim.Things.Range(Tuning.BarnVisit) == 0 ? WorkMap.BarnGuard : _sim.Things.Range(10) == 0 ? WorkMap.LockerStands[_sim.Things.Range(WorkMap.LockerStands.Length)] : _sim.Things.Range(4) == 0 ? YardPlace() : RandomPlace();   // 쉴 때는 네 번에 한 번 마당으로 나간다
            if (rest || ThingSystem.Flat(w.Position, to) < 6f || _sim.Things.Range(3) == 0) WorkGrid.Find(w.Position, to, 0.6f, w.Path);
            else w.YawDeg = _sim.Things.Range(360);
        }

        // ---------- 자기 사물함 ----------

        // 직원과 도우미만 자기 사물함이 있다.
        public static bool HasLocker(SimWorker w) => w.Locker >= 0;

        // 자기 사물함 앞에 서서 뒤적이는 중인지
        public static bool AtLocker(SimWorker w) => w.LockerTime > 0f && w.Path.Count == 0 && w.Mood == WorkerMood.Calm && w.Panic <= 0f && w.Stun <= 0f && w.Down <= 0f && ThingSystem.Flat(w.Position, WorkMap.LockerStand(w.Locker)) < 0.9f;

        // 주인이 열어 보고 있는 사물함인지. 문은 보이기만 열리고, 물건을 꺼내려면 그대로 빠루로 따야 한다.
        public bool Checking(int locker)
        {
            if (State.Shift.Phase != ShiftPhase.Break || locker < 0) return false;
            var owner = _sim.Staff.Owner(locker);
            return owner != null && AtLocker(owner);
        }

        // 쉬는 시간이 시작됐다. 한꺼번에 몰리지 않게 가는 때를 흩어 놓는다.
        public void BeginBreak()
        {
            FillSeats();
            foreach (var w in State.Workers)
            {
                if (!HasLocker(w)) continue;
                w.LockerTime = 0f;
                w.LockerWait = _sim.Things.Range(Tuning.LockerFirst.x, Tuning.LockerFirst.y);
            }
        }

        // 때가 되면 자기 사물함에 가서 뒤적인다. 가는 중이거나 뒤적이는 중이면 true. 놀라거나 쫓느라 길을 벗어났으면 진정한 뒤 다시 간다.
        private bool StepLocker(SimWorker w, float dt)
        {
            if (!HasLocker(w)) return false;
            if (w.LockerTime <= 0f)
            {
                w.LockerWait -= dt;
                if (w.LockerWait > 0f || w.Panic > 0f) return false;
                w.LockerWait = _sim.Things.Range(Tuning.LockerAgain.x, Tuning.LockerAgain.y);
                w.LockerTime = _sim.Things.Range(Tuning.LockerLook.x, Tuning.LockerLook.y);
                w.Travel = 0f;
                w.Path.Clear();
            }
            if (w.Panic > 0f) return false;
            if (AtLocker(w))
            {
                w.LockerTime -= dt;
                Face(w, WorkMap.LockerInside(w.Locker), dt);
                if (w.LockerTime <= 0f) w.Stroll = _sim.Things.Range(1f, 3f);   // 다 봤으면 비켜 준다
                return true;
            }
            var stand = WorkMap.LockerStand(w.Locker);
            if (w.Travel > 60f || (w.Path.Count == 0 && !WorkGrid.Find(w.Position, stand, 0.4f, w.Path)))
            {
                w.LockerTime = 0f;   // 누가 막아서 못 가면 다음에 간다
                w.Path.Clear();
                return false;
            }
            if (ThingSystem.Flat(w.Path[w.Path.Count - 1], stand) > 0.01f) w.Path.Add(stand);
            Walk(w, dt, Tuning.WorkerWalk * 0.7f);
            return true;
        }

        // ---------- 놀기와 둘러보기 ----------

        // 논다: 한자리에서 졸거나 춤춘다(P-209). 맞으면 다시 일하고(P-113), 아무도 때리지 않으면 LoafSeconds 뒤에 스스로 일한다.
        private void StepLoaf(SimWorker w, float dt)
        {
            if (w.Path.Count > 0) Walk(w, dt, w.Panic > 0f ? Tuning.WorkerRun : Tuning.StrollSpeed);
            w.Loaf -= dt;
            if (w.Loaf <= 0f) w.Timer = 0f;
        }

        // 다음 일을 기다리는 동안 맡은 일터를 돌아다니며 뒤적인다(SYS-09 49번). 일하는 양에는 들어가지 않는다.
        private void StepChore(SimWorker w, float dt, float speed)
        {
            if (w.Path.Count > 0)
            {
                Walk(w, dt, speed);
                return;
            }
            if (w.Busy > 0f)
            {
                w.Busy -= dt;
                Face(w, w.Look, dt);
                return;
            }
            var stand = ChoreSpot(w, out float reach);
            w.Busy = _sim.Things.Range(2f, 4.5f);
            WorkGrid.Find(w.Position, stand, reach, w.Path);
        }

        // 노랑은 더미의 무더기, 파랑은 인쇄기·받는 자리·포장 테이블, 빨강은 트럭 앞과 테이블 오른쪽을 본다.
        private Vector3 ChoreSpot(SimWorker w, out float reach)
        {
            reach = 0.6f;
            if (w.Role == WorkerRole.Finder)
            {
                var mound = WorkMap.Mounds[_sim.Things.Range(WorkMap.Mounds.Length)];
                reach = 1.8f;
                w.Look = new Vector3(mound.x, 0f, mound.y);
                return w.Look;
            }
            int pick = _sim.Things.Range(3), slot = _sim.Things.Range(State.Table.Count);
            if (w.Role == WorkerRole.Clerk && pick == 0)
            {
                w.Look = WorkMap.PrinterFoot;
                return WorkMap.PrinterStand + new Vector3(0.9f, 0f, _sim.Things.Range(-0.6f, 1f));   // 쓰는 자리는 막지 않는다
            }
            if (w.Role == WorkerRole.Clerk && pick == 1)
            {
                w.Look = WorkMap.TraySlot(0);
                return WorkMap.TrayStand;
            }
            if (w.Role == WorkerRole.Loader && pick > 0)
            {
                int lane = _sim.Things.Range(WorkMap.Lanes);
                w.Look = new Vector3(WorkMap.LaneX(lane), 0f, WorkMap.TruckBack);
                return WorkMap.TruckStand(lane) + new Vector3(_sim.Things.Range(-0.8f, 0.8f), 0f, -0.9f);
            }
            w.Look = WorkMap.TableSlot(slot);
            return w.Role == WorkerRole.Clerk ? WorkMap.TableStand(slot) : WorkMap.TableBack(slot);
        }

        public static bool Loafing(SimWorker w) => w.Loaf > 0f && w.Stage == WorkerStage.Idle && !Rests(w);

        // 맞은 AI가 놀고 있었으면 정신을 차리고 곧바로 일하러 간다. 한동안은 일과 일 사이에 쉬지 않는다.
        private void Rouse(SimWorker w)
        {
            if (!Loafing(w)) return;
            w.Loaf = w.Timer = w.Busy = 0f;
            w.Hurry = Tuning.HurrySeconds;
            w.Path.Clear();
        }

        private bool MayLoaf(SimWorker w)
        {
            if (StaffSystem.Helps(w) || w.Hurry > 0f || BarnSystem.Boosted(w)) return false;   // 해바라기씨를 먹은 AI는 놀지 않는다
            int loafers = 0;
            foreach (var other in State.Workers) if (Loafing(other)) loafers++;
            return loafers < Tuning.Loafers(State.Shift.Crew) && _sim.Things.Range(0f, 1f) < _sim.Staff.LoafChance(w.Skills[(int)StaffSkill.Focus]);
        }

        // 쉬는 시간에 서 있는 AI는 4초마다 다른 쪽을 본다. 사물함을 터는 사람은 등을 보일 때를 노린다(SYS-11).
        private void LookAround(SimWorker w, float dt)
        {
            w.TurnWait -= dt;
            if (w.TurnWait <= 0f)
            {
                w.TurnWait = 4f;
                w.TurnTo = _sim.Things.Range(360);
            }
            w.YawDeg = Mathf.MoveTowardsAngle(w.YawDeg, w.TurnTo, 160f * dt);
        }

        private Vector3 YardPlace() => new Vector3(_sim.Things.Range(22f, 25f), 0f, _sim.Things.Range(1f, 16f));

        // 일하지 않는 AI는 제자리에 서 있는다. 자판기 앞의 한 마리는 40~60초마다 근처를 걷고 돌아온다(SYS-10 7번).
        private void StepRest(SimWorker w, float dt)
        {
            bool smoker = w.Role == WorkerRole.Smoker;
            int seat = 0;
            foreach (var other in State.Workers) if (other.Role == WorkerRole.Smoker && other.Id < w.Id) seat++;
            var home = smoker ? WorkMap.SmokerSpots[Mathf.Min(seat, WorkMap.SmokerSpots.Length - 1)] : WorkMap.BuyerSpot;
            float yaw = smoker ? WorkMap.SmokerYaws[Mathf.Min(seat, WorkMap.SmokerYaws.Length - 1)] : WorkMap.BuyerYaw;
            bool scared = smoker && _sim.Bosses.Scares;   // 아저씨와 싸우는 동안 밖에서 구경한다(SYS-12 19번)
            if (scared)
            {
                home = WorkMap.FleeSpots[Mathf.Min(seat, WorkMap.FleeSpots.Length - 1)];
                yaw = Mathf.Atan2(WorkMap.Den.center.x - w.Position.x, WorkMap.Den.center.z - w.Position.z) * Mathf.Rad2Deg;
            }
            if (!smoker)
            {
                const float away = 10f;
                float before = w.Stroll;
                w.Stroll -= dt;
                if (before > away && w.Stroll <= away)
                {
                    w.Spot = new Vector3(_sim.Things.Range(22.2f, 25f), 0f, _sim.Things.Range(6f, 15f));
                    w.Path.Clear();
                }
                else if (w.Stroll <= 0f)
                {
                    w.Stroll = away + _sim.Things.Range(40f, 60f);
                    w.Path.Clear();
                }
                if (w.Stroll <= away)
                {
                    home = w.Spot;
                    yaw = w.YawDeg;
                }
            }
            if (w.Path.Count > 0)
            {
                Walk(w, dt, scared ? Tuning.WorkerRun : Tuning.WorkerWalk);
                return;
            }
            if (ThingSystem.Flat(w.Position, home) > 0.35f)
            {
                if (WorkGrid.Find(w.Position, home, 0.45f, w.Path)) w.Path.Add(home);
                else w.Position = home;
                return;
            }
            w.YawDeg = Mathf.MoveTowardsAngle(w.YawDeg, yaw, 300f * dt);
            if (!smoker || w.Smoking || scared) return;
            w.Relight -= dt;
            if (w.Relight <= 0f) w.Smoking = true;
        }

        public Vector3 VelocityOf(SimWorker w) => w.Moved;

        // 맞거나 부딪혔다. 떨어뜨린 것은 1초 뒤에 다시 주워 하던 일을 이어 한다(50번). 누가 가져갔으면 새 일을 고른다.
        // slapper: 싸대기를 때린 플레이어. 물고 있던 담배가 날아가고, 쫓아오던 AI는 멈추고 돌아간다(SYS-12 2번, 13번).
        public void Hit(SimWorker w, Vector3 push, bool fall, int slapper = -1)
        {
            if (w.Down > 0f || CafeSystem.Hidden(w)) return;
            _sim.Cafe.Knock(w, push);
            if (fall) w.Down = Tuning.DownSeconds;
            else w.Stun = Mathf.Min(Tuning.MaxStunSeconds, Mathf.Max(0f, w.Stun) + Tuning.StunSeconds);
            State.Events.Add(new SimEvent { Type = SimEventType.WorkerHit, PlayerId = -1, Id = w.Id, Amount = fall ? 1f : 0f, To = push });
            for (int i = 0; i < 5; i++) Nudge(w, push * 0.2f);
            if (slapper >= 0 && Loafing(w) && State.Shift.Phase == ShiftPhase.Working && State.Shift.Woken < UpgradeTable.WakeMost(_sim.Upgrades.Level(UpgradeKind.Wake))) State.Shift.Woken++;   // 깨우기 수당(P-267)
            Rouse(w);
            if (w.Job == WorkerJob.Type)
            {
                // 인쇄기에서 밀려났다. 치던 것은 취소되고 종이는 줄지 않는다(85번).
                Free(w, 1f);
                w.TypeRest = Tuning.ClerkAwaySeconds;
                State.Shift.PrintTimer = Mathf.Max(State.Shift.PrintTimer, Tuning.ClerkAwaySeconds);
            }
            if (slapper >= 0 && w.Smoking) _sim.Chases.Knock(w, slapper, push);
            else if (!fall && (w.Mood == WorkerMood.Chase || w.Mood == WorkerMood.Swing)) _sim.Chases.End(w);
            var held = w.Held >= 0 ? _sim.Thing(w.Held) : null;
            if (held == null || held.Holder != HolderBase + w.Id) return;
            if (held.Loose) _sim.Pack.Scatter(held, w.Position + Vector3.up * 0.7f, push * 2f, -1);
            else _sim.Things.Throw(held, w.Position + Vector3.up * 0.7f, push * 3f + Vector3.up * 1.2f);
            w.Held = -1;
            if (w.Job == WorkerJob.Fetch)
            {
                Free(w, 1f);   // 박스 묶음은 그 자리에 두고 새로 고른다
                return;
            }
            w.Target = held.Id;
            w.Stage = WorkerStage.ToSource;
            w.HandTime = 0.5f;
            w.Travel = 0f;
            w.Path.Clear();
            if (fall) w.Down += 1f;
            else w.Stun += 1f;
        }

        // 빠루에 맞았다. 떠올라 push만큼 날아가고 2.5초 뒤에 일어난다. 하던 일은 놓는다(SYS-11).
        public void Fling(SimWorker w, Vector3 push, int slapper)
        {
            if (w.Down > 0f) return;
            _sim.Chases.End(w);
            Hit(w, push.normalized * Tuning.SlapPush, true, slapper);
            if (!Rests(w)) GiveUp(w);
            w.Path.Clear();
            w.Down = Tuning.CrowbarDownSeconds;
            w.FlingTime = _flingSeconds;
            w.Fling = push / _flingSeconds;
        }

        private void StepFling(SimWorker w, float dt)
        {
            w.FlingTime = Mathf.Max(0f, w.FlingTime - dt);
            var to = w.Position + w.Fling * dt;
            to.y = 0f;
            if (!WorkGrid.Open(to) || _sim.Barn.Shut(to))
            {
                w.Fling *= -0.3f;   // 벽에 튕긴다
                to = w.Position;
            }
            float k = 1f - w.FlingTime / _flingSeconds;
            to.y = 4f * k * (1f - k);
            w.Position = to;
        }

        // 가까이에서 누가 맞거나 넘어지면 놀라 3초 동안 달린다. 한 번 놀라면 20초 동안은 다시 놀라지 않는다(51번).
        public void Startle(Vector3 at, SimWorker except)
        {
            foreach (var w in State.Workers)
            {
                if (w == except || w.Away || (Rests(w) && w.Role != WorkerRole.Filler) || w.Meal != DinerState.None || w.Mood != WorkerMood.Calm || w.PanicRest > 0f || w.Down > 0f || ThingSystem.Flat(w.Position, at) > Tuning.StartleReach) continue;
                w.Panic = Tuning.StartleSeconds;
                w.PanicRest = Tuning.StartleRestSeconds;
                if (w.Stage == WorkerStage.Idle) WorkGrid.Find(w.Position, RandomPlace(), 0.6f, w.Path);
            }
        }

        private void Free(SimWorker w, float wait)
        {
            w.Stage = WorkerStage.Idle;
            w.Job = WorkerJob.None;
            w.Held = w.Order = w.Target = w.Box = w.Lane = -1;
            w.Timer = wait;
            w.Stroll = 0.5f;
            w.Loaf = w.Busy = w.LockerTime = 0f;
            w.Run = false;
            w.Path.Clear();
        }

        private void Finish(SimWorker w)
        {
            // 쉬는 시간은 색이 아니라 방금 끝낸 일을 따른다. 찾기와 뽑기는 능력을 올리면 일하는 시간과 함께 줄고, 포장과 싣기는 일하는 시간만 준다(P-272).
            float wait = w.Helper == HelperKind.Uncle ? Tuning.UncleWait : w.Helper == HelperKind.Lady ? Tuning.LadyWait : w.Job == WorkerJob.Find ? Tuning.FinderWait : w.Job == WorkerJob.Load ? Tuning.LoaderWait : Tuning.ClerkWait;
            if (w.Job == WorkerJob.Find || w.Job == WorkerJob.Type) wait /= Skill(w, w.Job);
            bool loaf = MayLoaf(w);
            Free(w, w.Hurry > 0f ? 0.3f : wait * _sim.Things.Range(0.7f, 1.3f) * (BarnSystem.Boosted(w) ? Tuning.BoostWait : 1f));
            if (!loaf) return;
            w.Loaf = Tuning.LoafSeconds * _sim.Things.Range(0.8f, 1.2f);
            WorkGrid.Find(w.Position, Home(w), 0.6f, w.Path);   // 일터 옆에서 논다
        }

        // 하던 일을 놓는다. 물건은 더미로, 나머지는 앞 바닥으로.
        private void GiveUp(SimWorker w)
        {
            var held = w.Held >= 0 ? _sim.Thing(w.Held) : null;
            if (held != null && held.Holder == HolderBase + w.Id)
            {
                held.Position = w.Position + Vector3.up * 0.5f;
                held.Place = ThingPlace.Floor;
                held.Holder = -1;
                if (held.Type == ThingType.Goods && !held.Checked) _sim.Things.ReturnToPile(held);
                else _sim.Things.Toss(held, _sim.Things.RestPoint(held, w.Position + AimSystem.Look(w.YawDeg, 0f) * 0.75f), 0.25f, -1f, ThingPlace.Floor);
            }
            Free(w, 1f);
        }

        // ---------- 일 고르기 ----------

        // 먼저 온 트럭의 주문부터, 같은 트럭이면 먼저 나온 송장부터. 다른 AI가 맡은 주문은 고르지 않는다(43번).
        private bool Choose(SimWorker w)
        {
            for (int rank = 1; rank <= w.Ranks.Length; rank++)   // 1순위에 할 일이 없으면 2순위로 간다. 0(X)은 하지 않는다(P-271)
                for (int i = 0; i < w.Ranks.Length; i++) if (w.Ranks[i] == rank && Choose(w, (StaffTask)i)) return true;
            return false;
        }

        private bool Choose(SimWorker w, StaffTask task)
        {
            switch (task)
            {
                case StaffTask.Find: return ChooseFind(w);
                case StaffTask.Pack: return ChooseLabel(w) || ChooseFetch(w) || ChoosePack(w);
                case StaffTask.Print: return ChooseType(w);
                default: return ChooseLoad(w);
            }
        }

        // 일 하나를 하는 초. 도우미는 무슨 일이든 같다.
        private float Seconds(SimWorker w, float staff) => StaffSystem.Helps(w) ? Tuning.HelperSeconds : staff;

        // 이 일을 얼마나 빨리 하는지. 1이 기본이다.
        private static float Skill(SimWorker w, WorkerJob job)
        {
            switch (job)
            {
                case WorkerJob.Find: return StaffSystem.Scale(w, StaffSkill.Find);
                case WorkerJob.Type: return StaffSystem.Scale(w, StaffSkill.Print);
                case WorkerJob.Load: return StaffSystem.Scale(w, StaffSkill.Load);
                default: return StaffSystem.Scale(w, StaffSkill.Pack);
            }
        }

        private bool Finding(int order)
        {
            foreach (var w in State.Workers) if (w.Order == order && w.Job == WorkerJob.Find) return true;
            return false;
        }

        private bool Reserved(int thing)
        {
            foreach (var w in State.Workers) if (w.Target == thing || w.Box == thing) return true;
            return false;
        }

        private static bool Before(SimOrder a, SimOrder b) => b == null || a.Truck < b.Truck || (a.Truck == b.Truck && a.Id < b.Id);

        // 이 물건을 기다리는 주문에서, 이미 플레이어나 AI가 가지러 갔거나 들고 있는 수를 뺀 것
        private int Wanted(GoodsKind kind)
        {
            int count = _sim.Orders.Need(kind);
            foreach (var p in State.Players)
            {
                var held = p.Present ? _sim.Hands.Held(p) : null;
                if (held != null && held.Type == ThingType.Goods && held.Kind == kind && !held.Checked) count--;
            }
            foreach (var w in State.Workers)
            {
                var order = w.Job == WorkerJob.Find ? _sim.Orders.Get(w.Order) : null;
                if (order != null && order.Kind == kind) count--;
            }
            return count;
        }

        private bool ChooseFind(SimWorker w)
        {
            if (_sim.Rail.Broken) return false;   // 고칠 때까지 기다린다. AI는 고치지 못한다(P-226)
            SimOrder best = null;
            SimThing goods = null;
            foreach (var order in State.Orders)
            {
                if (order.Stage != OrderStage.Waiting || !Before(order, best) || Finding(order.Id) || Wanted(order.Kind) <= 0) continue;
                var available = NearestGoods(w, order.Kind);
                if (available == null) continue;   // 묻힌 것만 남은 종류는 건너뛰고 다음 주문을 찾는다
                best = order;
                goods = available;
            }
            return goods != null && Start(w, WorkerJob.Find, best.Id, goods.Id, goods.Position, 1.5f, WorkMap.RailStand, 0.5f, Seconds(w, Tuning.FindSeconds));
        }

        private SimThing NearestGoods(SimWorker w, GoodsKind kind)
        {
            SimThing best = null;
            float least = float.MaxValue;
            foreach (var thing in State.Things)
            {
                if (thing.Type != ThingType.Goods || thing.Kind != kind || thing.Checked || thing.Buried || (thing.Place != ThingPlace.Pile && thing.Place != ThingPlace.Floor) || !WorkMap.InHall(thing.Position) || Reserved(thing.Id)) continue;
                float d = ThingSystem.Flat(thing.Position, w.Position);
                if (d >= least) continue;
                least = d;
                best = thing;
            }
            return best;
        }

        // 송장을 기다리는 상자가 있고 맞는 송장이 인쇄기나 바닥에 있으면 붙이기부터 한다(46번).
        private bool ChooseLabel(SimWorker w)
        {
            SimOrder best = null;
            SimThing bestPaper = null, bestBox = null;
            foreach (var box in State.Things)
            {
                if (!LabelSystem.Bare(box) || Reserved(box.Id) || _sim.Labels.Busy(box.Id)) continue;
                foreach (var paper in State.Things)
                {
                    if (paper.Type != ThingType.Invoice || !paper.Good || Reserved(paper.Id) || (paper.Place != ThingPlace.Printer && (paper.Place != ThingPlace.Floor || !WorkMap.InHall(paper.Position)))) continue;
                    var order = _sim.Orders.Match(paper, box.Kind);
                    if (order == null || (best != null && (order == best || !Before(order, best)))) continue;
                    best = order;
                    bestPaper = paper;
                    bestBox = box;
                }
            }
            if (best == null) return false;
            bool hanging = bestPaper.Place == ThingPlace.Printer;
            if (!Start(w, WorkerJob.Label, -1, bestPaper.Id, hanging ? WorkMap.PrinterStand : bestPaper.Position, 0.9f, WorkMap.TableStand(bestBox.Slot), 0.4f, Seconds(w, Tuning.LabelSeconds))) return false;
            w.Box = bestBox.Id;
            return true;
        }

        // 받는 자리의 물건을 빈 박스에 넣는다. 바닥에 떨어진 검수한 물건도 줍는다.
        private bool ChoosePack(SimWorker w)
        {
            int slot = FreeCarton(w);
            if (slot < 0) return false;
            SimThing best = null;
            foreach (var thing in State.Things)
            {
                if (thing.Type != ThingType.Goods || !thing.Checked || Reserved(thing.Id) || (thing.Place != ThingPlace.Tray && (thing.Place != ThingPlace.Floor || !WorkMap.InHall(thing.Position)))) continue;
                if (best == null || (best.Place == ThingPlace.Tray && thing.Place == ThingPlace.Floor) || (best.Place == thing.Place && thing.RestTick < best.RestTick)) best = thing;
            }
            if (best == null) return false;
            bool tray = best.Place == ThingPlace.Tray;
            if (!Start(w, WorkerJob.Pack, -1, best.Id, tray ? WorkMap.TrayStand : best.Position, tray ? 0.5f : 1.1f, WorkMap.TableStand(slot), 0.4f, Seconds(w, Tuning.PackingSeconds))) return false;
            w.Lane = slot;
            return true;
        }

        // 다른 파랑이 맡지 않은 빈 박스의 자리. 없으면 -1.
        private int FreeCarton(SimWorker me)
        {
            for (int i = 0; i < State.Table.Count; i++)
            {
                bool taken = !State.Table[i].Open;
                foreach (var w in State.Workers) if (w != me && w.Job == WorkerJob.Pack && w.Lane == i) taken = true;
                if (!taken) return i;
            }
            return -1;
        }

        // 테이블에 박스가 없는 채로 한동안 지나면 접힌 박스를 가져온다(86번). 바닥에 남은 낱장부터 쓰고, 없으면 더미의 묶음을 푼다. 한 번에 한 마리만 간다.
        private bool ChooseFetch(SimWorker w)
        {
            if (State.Shift.NoCarton < Tuning.NoCartonSeconds) return false;
            foreach (var other in State.Workers) if (other.Job == WorkerJob.Fetch) return false;
            SimThing left = null;
            foreach (var thing in State.Things)
                if (thing.Loose && thing.Place == ThingPlace.Floor && WorkMap.InHall(thing.Position) && (left == null || thing.Count > left.Count)) left = thing;
            if (left == null && State.CartonStock <= 0) return false;
            if (!WorkGrid.Find(w.Position, left != null ? left.Position : WorkMap.CartonStand, left != null ? 1.1f : 0.5f, w.Path)) return false;
            w.Target = left != null ? left.Id : -1;
            w.Job = WorkerJob.Fetch;
            w.Stage = WorkerStage.ToSource;
            w.Busy = w.Travel = 0f;
            w.HandTime = 1f;
            return true;
        }

        private void StepFetch(SimWorker w, float dt)
        {
            if (w.Travel > 30f)
            {
                GiveUp(w);
                return;
            }
            switch (w.Stage)
            {
                case WorkerStage.ToSource:
                case WorkerStage.ToGoal:
                    if (!Walk(w, dt, Speed(w))) return;
                    w.Stage = w.Stage == WorkerStage.ToSource ? WorkerStage.AtSource : WorkerStage.AtGoal;
                    w.Timer = w.HandTime;
                    w.Travel = 0f;
                    return;
                case WorkerStage.AtSource:
                    var left = w.Target >= 0 ? _sim.Thing(w.Target) : null;
                    if (w.Target >= 0 && (left == null || left.Place != ThingPlace.Floor))
                    {
                        Free(w, 1f);   // 그사이 누가 집어 갔다
                        return;
                    }
                    Face(w, left != null ? left.Position : WorkMap.CartonPile.center, dt);
                    w.Timer -= dt * _sim.Barn.Rate(w);
                    if (w.Timer > 0f) return;
                    var bundle = left ?? _sim.Pack.TakeBundle(ThingType.Carton);
                    w.Target = -1;
                    if (bundle == null)
                    {
                        Free(w, 1f);
                        return;
                    }
                    bundle.Place = ThingPlace.Held;
                    bundle.Holder = HolderBase + w.Id;
                    w.Held = bundle.Id;
                    w.Stage = WorkerStage.ToGoal;
                    if (!WorkGrid.Find(w.Position, WorkMap.TableBack(2), 0.5f, w.Path)) GiveUp(w);
                    return;
                default:
                    Face(w, WorkMap.TableSlot(2), dt);
                    w.Timer -= dt * _sim.Barn.Rate(w);
                    if (w.Timer > 0f) return;
                    var held = _sim.Thing(w.Held);
                    if (held == null)
                    {
                        Free(w, 1f);
                        return;
                    }
                    if (!held.Loose)
                    {
                        _sim.Pack.Untie(held, -1);
                        w.Timer = 0.6f;
                        return;
                    }
                    // 빈 자리마다 한 장씩 놓는다. 남은 낱장은 테이블 끝의 바닥에 둔다.
                    for (int i = 0; i < State.Table.Count; i++)
                    {
                        if (!_sim.Pack.PutSheet(held, i)) continue;
                        if (w.Held < 0) Finish(w);   // 마지막 장이었다(ThingSystem.Remove가 손을 비운다)
                        else w.Timer = 0.6f;
                        return;
                    }
                    held.Position = w.Position + Vector3.up * 0.5f;
                    held.Place = ThingPlace.Floor;
                    _sim.Things.Toss(held, _sim.Things.RestPoint(held, WorkMap.SheetsLeft), 0.4f, 0.3f, ThingPlace.Floor);
                    w.Held = -1;
                    Finish(w);
                    return;
            }
        }

        // 한동안 아무도 송장을 뽑지 않으면 대신 친다. 한 번에 한 마리만 간다(P-225).
        private bool ChooseType(SimWorker w)
        {
            if (w.TypeRest > 0f || !_sim.Printer.ClerkMayType) return false;
            foreach (var other in State.Workers) if (other.Job == WorkerJob.Type) return false;
            if (!WorkGrid.Find(w.Position, WorkMap.PrinterStand, 0.5f, w.Path)) return false;
            w.Job = WorkerJob.Type;
            w.Stage = WorkerStage.ToSource;
            w.Busy = 0f;
            w.Travel = 0f;
            w.HandTime = Seconds(w, Tuning.ClerkPrintSeconds) * _sim.Things.Range(0.8f, 1.25f) / Skill(w, WorkerJob.Type);
            return true;
        }

        private void StepType(SimWorker w, float dt)
        {
            // 가는 동안 누가 쓰기 시작했으면 그만둔다. 치기 시작한 뒤에는 플레이어가 와도 비키지 않는다(P-237).
            if ((w.Stage == WorkerStage.ToSource && _sim.Printer.PlayerTyping) || w.Travel > 60f)
            {
                GiveUp(w);
                return;
            }
            if (w.Stage == WorkerStage.ToSource)
            {
                if (!Walk(w, dt, Speed(w))) return;
                w.Stage = WorkerStage.AtSource;
                w.Timer = w.HandTime;
                w.Travel = 0f;
                return;
            }
            Face(w, WorkMap.PrinterSlot, dt);
            w.Timer -= dt * _sim.Barn.Rate(w);
            if (w.Timer > 0f) return;
            _sim.Printer.PrintByClerk();
            Finish(w);
        }

        private bool Loading(int order)
        {
            foreach (var w in State.Workers) if (w.Order == order && w.Job == WorkerJob.Load) return true;
            return false;
        }

        private bool ChooseLoad(SimWorker w)
        {
            SimOrder best = null;
            SimThing bestBox = null;
            foreach (var order in State.Orders)
            {
                if (order.Stage != OrderStage.Labeled || !Before(order, best) || Loading(order.Id) || !_sim.Trucks.CanTouch(order.Truck)) continue;
                SimThing box = null;
                foreach (var thing in State.Things)
                    if (thing.Type == ThingType.Box && thing.Order == order.Id && (thing.Place == ThingPlace.Table || (thing.Place == ThingPlace.Floor && WorkMap.InHall(thing.Position)))) box = thing;
                if (box == null) continue;
                best = order;
                bestBox = box;
            }
            if (best == null) return false;
            var truck = _sim.Trucks.Get(best.Truck);
            if (!_sim.Trucks.HasRoom(truck.Lane)) return false;
            if (!Start(w, WorkerJob.Load, best.Id, bestBox.Id, bestBox.Place == ThingPlace.Table ? WorkMap.TableBack(bestBox.Slot) : bestBox.Position, bestBox.Place == ThingPlace.Table ? 0.4f : 1.1f, WorkMap.TruckStand(truck.Lane), 0.6f, Seconds(w, Tuning.LoadSeconds))) return false;
            w.Lane = truck.Lane;
            int left = 0;
            foreach (var order in State.Orders) if (order.Truck == best.Truck && order.Stage != OrderStage.Loaded) left++;
            w.Run = left == 1 && truck.Printed >= Tuning.Orders(State.Shift.Number);   // 트럭의 마지막 상자(51번)
            return true;
        }

        // 두 길의 길이를 재고, 남는 시간을 집고 놓는 데 나눠 쓴다.
        private bool Start(SimWorker w, WorkerJob job, int order, int target, Vector3 source, float sourceReach, Vector3 goal, float goalReach, float seconds)
        {
            if (!WorkGrid.Find(w.Position, source, sourceReach, _scratch)) return false;
            float walk = WorkGrid.Length(w.Position, _scratch);
            var middle = _scratch[_scratch.Count - 1];
            w.Path.Clear();
            w.Path.AddRange(_scratch);
            if (!WorkGrid.Find(middle, goal, goalReach, _scratch))
            {
                w.Path.Clear();
                return false;
            }
            walk += WorkGrid.Length(middle, _scratch);
            w.Job = job;
            w.Order = order;
            w.Target = target;
            w.Busy = 0f;
            w.Stage = WorkerStage.ToSource;
            w.Travel = 0f;
            w.HandTime = Mathf.Max(0.5f, (seconds * _sim.Things.Range(0.8f, 1.25f) / Skill(w, job) - walk / Tuning.WorkerWalk) * 0.5f);
            return true;
        }

        // ---------- 일하기 ----------

        private void StepJob(SimWorker w, float dt)
        {
            if (w.Job == WorkerJob.Type)
            {
                StepType(w, dt);
                return;
            }
            if (w.Job == WorkerJob.Fetch)
            {
                StepFetch(w, dt);
                return;
            }
            if (w.Held >= 0)
            {
                var held = _sim.Thing(w.Held);
                if (held == null || held.Holder != HolderBase + w.Id)
                {
                    Free(w, 1f);
                    return;
                }
            }
            switch (w.Stage)
            {
                case WorkerStage.ToSource:
                    if (!SourceReady(w)) GiveUp(w);
                    else if (Walk(w, dt, Speed(w))) Arrive(w, WorkerStage.AtSource);
                    break;
                case WorkerStage.AtSource:
                    if (!SourceReady(w))
                    {
                        GiveUp(w);
                        break;
                    }
                    if (w.Stage != WorkerStage.AtSource) break;   // 다른 것을 찾아 다시 걷는다
                    Face(w, _sim.Thing(w.Target).Position, dt);
                    w.Timer -= dt * _sim.Barn.Rate(w);
                    if (w.Timer <= 0f) Take(w);
                    break;
                case WorkerStage.ToGoal:
                    if (!GoalReady(w)) GiveUp(w);
                    else if (Walk(w, dt, Speed(w))) Arrive(w, WorkerStage.AtGoal);
                    break;
                case WorkerStage.AtGoal:
                    if (!GoalReady(w))
                    {
                        GiveUp(w);
                        break;
                    }
                    if (w.Stage != WorkerStage.AtGoal) break;
                    Face(w, GoalPoint(w), dt);
                    w.Timer -= dt * _sim.Barn.Rate(w);
                    if (w.Timer <= 0f) Deliver(w);
                    break;
            }
            if (w.Travel > 30f) GiveUp(w);
        }

        private float Speed(SimWorker w) => (w.Run || w.Panic > 0f ? Tuning.WorkerRun : Tuning.WorkerWalk * _sim.Barn.Rate(w)) * StaffSystem.Scale(w, StaffSkill.Walk);

        private void Arrive(SimWorker w, WorkerStage stage)
        {
            // 오는 동안 상자가 밀려났으면 다시 쫓아간다.
            var target = stage == WorkerStage.AtSource ? _sim.Thing(w.Target) : w.Job == WorkerJob.Label ? _sim.Thing(w.Box) : null;
            if (target != null && target.Place != ThingPlace.Printer && target.Place != ThingPlace.Tray && target.Place != ThingPlace.Table && ThingSystem.Flat(target.Position, w.Position) > 1.9f)
            {
                if (!WorkGrid.Find(w.Position, target.Position, 1.1f, w.Path)) GiveUp(w);
                return;
            }
            w.Stage = stage;
            w.Timer = w.HandTime;
            w.Travel = 0f;
        }

        // 집으려던 것이 아직 그대로 있는지. 플레이어가 먼저 집었으면 다른 일을 고른다(44번).
        private bool SourceReady(SimWorker w)
        {
            var thing = _sim.Thing(w.Target);
            if (thing == null) return false;
            var order = _sim.Orders.Get(w.Order);
            switch (w.Job)
            {
                case WorkerJob.Find:
                    if (thing.Cover > 0f || (thing.Place != ThingPlace.Pile && thing.Place != ThingPlace.Floor && !Moving(thing))) return Again(w);
                    return StillWanted(w, order);
                case WorkerJob.Pack: return thing.Type == ThingType.Goods && thing.Checked && (thing.Place == ThingPlace.Tray || thing.Place == ThingPlace.Floor || Moving(thing));
                case WorkerJob.Label:
                    // 인쇄기에 걸려 있던 송장이 떨어졌으면 다시 걸어가 줍는다
                    if (thing.Place != ThingPlace.Printer && thing.Place != ThingPlace.Floor && !Moving(thing)) return false;
                    return _sim.Orders.Match(thing, _sim.Thing(w.Box)?.Kind ?? thing.Kind) != null;
                default: return order != null && order.Stage == OrderStage.Labeled && (thing.Place == ThingPlace.Floor || thing.Place == ThingPlace.Table || Moving(thing)) && _sim.Trucks.CanTouch(order.Truck);
            }
        }

        // 떨어뜨린 것이 구르거나 더미가 내려앉는 중
        private static bool Moving(SimThing thing) => thing.Place == ThingPlace.Fly || (thing.Place == ThingPlace.Toss && thing.Next != ThingPlace.Truck);

        private bool StillWanted(SimWorker w, SimOrder order) => order != null && order.Stage == OrderStage.Waiting && Wanted(order.Kind) >= 0;

        // 같은 물건을 다른 데서 찾는다.
        private bool Again(SimWorker w)
        {
            var order = _sim.Orders.Get(w.Order);
            if (!StillWanted(w, order)) return false;
            var goods = NearestGoods(w, order.Kind);
            if (goods == null || !WorkGrid.Find(w.Position, goods.Position, 1.5f, w.Path)) return false;
            w.Target = goods.Id;
            w.Stage = WorkerStage.ToSource;
            return true;
        }

        private bool GoalReady(SimWorker w)
        {
            var order = _sim.Orders.Get(w.Order);
            switch (w.Job)
            {
                case WorkerJob.Find: return StillWanted(w, order);
                case WorkerJob.Pack:
                    if (State.Table[w.Lane].Open) return true;
                    int free = FreeCarton(w);   // 그 박스를 누가 먼저 썼으면 다른 빈 박스로
                    if (free < 0 || !WorkGrid.Find(w.Position, WorkMap.TableStand(free), 0.4f, w.Path)) return false;
                    w.Lane = free;
                    w.Stage = WorkerStage.ToGoal;
                    return true;
                case WorkerJob.Label:
                    var box = _sim.Thing(w.Box);
                    var paper = _sim.Thing(w.Held);
                    if (paper == null) return false;
                    if (LabelSystem.Bare(box) && !Labeling(box.Id) && _sim.Orders.Match(paper, box.Kind) != null) return true;
                    // 누가 그 상자를 먼저 처리했으면 같은 송장이 맞는 다른 상자를 찾는다.
                    foreach (var other in State.Things)
                    {
                        if (!LabelSystem.Bare(other) || other == box || Reserved(other.Id) || Labeling(other.Id) || _sim.Orders.Match(paper, other.Kind) == null) continue;
                        if (!WorkGrid.Find(w.Position, WorkMap.TableStand(other.Slot), 0.4f, w.Path)) return false;
                        w.Box = other.Id;
                        w.Stage = WorkerStage.ToGoal;
                        return true;
                    }
                    return false;
                default: return order != null && _sim.Trucks.Get(order.Truck) != null;
            }
        }

        // 플레이어가 타이밍 바로 붙이고 있는 상자
        private bool Labeling(int box)
        {
            foreach (var p in State.Players) if (p.LabelBox == box) return true;
            return false;
        }

        private Vector3 GoalPoint(SimWorker w)
        {
            switch (w.Job)
            {
                case WorkerJob.Find: return WorkMap.RailPoint(0f);
                case WorkerJob.Pack: return WorkMap.TableSlot(w.Lane);
                case WorkerJob.Label:
                    var box = _sim.Thing(w.Box);
                    return box != null ? box.Position : w.Position;
                default: return new Vector3(WorkMap.LaneX(w.Lane), 0f, WorkMap.TruckBack);
            }
        }

        private void Take(SimWorker w)
        {
            var thing = _sim.Thing(w.Target);
            if (Moving(thing)) return;   // 내려앉는 중이면 멈출 때까지 기다린다
            _sim.Things.TakeAway(thing);
            thing.Place = ThingPlace.Held;
            thing.Holder = HolderBase + w.Id;
            thing.YawDeg = 0f;
            w.Held = thing.Id;
            w.Target = -1;
            _sim.Emit(SimEventType.ThingPicked, -1, thing);
            Vector3 goal;
            float reach;
            switch (w.Job)
            {
                case WorkerJob.Find: goal = WorkMap.RailStand; reach = 0.5f; break;
                case WorkerJob.Pack: goal = WorkMap.TableStand(w.Lane); reach = 0.4f; break;
                case WorkerJob.Label: goal = WorkMap.TableStand(Mathf.Max(0, _sim.Thing(w.Box)?.Slot ?? 0)); reach = 0.4f; break;
                default: goal = WorkMap.TruckStand(w.Lane); reach = 0.6f; break;
            }
            w.Stage = WorkerStage.ToGoal;
            w.Travel = 0f;
            if (!WorkGrid.Find(w.Position, goal, reach, w.Path)) GiveUp(w);
        }

        private void Deliver(SimWorker w)
        {
            var held = _sim.Thing(w.Held);
            switch (w.Job)
            {
                case WorkerJob.Find:
                    if (_sim.Rail.Broken)
                    {
                        w.Timer = 1f;   // 레일 앞에서 기다린다. 30초가 지나면 더미로 돌려놓는다
                        w.Travel += 1f;
                        return;
                    }
                    held.Thrower = -1;
                    _sim.Rail.Put(held);
                    break;
                case WorkerJob.Pack:
                    bool fragile = GoodsRules.Fragile(held.Kind);
                    if (!_sim.Pack.PutGoods(held, w.Lane, -1))
                    {
                        GiveUp(w);
                        return;
                    }
                    if (fragile) held.Wrapped = true;   // AI는 취급 주의 물건에 뽁뽁이를 빠뜨리지 않는다
                    break;
                case WorkerJob.Label:
                    var box = _sim.Thing(w.Box);
                    if (!LabelSystem.Bare(box) || !_sim.Orders.Label(held, box))
                    {
                        GiveUp(w);
                        return;
                    }
                    _sim.Emit(SimEventType.BoxLabeled, -1, box);
                    break;
                default:
                    if (!_sim.Trucks.CanTouch(_sim.Orders.Get(w.Order).Truck) || !_sim.Trucks.PutByWorker(held, w.Lane, StaffSystem.Helps(w)))
                    {
                        GiveUp(w);   // 놓을 자리가 없으면 트럭 앞에 내려놓고 다른 일을 고른다(§7)
                        return;
                    }
                    break;
            }
            w.Held = -1;
            Finish(w);
        }

        // ---------- 걷기 ----------

        // 길을 따라 걷는다. 다 왔으면 true.
        public bool Walk(SimWorker w, float dt, float speed)
        {
            w.Travel += dt;
            float step = speed * dt;
            while (w.Path.Count > 0)
            {
                var to = w.Path[0] - w.Position;
                to.y = 0f;
                float d = to.magnitude;
                if (d > 0.01f) w.YawDeg = Mathf.MoveTowardsAngle(w.YawDeg, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 420f * dt);
                if (d > step + 0.12f)
                {
                    w.Position += to / d * step;
                    w.Moved = to / d * speed;
                    return false;
                }
                w.Path.RemoveAt(0);
            }
            return true;
        }

        public static void Face(SimWorker w, Vector3 at, float dt)
        {
            float x = at.x - w.Position.x, z = at.z - w.Position.z;
            if (x * x + z * z > 0.01f) w.YawDeg = Mathf.MoveTowardsAngle(w.YawDeg, Mathf.Atan2(x, z) * Mathf.Rad2Deg, 420f * dt);
        }

        // 겹치지 않게 서로 비킨다. 마주 오면 오른쪽으로 비켜 지나간다. 플레이어에게 닿으면 AI가 밀린다.
        private void KeepApart()
        {
            for (int i = 0; i < State.Workers.Count; i++)
            {
                var a = State.Workers[i];
                for (int j = i + 1; j < State.Workers.Count; j++)
                {
                    var b = State.Workers[j];
                    float d = ThingSystem.Flat(a.Position, b.Position);
                    if (d >= _spread) continue;
                    var way = Away(a.Position, b.Position, d, i) * (Mathf.Min(0.05f, _spread - d) * 0.5f);
                    Nudge(a, way);
                    Nudge(b, -way);
                }
                foreach (var p in State.Players)
                {
                    if (!p.Present || p.Position.y > 0.45f) continue;   // 설비 위에 선 사람은 밀지 않는다(P-245)
                    float d = ThingSystem.Flat(a.Position, p.Position);
                    if (d < 0.68f) Nudge(a, Away(a.Position, p.Position, d, i) * (0.68f - d));
                }
            }
        }

        private static Vector3 Away(Vector3 me, Vector3 other, float d, int salt)
        {
            var way = d > 0.01f ? new Vector3(me.x - other.x, 0f, me.z - other.z) / d : AimSystem.Look(salt * 77f, 0f);
            return Quaternion.Euler(0f, 35f, 0f) * way;
        }

        private static void Nudge(SimWorker w, Vector3 by)
        {
            if (w.Meal != DinerState.None && w.Meal != DinerState.Coming) return;   // 식당 자리에 앉은 AI는 밀리지 않는다
            var to = w.Position + by;
            if (WorkGrid.Open(to)) w.Position = to;
        }
    }
}
