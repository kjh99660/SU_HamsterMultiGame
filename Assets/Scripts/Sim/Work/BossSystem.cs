using UnityEngine;

namespace Assets.Scripts
{
    // 흡연장 아저씨와의 싸움, 기절과 깨우기(SYS-12 16~45번). 수치는 DATA-05이고 WorkTuning에 있다.
    // 맞은 횟수는 SimPlayer.Hits, 기절은 SimPlayer.Out으로 센다. 식당 아주머니(LadySystem)도 같은 칸과 Hit, Wake, Lift를 쓴다.
    public sealed class BossSystem
    {
        public const float MouthHeight = 0.85f;

        private readonly GameSim _sim;

        public BossSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;
        private SimBoss Boss => _sim.State.Boss;

        // 흡연장의 AI가 밖에 나가 있어야 하는지(19번)
        public bool Scares => Boss.Fighting || Boss.Calm > 0f;

        // 몇 대에서 기절하는지
        public int Limit => _sim.Upgrades.Hits(Tuning.FaintHits[Row(Tuning.FaintHits.Length)]);

        private int Row(int length) => Mathf.Clamp(Boss.Crew - 1, 0, length - 1);

        // 남은 체력의 단계: 0 처음, 1은 2/3 아래, 2는 1/3 아래
        public int Phase => Boss.Hp * 3 <= Boss.MaxHp ? 2 : Boss.Hp * 3 <= Boss.MaxHp * 2 ? 1 : 0;

        // ---------- 쉬는 시간과 근무 ----------

        // 이긴 아저씨는 흡연장에 서 있지 않는다. 도우미로 센터를 돌아다닌다(WorkerSystem.CallHelpers).
        public void BeginBreak()
        {
            Boss.Stage = Boss.Won ? BossStage.Away : BossStage.Idle;
            Boss.Position = WorkMap.BossSpot;
            Boss.YawDeg = WorkMap.BossYaw;
            Boss.Lost = false;
            Boss.Flinch = Boss.Calm = 0f;
        }

        public void BeginShift()
        {
            Quiet();
            Boss.Stage = BossStage.Away;
            Boss.Calm = 0f;
        }

        // ---------- 맞기 ----------

        // 싸대기, 빠루, 던진 것에 맞았다. count: 싸대기로 몇 대인지(33번)
        public void Hurt(int count)
        {
            if (Boss.Stage == BossStage.Away || Boss.Stage == BossStage.Beaten) return;
            if (!Boss.Fighting && !Provoke()) return;
            Boss.Hp = Mathf.Max(0, Boss.Hp - count);
            State.Events.Add(new SimEvent { Type = SimEventType.BossHurt, PlayerId = -1, Id = -1, Amount = count, To = Boss.Position });
            if (Boss.Hp <= 0) Win();
        }

        // 담배를 뺏으려고 손을 댔다. 싸움만 시작되고 때린 것으로 세지 않는다(17번).
        public void Touch()
        {
            if (Boss.Stage == BossStage.Idle) Provoke();
        }

        // 싸움을 시작한다. 이미 이겼거나 졌으면 시작하지 않는다(41번, 44번).
        private bool Provoke()
        {
            if (Boss.Won || Boss.Lost)
            {
                Boss.Flinch = 1.6f;
                State.Events.Add(new SimEvent { Type = SimEventType.BossSnubbed, PlayerId = -1, Id = -1, Amount = Boss.Won ? 1f : 0f, To = Boss.Position });
                return false;
            }
            Boss.Crew = Mathf.Clamp(State.PlayerCount, 1, 4);
            Boss.Hp = Boss.MaxHp = Tuning.BossHits[Row(Tuning.BossHits.Length)];
            Boss.Stage = BossStage.Walk;
            Boss.Clock = 0f;
            Boss.Gap = Tuning.BossFirstSeconds;
            Boss.TargetA = Boss.TargetB = -1;
            Boss.Empty = Boss.Alone = 0f;
            foreach (var p in State.Players)
            {
                if (WorkMap.InCafe(p.Position)) continue;   // 식당에서 싸우는 사람은 따로 센다
                p.Hits = 0;
                p.HitCalm = 0f;
            }
            foreach (var w in State.Workers)
            {
                _sim.Chases.End(w);
                if (w.Role == WorkerRole.Smoker) w.Path.Clear();
            }
            State.Events.Add(new SimEvent { Type = SimEventType.BossStarted, PlayerId = -1, Id = -1, To = Boss.Position });
            return true;
        }

