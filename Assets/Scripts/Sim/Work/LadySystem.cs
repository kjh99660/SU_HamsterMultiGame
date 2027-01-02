using UnityEngine;

namespace Assets.Scripts
{
    // 식당 아주머니가 화나는 과정과 싸움(SYS-13 15~45번). 수치는 DATA-05이고 WorkTuning에 있다.
    // 맞은 횟수, 기절, 깨우기는 흡연장과 같은 칸과 규칙(BossSystem)을 쓴다. 두 싸움은 따로 센다.
    public sealed class LadySystem
    {
        private readonly GameSim _sim;

        public LadySystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;
        private SimLady Lady => _sim.State.Lady;

        public int Limit => _sim.Upgrades.Hits(Tuning.FaintHits[Mathf.Clamp(Lady.Crew - 1, 0, Tuning.FaintHits.Length - 1)]);

        // 남은 체력의 단계: 0 처음, 1은 2/3 아래, 2는 1/3 아래
        public int Phase => Lady.Hp * 3 <= Lady.MaxHp ? 2 : Lady.Hp * 3 <= Lady.MaxHp * 2 ? 1 : 0;

        public void Begin()
        {
            State.Lady = new SimLady { Won = Lady.Won, Stage = LadyStage.Serving, Position = WorkMap.LadySpot, YawDeg = 0f };
        }

        public void End()
        {
            if (Lady.Fighting) Revive();
            State.Lady = new SimLady { Won = Lady.Won };   // 이긴 기록은 엔딩까지 남는다
        }

        private void Go(LadyStage stage)
        {
            Lady.Stage = stage;
            Lady.Timer = 0f;
        }

        // ---------- 화나기 ----------

        // 식판 하나를 뺏거나 엎었다. 다 함께 한 것을 합쳐서 센다(16번). 5개가 되면 싸운다.
        public void Anger()
        {
            if (Lady.Stage != LadyStage.Serving || Lady.Won) return;   // 이긴 뒤에는 못 본 척한다(40번)
            Lady.Anger++;
            State.Events.Add(new SimEvent { Type = SimEventType.LadyBanged, PlayerId = -1, Id = -1, Amount = Lady.Anger, To = Lady.Position });
            if (Lady.Anger >= Tuning.LadyPatience) Start();
        }

        private void Start()
        {
            Lady.Crew = Mathf.Clamp(State.PlayerCount, 1, 4);
            Lady.Hp = Lady.MaxHp = Tuning.LadyHits[Mathf.Clamp(Lady.Crew - 1, 0, Tuning.LadyHits.Length - 1)];
            Lady.From = Lady.Position;
            Lady.To = WorkMap.LadyLanding;
            Lady.Clock = Lady.Empty = Lady.GuardWait = 0f;
            Lady.Gap = Tuning.BossFirstSeconds;
            Lady.TargetA = Lady.TargetB = -1;
            Go(LadyStage.Leap);
            foreach (var p in State.Players)
            {
                if (!WorkMap.InCafe(p.Position)) continue;
                p.Hits = 0;
                p.HitCalm = 0f;
            }
            _sim.Cafe.Hide();
            State.Events.Add(new SimEvent { Type = SimEventType.LadyStarted, PlayerId = -1, Id = -1, To = Lady.Position });
        }

        // 싸대기, 빠루, 던진 것에 맞았다. count: 싸대기로 몇 대인지(36번). from: 때린 자리
        public void Hurt(int count, Vector3 from)
        {
            if (Lady.Stage == LadyStage.Serving)
            {
                Anger();   // 배식대 너머로 때려도 하나로 센다(18번)
                return;
            }
            if (!Lady.Fighting || Lady.Stage == LadyStage.Leap) return;
            if (Lady.Stage == LadyStage.Guard && Vector3.Dot(Flat(from - Lady.Position), AimSystem.Look(Lady.YawDeg, 0f)) > 0f)
            {
                State.Events.Add(new SimEvent { Type = SimEventType.LadyBlocked, PlayerId = -1, Id = -1, To = Lady.Position });
                return;   // 솥뚜껑에 막혔다. 뒤로 돌아가 때려야 한다(32번)
            }
            Lady.Hp = Mathf.Max(0, Lady.Hp - count);
            State.Events.Add(new SimEvent { Type = SimEventType.LadyHurt, PlayerId = -1, Id = -1, Amount = count, To = Lady.Position });
            if (Lady.Hp <= 0) Win();
        }

        // 개발자 모드: 싸움을 시작하고, 누를 때마다 체력이 2/3, 1/3, 0이 된다(44번).
        public void Cheat()
        {
            if (Lady.Stage == LadyStage.Serving && !Lady.Won)
            {
                Lady.Anger = Tuning.LadyPatience - 1;
                Anger();
                return;
            }
            if (!Lady.Fighting || Lady.Stage == LadyStage.Leap) return;
            int phase = Phase, goal = phase == 0 ? Lady.MaxHp * 2 / 3 : phase == 1 ? Lady.MaxHp / 3 : 0;
            Hurt(Mathf.Max(1, Lady.Hp - goal), Lady.Position - AimSystem.Look(Lady.YawDeg, 0f));
        }

        // ---------- 한 틱 ----------

        public void Step()
        {
            if (!Lady.Here) return;
            float dt = _sim.TickDt;
            Lady.Timer += dt;
            if (Lady.Clap > 0f) Lady.Clap -= dt;
            if (Lady.Stage == LadyStage.Leap || Lady.Stage == LadyStage.Return)
            {
                StepLeap(dt);
                return;
            }
            if (!Lady.Fighting) return;
            StepShots(dt);
            if (Judge(dt)) return;
            Lady.Clock += dt;
            switch (Lady.Stage)
            {
                case LadyStage.Walk:
                    Lady.GuardWait -= dt;
                    Approach(dt);
                    if (Phase >= 1 && Lady.GuardWait <= 0f && Lady.TargetB < 0) Go(LadyStage.Guard);
                    else if (Lady.Clock >= Lady.Gap) BeginAttack();
                    break;
                case LadyStage.Windup:
                    StepWindup(dt);
                    break;
                default:
                    var near = Nearest();
                    if (near != null) Turn(near.Position - Lady.Position, Tuning.LadyGuardTurn * dt);
                    if (Lady.Timer < Tuning.LadyGuardSeconds) break;
                    Lady.GuardWait = _sim.Things.Range(9f, 13f);
                    Go(LadyStage.Walk);
                    break;
            }
        }

        // 배식대를 뛰어넘는다.
        private void StepLeap(float dt)
        {
            float k = Mathf.Clamp01(Lady.Timer / Tuning.LadyLeapSeconds);
            Lady.Position = Vector3.Lerp(Lady.From, Lady.To, k) + Vector3.up * (7f * k * (1f - k));
            Turn(Lady.To - Lady.From, 720f * dt);
            Lady.Clock += dt;
            if (k < 1f) return;
            bool home = Lady.Stage == LadyStage.Return;
            Lady.Position = Lady.To;
            if (home) Lady.YawDeg = 0f;
            Go(home ? LadyStage.Serving : LadyStage.Walk);
        }

        // 식당 안에 깨어 있는 사람이 없으면 2초 뒤에 진다. 밖에 친구가 있으면 10초를 기다린다(41번). 싸움이 끝났으면 true.
        private bool Judge(float dt)
        {
            bool inside = false, outside = false, fallen = false;
            foreach (var p in State.Players)
            {
                if (!p.Present) continue;
                bool here = WorkMap.InCafe(p.Position);
                if (p.Out) fallen |= here;
                else if (here) inside = true;
                else outside = true;
            }
            Lady.Empty = inside ? 0f : Lady.Empty + dt;
            if (inside || Lady.Empty < (outside || !fallen ? Tuning.BossEmptySeconds : Tuning.BossLoseSeconds)) return false;
            if (fallen) Lose();
            else Leave();   // 아무도 없다. 배식대로 돌아가고 센 것은 0이 된다(§7)
            return true;
        }