        // 개발자 모드(F7): 싸움을 시작하고, 누를 때마다 체력이 2/3, 1/3, 0이 된다(45번).
        public void Cheat()
        {
            if (Boss.Stage == BossStage.Idle)
            {
                Provoke();
                return;
            }
            if (!Boss.Fighting) return;
            int phase = Phase;
            int goal = phase == 0 ? Boss.MaxHp * 2 / 3 : phase == 1 ? Boss.MaxHp / 3 : 0;
            Hurt(Mathf.Max(1, Boss.Hp - goal));
        }

        // ---------- 한 틱 ----------

        public void Step()
        {
            float dt = _sim.TickDt;
            bool fighting = Boss.Fighting || State.Lady.Fighting;
            foreach (var p in State.Players)
            {
                if (p.Cough > 0f) p.Cough -= dt;
                if (p.Shield > 0f) p.Shield -= dt;
                if (p.Out)
                {
                    p.Down = 1f;   // 깨울 때까지 누워 있다
                    continue;
                }
                if (p.Hits == 0 || fighting) continue;   // 싸우는 동안에는 저절로 차지 않는다. 자리를 벗어나도 같다
                p.HitCalm += dt;
                if (p.HitCalm < Tuning.HitFadeSeconds) continue;
                p.HitCalm = 0f;
                p.Hits--;
            }
            if (Boss.Flinch > 0f) Boss.Flinch -= dt;
            if (Boss.Calm > 0f) Boss.Calm -= dt;
            if (Boss.Stage == BossStage.Idle && Boss.Flinch <= 0f) GoHome(dt);
            if (!Boss.Fighting) return;
            StepHazards(dt);
            if (Judge(dt)) return;
            Boss.Clock += dt;
            switch (Boss.Stage)
            {
                case BossStage.Walk:
                    Approach(dt);
                    if (Boss.Clock >= Boss.Gap) BeginAttack();
                    break;
                case BossStage.Windup:
                    Face(PlayerAt(Boss.TargetA), dt);
                    Boss.Timer += dt;
                    if (Boss.Timer >= Tuning.BossWindupSeconds) Unleash();
                    break;
                default:
                    Boss.Timer += dt;
                    if (Boss.Attack == BossAttack.Smoke) StepPounce(dt);
                    else StepDonuts(dt);
                    break;
            }
        }

        // 이기고 지는 것을 본다. 싸움이 끝났으면 true.
        private bool Judge(float dt)
        {
            bool awake = false, inside = false, fallen = false;
            foreach (var p in State.Players)
            {
                if (!p.Present) continue;
                if (WorkMap.InCafe(p.Position)) continue;
                if (p.Out)
                {
                    fallen = true;
                    continue;
                }
                awake = true;
                if (WorkMap.InDen(p.Position)) inside = true;
            }
            Boss.Alone = awake ? 0f : Boss.Alone + dt;
            Boss.Empty = inside ? 0f : Boss.Empty + dt;
            if (Boss.Alone < Tuning.BossLoseSeconds && Boss.Empty < Tuning.BossEmptySeconds) return false;
            if (fallen) Lose();
            else
            {
                // 모두 나갔다. 없던 일이 된다(43번)
                Quiet();
                Boss.Stage = BossStage.Idle;
            }
            return true;
        }

        // 연기와 꽁초를 치우고, 기절한 사람을 일으킨다.
        private void Quiet()
        {
            if (Boss.Fighting) Boss.Calm = Tuning.SmokersBackSeconds;
            Boss.Hazards.Clear();
            Boss.Position.y = 0f;
            foreach (var p in State.Players)
            {
                if (!WorkMap.InCafe(p.Position)) Lift(p);
            }
        }