        private void Revive()
        {
            foreach (var p in State.Players)
            {
                if (!WorkMap.InCafe(p.Position)) continue;
                _sim.Bosses.Lift(p);
            }
        }

        // 배식대로 돌아간다. 식판이 새로 놓인다.
        private void Leave()
        {
            Lady.Shots.Clear();
            Lady.Anger = 0;
            Lady.TargetA = Lady.TargetB = -1;
            Lady.From = new Vector3(Lady.Position.x, 0f, Lady.Position.z);
            Lady.To = WorkMap.LadySpot;
            Go(LadyStage.Return);
            _sim.Cafe.Refill();
        }

        private void Win()
        {
            Revive();
            Lady.Won = true;   // 다음 근무부터 도우미로 일한다(WorkerSystem.CallHelpers)
            Lady.Clap = Tuning.LadyClapSeconds;
            Leave();
            State.Events.Add(new SimEvent { Type = SimEventType.LadyBeaten, PlayerId = -1, Id = -1, To = Lady.Position });
        }

        // 식당에 있던 사람은 문 밖에서 깨어난다. 주머니에 든 것은 잃지 않는다(42번).
        private void Lose()
        {
            foreach (var p in State.Players)
            {
                if (!WorkMap.InCafe(p.Position)) continue;
                bool fallen = p.Out;
                _sim.Bosses.Lift(p);
                if (!fallen) continue;
                p.Position = WorkMap.CafeGate + new Vector3((p.Id - 1.5f) * 0.9f, 0f, 0f);
                p.LastPosition = p.Position;
                p.Velocity = Vector3.zero;
                if (p.Present) State.Events.Add(new SimEvent { Type = SimEventType.PlayerMoved, PlayerId = p.Id, Id = -1, To = p.Position, Amount = 0f });
            }
            Leave();
            State.Events.Add(new SimEvent { Type = SimEventType.LadyTriumphed, PlayerId = -1, Id = -1, To = WorkMap.CafeGate });
        }

        // ---------- 노리기와 걷기 ----------

        private SimPlayer PlayerAt(int id) => id >= 0 && id < State.Players.Count ? State.Players[id] : null;
        private static bool Awake(SimPlayer p) => p != null && p.Present && !p.Out && WorkMap.InCafe(p.Position);
        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private int Pick(int except)
        {
            int count = 0;
            foreach (var p in State.Players) if (Awake(p) && p.Id != except) count++;
            if (count == 0) return -1;
            int n = _sim.Things.Range(count);
            foreach (var p in State.Players) if (Awake(p) && p.Id != except && n-- == 0) return p.Id;
            return -1;
        }

        private SimPlayer Nearest()
        {
            SimPlayer best = null;
            float least = float.MaxValue;
            foreach (var p in State.Players)
            {
                if (!Awake(p)) continue;
                float d = ThingSystem.Flat(p.Position, Lady.Position);
                if (d >= least) continue;
                least = d;
                best = p;
            }
            return best;
        }

        private void Turn(Vector3 way, float most)
        {
            if (Flat(way).sqrMagnitude > 0.001f) Lady.YawDeg = Mathf.MoveTowardsAngle(Lady.YawDeg, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, most);
        }

        private void Approach(float dt)
        {
            if (!Awake(PlayerAt(Lady.TargetA))) Lady.TargetA = Pick(-1);
            var p = PlayerAt(Lady.TargetA);
            var goal = p != null ? p.Position : WorkMap.CafeArena.center;
            var way = Flat(goal - Lady.Position);
            float d = way.magnitude, stop = p != null ? Tuning.BossStopReach : 0.2f;
            if (d > 0.05f) Turn(way, 420f * dt);
            if (d > stop) Lady.Position = WorkMap.KeepInCafe(Lady.Position + way / d * Mathf.Min(Tuning.BossWalk * dt, d - stop), WorkMap.BossRadius);
        }