        // 싸움이 끝난 사람을 일으키고 맞은 횟수를 지운다.
        public void Lift(SimPlayer p)
        {
            if (p.Out)
            {
                p.Out = false;
                p.Down = 0f;
                p.Safe = Tuning.SafeSeconds;
            }
            p.Hits = 0;
            p.Cough = 0f;
            p.Rice = 0f;
        }

        // 지금 싸우고 있고 한 대만 더 맞으면 기절하는지. 화면과 소리가 알린다(36번). 처음부터 한 대뿐이면 싸움 내내 울리지 않게 알리지 않는다.
        public bool OnEdge(SimPlayer p) => !p.Out && p.Hits > 0 && Health(p) > 0 && p.Hits >= Health(p) - 1;

        // 지금 싸우는 보스에게 몇 대를 맞으면 기절하는지. 싸우고 있지 않으면 0(P-247)
        public int Health(SimPlayer p) => WorkMap.InCafe(p.Position) ? (State.Lady.Fighting ? _sim.Ladies.Limit : 0) : Boss.Fighting ? Limit : 0;

        private void Win()
        {
            Quiet();
            Boss.Stage = BossStage.Beaten;
            Boss.Won = true;
            State.Events.Add(new SimEvent { Type = SimEventType.BossBeaten, PlayerId = -1, Id = -1, To = Boss.Position });
        }

        // 기절해 있던 사람은 주머니에 든 것을 잃고 입구에서 깨어난다(42번).
        private void Lose()
        {
            foreach (var p in State.Players)
            {
                if (!p.Out || WorkMap.InCafe(p.Position)) continue;
                _sim.Hands.EmptyPocket(p);
                p.Position = WorkMap.DenGate + new Vector3(0f, 0f, (p.Id - 1.5f) * 0.9f);
                p.LastPosition = p.Position;
                p.Velocity = Vector3.zero;
                if (p.Present) State.Events.Add(new SimEvent { Type = SimEventType.PlayerMoved, PlayerId = p.Id, Id = -1, To = p.Position, Amount = WorkMap.DenGateYaw });
            }
            Quiet();
            Boss.Stage = BossStage.Idle;
            Boss.Lost = true;
            Boss.Flinch = 2.5f;
            State.Events.Add(new SimEvent { Type = SimEventType.BossTriumphed, PlayerId = -1, Id = -1, To = Boss.Position });
        }

        // ---------- 노리기와 걷기 ----------

        private SimPlayer PlayerAt(int id) => id >= 0 && id < State.Players.Count ? State.Players[id] : null;

        private static bool Awake(SimPlayer p) => p != null && p.Present && !p.Out && WorkMap.InDen(p.Position);

        // 안에 깨어 있는 사람 가운데 아무나. except는 빼고 고른다. 없으면 -1.
        private int Pick(int except)
        {
            int count = 0;
            foreach (var p in State.Players) if (Awake(p) && p.Id != except) count++;
            if (count == 0) return -1;
            int n = _sim.Things.Range(count);
            foreach (var p in State.Players) if (Awake(p) && p.Id != except && n-- == 0) return p.Id;
            return -1;
        }

        // 노린 사람의 1.5m 앞까지 걷는다. 안에 아무도 없으면 가운데로 간다(24번, §7).
        private void Approach(float dt)
        {
            if (!Awake(PlayerAt(Boss.TargetA))) Boss.TargetA = Pick(-1);
            var p = PlayerAt(Boss.TargetA);
            var goal = p != null ? p.Position : WorkMap.Den.center;
            goal.y = 0f;
            float stop = p != null ? Tuning.BossStopReach : 0.2f;
            var way = goal - Boss.Position;
            way.y = 0f;
            float d = way.magnitude;
            if (d > 0.05f) Turn(way, dt);
            if (d <= stop) return;
            Step(way / d * Mathf.Min(Tuning.BossWalk * dt, d - stop));
        }

        // 싸움이 끝나면 안쪽 제자리로 돌아가 입구 쪽을 본다.
        private void GoHome(float dt)
        {
            var way = WorkMap.BossSpot - Boss.Position;
            way.y = 0f;
            float d = way.magnitude;
            if (d < 0.05f)
            {
                Boss.YawDeg = Mathf.MoveTowardsAngle(Boss.YawDeg, WorkMap.BossYaw, 200f * dt);
                return;
            }
            Turn(way, dt);
            Step(way / d * Mathf.Min(Tuning.BossWalk * 0.6f * dt, d));
        }

        // 울타리와 재떨이를 피해 움직인다.
        private void Step(Vector3 by)
        {
            var to = WorkMap.KeepInDen(Boss.Position + by, WorkMap.BossRadius + 0.15f);
            var off = to - WorkMap.Ashtray;
            off.y = 0f;
            float d = off.magnitude, keep = WorkMap.BossRadius + 0.2f;
            if (d < keep)
            {
                var side = d > 0.01f ? off / d : Vector3.right;
                to = WorkMap.Ashtray + Quaternion.Euler(0f, 6f, 0f) * side * keep;   // 비껴 돌아간다
                to.y = 0f;
            }
            Boss.Position = to;
        }

        private void Turn(Vector3 way, float dt) => Boss.YawDeg = Mathf.MoveTowardsAngle(Boss.YawDeg, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 420f * dt);

        private void Face(SimPlayer p, float dt)
        {
            if (p != null) Turn(p.Position - Boss.Position, dt);
        }

        // ---------- 공격 ----------

        private void BeginAttack()
        {
            Boss.TargetA = Pick(-1);
            if (Boss.TargetA < 0) return;   // 안에 아무도 없으면 공격하지 않는다
            Boss.TargetB = Boss.Crew >= Tuning.BossTwoTargets ? Pick(Boss.TargetA) : -1;
            int phase = Phase;
            float luck = _sim.Things.Range(0f, 1f);
            Boss.Attack = phase == 0 ? BossAttack.Smoke
                : phase == 1 ? (luck < 0.7f ? BossAttack.Smoke : BossAttack.Donut)
                : luck < 0.4f ? BossAttack.Smoke : luck < 0.7f ? BossAttack.Donut : BossAttack.Butt;
            Boss.Stage = BossStage.Windup;
            Boss.Timer = Boss.Clock = 0f;
            Boss.Gap = Tuning.BossGaps[Mathf.Min(phase, Tuning.BossGaps.Length - 1)][Mathf.Clamp(Boss.Crew, 1, 4) - 1] * _sim.Things.Range(0.85f, 1.15f);
        }

        private void Unleash()
        {
            Boss.Stage = BossStage.Attack;
            Boss.Timer = 0f;
            Boss.Shots = 0;
            State.Events.Add(new SimEvent { Type = SimEventType.BossAttacked, PlayerId = Boss.TargetA, Id = (int)Boss.Attack, To = Boss.Position });
            if (Boss.Attack == BossAttack.Smoke)
            {
                Boss.AimA = Reach(Boss.TargetA);
                Puff(Boss.AimA);
                if (Boss.TargetB < 0) return;
                Boss.AimB = Reach(Boss.TargetB);
                Puff(Boss.AimB);
            }
            else if (Boss.Attack == BossAttack.Butt)
            {
                Scatter(Boss.TargetA);
                if (Boss.TargetB >= 0) Scatter(Boss.TargetB);
                Boss.Stage = BossStage.Walk;
            }
        }

        // 노린 사람의 자리. 8m보다 멀면 그쪽으로 8m 되는 곳이다(§7).
        private Vector3 Reach(int target)
        {
            var p = PlayerAt(target);
            var way = p != null ? p.Position - Boss.Position : Vector3.zero;
            way.y = 0f;
            return WorkMap.KeepInDen(Boss.Position + Vector3.ClampMagnitude(way, Tuning.BossReach), 0.3f);
        }

        private BossHazard Add(BossAttack kind, Vector3 at, Vector3 way)
        {
            var hazard = new BossHazard { Id = Boss.NextHazard++, Kind = kind, Position = at, Way = way };
            Boss.Hazards.Add(hazard);
            return hazard;
        }