        // ---------- 공격 ----------

        private void BeginAttack()
        {
            Lady.TargetA = Pick(-1);
            if (Lady.TargetA < 0) return;
            Lady.TargetB = Lady.Crew >= Tuning.BossTwoTargets ? Pick(Lady.TargetA) : -1;
            Lady.Clock = 0f;
            Lady.Gap = Tuning.LadyGaps[Mathf.Min(Phase, Tuning.LadyGaps.Length - 1)][Mathf.Clamp(Lady.Crew, 1, 4) - 1] * _sim.Things.Range(0.85f, 1.15f);
            Windup(Lady.TargetA);
        }

        // 공격을 고르고 0.6초 동안 동작을 보인다(26번). 멀어서 닿지 않는 공격은 던지기로 바꾼다(§6).
        private void Windup(int target)
        {
            var p = PlayerAt(target);
            var way = Flat(p.Position - Lady.Position);
            float d = way.magnitude, luck = _sim.Things.Range(0f, 1f);
            Lady.Attack = Phase == 0 ? (luck < 0.35f ? LadyAttack.Tray : luck < 0.7f ? LadyAttack.Ladle : LadyAttack.Paddle)
                : luck < 0.25f ? LadyAttack.Tray : luck < 0.5f ? LadyAttack.Ladle : luck < 0.75f ? LadyAttack.Paddle : LadyAttack.Dish;
            if (Lady.Attack == LadyAttack.Paddle && d > Tuning.PaddleReach) Lady.Attack = LadyAttack.Tray;
            if (Lady.Attack == LadyAttack.Dish && d > Tuning.DishReach) Lady.Attack = LadyAttack.Ladle;
            Lady.TargetA = target;
            Lady.Aim = d > 0.05f ? way / d : AimSystem.Look(Lady.YawDeg, 0f);
            bool thrown = Lady.Attack == LadyAttack.Tray || Lady.Attack == LadyAttack.Ladle;
            Lady.Back = thrown && d < Tuning.LadyBackReach ? Tuning.LadyBackStep : 0f;
            Go(LadyStage.Windup);
            State.Events.Add(new SimEvent { Type = SimEventType.LadyReady, PlayerId = target, Id = (int)Lady.Attack, To = Lady.Position });
        }

        private void StepWindup(float dt)
        {
            Turn(Lady.Aim, 720f * dt);
            if (Lady.Back > 0f)
            {
                float step = Mathf.Min(Lady.Back, Tuning.LadyBackStep / Tuning.BossWindupSeconds * dt);   // 던지기 전에 뒤로 폴짝 물러난다(27번)
                Lady.Back -= step;
                Lady.Position = WorkMap.KeepInCafe(Lady.Position - Lady.Aim * step, WorkMap.BossRadius);
            }
            if (Lady.Timer < Tuning.BossWindupSeconds) return;
            Unleash();
            int next = Lady.TargetB;
            Lady.TargetB = -1;
            if (next >= 0 && Awake(PlayerAt(next))) Windup(next);   // 첫째 공격이 나가는 순간 둘째 동작을 시작한다(34번)
            else Go(LadyStage.Walk);
        }

        private void Unleash()
        {
            State.Events.Add(new SimEvent { Type = SimEventType.LadyAttacked, PlayerId = Lady.TargetA, Id = (int)Lady.Attack, To = Lady.Position });
            switch (Lady.Attack)
            {
                case LadyAttack.Tray:
                    Shoot(LadyAttack.Tray, Lady.Aim);
                    break;
                case LadyAttack.Ladle:
                    var p = PlayerAt(Lady.TargetA);   // 던지는 순간에 다시 겨눈다
                    var way = p != null ? Flat(p.Position - Lady.Position) : Lady.Aim;
                    Shoot(LadyAttack.Ladle, way.sqrMagnitude > 0.01f ? way.normalized : Lady.Aim);
                    break;
                case LadyAttack.Paddle:
                    Sweep(Tuning.PaddleReach, true);
                    break;
                default:
                    Sweep(Tuning.DishReach, false);
                    break;
            }
        }