        // 연기는 두 개까지다. 더 생기면 먼저 생긴 것이 사라진다(27번).
        private void Puff(Vector3 at)
        {
            Add(BossAttack.Smoke, at, Vector3.zero);
            int count = 0;
            for (int i = Boss.Hazards.Count - 1; i >= 0; i--)
                if (Boss.Hazards[i].Kind == BossAttack.Smoke && ++count > Tuning.SmokeMax) Boss.Hazards.RemoveAt(i);
        }

        private void Scatter(int target)
        {
            var middle = Reach(target);
            float turn = _sim.Things.Range(0f, 120f);
            var from = Boss.Position + Vector3.up * MouthHeight;
            for (int i = 0; i < 3; i++)
            {
                var off = AimSystem.Look(turn + i * 120f + _sim.Things.Range(-35f, 35f), 0f) * _sim.Things.Range(0.5f, Tuning.ButtSpread);
                Add(BossAttack.Butt, WorkMap.KeepInDen(middle + off, 0.25f), from);
            }
        }

        // 연기 속으로 뛰어들어 때린다. 노린 사람이 나갔으면 헛손질만 한다(26번, 31번).
        private void StepPounce(float dt)
        {
            const float leap = 0.3f;
            bool second = Boss.Shots == 1;
            var centre = second ? Boss.AimB : Boss.AimA;
            var p = PlayerAt(second ? Boss.TargetB : Boss.TargetA);
            bool caught = Awake(p) && ThingSystem.Flat(p.Position, centre) <= Tuning.SmokeRadius;
            var goal = centre;
            if (caught)
            {
                var back = Boss.Position - p.Position;
                back.y = 0f;
                goal = p.Position + (back.sqrMagnitude > 0.01f ? back.normalized : Vector3.back) * 0.95f;
            }
            goal = WorkMap.KeepInDen(new Vector3(goal.x, 0f, goal.z), WorkMap.BossRadius);
            float left = Tuning.PounceSeconds + (second ? Tuning.PounceGapSeconds : 0f) - Boss.Timer;
            Turn((caught ? p.Position : centre) - Boss.Position, dt);
            if (left > leap) return;
            if (left > 0f)
            {
                var flat = new Vector3(Boss.Position.x, 0f, Boss.Position.z);
                var at = Vector3.Lerp(flat, goal, dt / (left + dt));
                float k = 1f - left / leap;
                at.y = 2.4f * k * (1f - k);
                Boss.Position = at;
                return;
            }
            Boss.Position = goal;
            if (caught) Turn(p.Position - goal, 10f);
            State.Events.Add(new SimEvent { Type = SimEventType.BossSlapped, PlayerId = caught ? p.Id : -1, Id = -1, Amount = second ? -1f : 1f, To = goal });
            if (caught)
                foreach (var other in State.Players)
                {
                    if (!Awake(other) || (other != p && ThingSystem.Flat(other.Position, goal) > Tuning.BossSlapReach)) continue;
                    Hit(other, _sim.Slaps.Push(goal, other.Position, AimSystem.Look(Boss.YawDeg, 0f)), Limit);
                }
            Boss.Shots++;
            if (Boss.Shots >= (Boss.TargetB >= 0 ? 2 : 1)) Boss.Stage = BossStage.Walk;
        }

        // 고리 세 개를 0.3초 간격으로 분다. 불 때마다 다시 겨눈다(28번).
        private void StepDonuts(float dt)
        {
            Face(PlayerAt(Boss.TargetA), dt);
            if (Boss.Timer < Boss.Shots * Tuning.DonutGapSeconds) return;
            Blow(Boss.TargetA);
            if (Boss.TargetB >= 0) Blow(Boss.TargetB);
            Boss.Shots++;
            if (Boss.Shots >= 3) Boss.Stage = BossStage.Walk;
        }

        private void Blow(int target)
        {
            var p = PlayerAt(target);
            if (p == null) return;
            var way = p.Position - Boss.Position;
            way.y = 0f;
            way = way.sqrMagnitude > 0.01f ? way.normalized : AimSystem.Look(Boss.YawDeg, 0f);
            Add(BossAttack.Donut, Boss.Position + way * 0.6f + Vector3.up * 0.55f, way);
        }

        // ---------- 연기, 고리, 꽁초 ----------

        private void StepHazards(float dt)
        {
            for (int i = Boss.Hazards.Count - 1; i >= 0; i--)
            {
                var hazard = Boss.Hazards[i];
                hazard.Age += dt;
                bool gone;
                if (hazard.Kind == BossAttack.Smoke) gone = hazard.Age >= Tuning.SmokeSeconds;
                else if (hazard.Kind == BossAttack.Donut)
                {
                    hazard.Position += hazard.Way * Tuning.DonutSpeed * dt;
                    gone = hazard.Age * Tuning.DonutSpeed >= Tuning.BossReach || !WorkMap.InDen(hazard.Position) || Choke(hazard);
                }
                else gone = hazard.Age >= Tuning.ButtFlySeconds + Tuning.ButtSeconds || (hazard.Age >= Tuning.ButtFlySeconds && Burn(hazard));
                if (gone) Boss.Hazards.RemoveAt(i);
            }
        }

        // 고리에 맞으면 콜록거린다. 맞은 횟수에는 넣지 않는다.
        private bool Choke(BossHazard ring)
        {
            foreach (var p in State.Players)
            {
                if (!Awake(p) || p.Shield > 0f || p.Down > 0f || p.Position.y > 1f || ThingSystem.Flat(p.Position, ring.Position) > Tuning.DonutRadius + WorkMap.BodyRadius * 0.6f) continue;
                p.Cough = Tuning.CoughSeconds;
                State.Events.Add(new SimEvent { Type = SimEventType.PlayerCoughed, PlayerId = p.Id, Id = -1, To = p.Position });
                return true;
            }
            return false;
        }

        // 꽁초를 밟으면 1m 뛰어오르고 맞은 횟수가 는다. 밟은 꽁초는 꺼진다(29번).
        private bool Burn(BossHazard butt)
        {
            foreach (var p in State.Players)
            {
                if (!p.Present || p.Out || p.Down > 0f || p.Position.y > 0.25f || ThingSystem.Flat(p.Position, butt.Position) > Tuning.ButtReach) continue;
                State.Events.Add(new SimEvent { Type = SimEventType.PlayerHopped, PlayerId = p.Id, Id = -1, To = p.Position, Amount = 1f });
                Hit(p, Vector3.zero, Limit);
                return true;
            }
            return false;
        }

        // ---------- 기절과 깨우기 ----------

        // 보스에게 맞았다. 휘청이는 동안에는 또 맞아도 세지 않는다(35번). limit: 몇 대에서 기절하는지. 맞았으면 true.
        public bool Hit(SimPlayer p, Vector3 push, int limit)
        {
            if (p.Out || p.Shield > 0f || p.Stun > 0f || p.Down > 0f) return false;
            _sim.Chases.Knock(p, push);
            _sim.Hands.Drop(p, push);
            p.Hits++;
            p.HitCalm = 0f;
            if (p.Hits < limit)
            {
                p.Stun = Tuning.StunSeconds;
                State.Events.Add(new SimEvent { Type = SimEventType.PlayerHit, PlayerId = p.Id, Id = -1, To = push });
                return true;
            }
            p.Out = true;
            p.Falls++;
            p.Down = 1f;
            p.Cough = 0f;
            p.WakeSlaps = 0;
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerFainted, PlayerId = p.Id, Id = -1, To = push });
            return true;
        }

        // 동료가 때려 깨운다. 싸대기 2대, 빠루는 한 대면 된다(38번).
        public void Wake(SimPlayer p, int slaps)
        {
            if (!p.Out) return;
            p.WakeSlaps += slaps;
            if (p.WakeSlaps < Tuning.WakeSlaps) return;
            p.Out = false;
            p.Down = 0f;
            p.Hits /= 2;
            p.HitCalm = 0f;
            p.Shield = Tuning.WakeShieldSeconds;
            p.Safe = Tuning.SafeSeconds;
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerWoke, PlayerId = p.Id, Id = -1, To = p.Position });
        }
    }
}