        private void Shoot(LadyAttack kind, Vector3 way) =>
            Lady.Shots.Add(new LadyShot { Id = Lady.NextShot++, Kind = kind, Position = Lady.Position + way * 0.7f + Vector3.up * 0.6f, Way = way });

        // 앞쪽 90도 안의 모두가 맞는다. 식탁 위에 있어도 맞는다. 밥주걱은 밥풀이 붙고, 반찬은 휘청이기만 한다(30번, 31번).
        private void Sweep(float reach, bool rice)
        {
            foreach (var p in State.Players)
            {
                if (!Awake(p)) continue;
                var way = Flat(p.Position - Lady.Position);
                float d = way.magnitude;
                if (d > reach || (d > 0.2f && Vector3.Dot(way / d, Lady.Aim) < 0.707f)) continue;
                var push = _sim.Slaps.Push(Lady.Position, p.Position, Lady.Aim);
                if (!rice)
                {
                    if (p.Shield <= 0f && p.Stun <= 0f) _sim.Slaps.Hit(p, push, false);
                    continue;
                }
                if (_sim.Bosses.Hit(p, push, Limit)) p.Rice = Tuning.RiceSeconds;
            }
        }

        // ---------- 날아가는 식판과 국자 ----------

        private void StepShots(float dt)
        {
            for (int i = Lady.Shots.Count - 1; i >= 0; i--)
            {
                var shot = Lady.Shots[i];
                shot.Age += dt;
                bool tray = shot.Kind == LadyAttack.Tray;
                shot.Position += shot.Way * ((tray ? Tuning.TraySpeed : Tuning.LadleSpeed) * dt);
                bool gone = shot.Age >= Tuning.ShotSeconds || Rebound(shot, tray ? 0.3f : 0.12f);
                if (!gone)
                    foreach (var p in State.Players)
                    {
                        if (!Awake(p) || p.Down > 0f || p.Position.y > 1.2f || ThingSystem.Flat(p.Position, shot.Position) > (tray ? 0.3f : 0.12f) + WorkMap.BodyRadius * 0.8f) continue;
                        _sim.Bosses.Hit(p, shot.Way * Tuning.SlapPush, Limit);
                        gone = true;
                        break;
                    }
                if (!gone) continue;
                State.Events.Add(new SimEvent { Type = SimEventType.LadyShotGone, PlayerId = -1, Id = (int)shot.Kind, To = shot.Position });
                Lady.Shots.RemoveAt(i);
            }
        }

        // 벽과 식탁에 닿으면 튕긴다. 세 번째에는 떨어져 사라지고, 국자는 튕기지 않는다(28번, 29번). 사라져야 하면 true.
        private bool Rebound(LadyShot shot, float radius)
        {
            Vector3 low = WorkMap.CafeArena.min, high = WorkMap.CafeArena.max, at = shot.Position, way = shot.Way;
            if (at.x < low.x + radius) way.x = Mathf.Abs(way.x);
            else if (at.x > high.x - radius) way.x = -Mathf.Abs(way.x);
            if (at.z < low.z + radius) way.z = Mathf.Abs(way.z);
            else if (at.z > high.z - radius) way.z = -Mathf.Abs(way.z);
            if (way == shot.Way) return false;
            shot.Way = way;
            shot.Position = new Vector3(Mathf.Clamp(at.x, low.x + radius, high.x - radius), at.y, Mathf.Clamp(at.z, low.z + radius, high.z - radius));
            shot.Bounces++;
            if (shot.Kind != LadyAttack.Tray || shot.Bounces > Tuning.TrayBounces) return true;
            State.Events.Add(new SimEvent { Type = SimEventType.TrayBounced, PlayerId = -1, Id = shot.Id, To = shot.Position });
            return false;
        }
    }
}
