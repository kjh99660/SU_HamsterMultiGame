using UnityEngine;

namespace Assets.Scripts
{
    // 담배 장난과 쫓아와 때리기(SYS-12 1~15번). 쫓기는 어느 AI나 쓸 수 있다. 사물함을 털다 들켰을 때도 Anger를 부르면 된다.
    public sealed class ChaseSystem
    {
        private readonly GameSim _sim;

        public ChaseSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        // ---------- 담배 ----------

        // 물고 있는 담배를 뺏어 입에 문다. 이미 물고 있으면 더 뺏지 못한다(3번).
        public void Steal(SimPlayer p, SimWorker w)
        {
            if (!w.Smoking) return;
            if (p.Cigar > 0f)
            {
                _sim.Fail(p.Id, FailReason.HasCigar);
                return;
            }
            w.Smoking = false;
            w.Relight = Tuning.RelightSeconds;
            p.Cigar = Tuning.CigarSeconds;
            p.Thefts++;
            State.Events.Add(new SimEvent { Type = SimEventType.CigarStolen, PlayerId = p.Id, Id = w.Id, To = Mouth(w.Position, w.YawDeg) });
            Anger(w, p.Id, Tuning.AngrySeconds);
        }

        // 싸대기에 담배가 날아간다(2번). 휘청임이 끝나면 쫓아온다.
        public void Knock(SimWorker w, int slapper, Vector3 push)
        {
            if (!w.Smoking) return;
            w.Smoking = false;
            w.Relight = Tuning.RelightSeconds;
            Fly(Mouth(w.Position, w.YawDeg), push);
            Anger(w, slapper, 0.05f);
        }

        // 플레이어가 문 담배도 싸대기에 날아간다(5번).
        public void Knock(SimPlayer p, Vector3 push)
        {
            if (p.Cigar <= 0f) return;
            p.Cigar = 0f;
            Fly(Mouth(p.Position, p.YawDeg), push);
        }

        private void Fly(Vector3 from, Vector3 push) =>
            State.Events.Add(new SimEvent { Type = SimEventType.CigarFlew, PlayerId = -1, Id = -1, To = from, Amount = Mathf.Atan2(push.x, push.z) * Mathf.Rad2Deg });

        public static Vector3 Mouth(Vector3 feet, float yaw) => feet + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 0.63f, 0.42f);

        public void StepCigars()
        {
            foreach (var p in State.Players) if (p.Cigar > 0f) p.Cigar -= _sim.TickDt;
        }

        // ---------- 쫓기 ----------

        // wait초 바라본 뒤 쫓아간다. 휘청이는 동안은 세지 않는다(8번).
        public void Anger(SimWorker w, int player, float wait)
        {
            if (w.Mood != WorkerMood.Calm || (w.Spared == player && w.SparedTime > 0f)) return;
            w.Mood = WorkerMood.Angry;
            w.Chasing = player;
            w.MoodTimer = wait;
            w.Path.Clear();
        }

        // 쫓기가 끝났다. 5초 동안은 같은 사람을 다시 쫓지 않는다(12번).
        public void End(SimWorker w)
        {
            if (w.Mood == WorkerMood.Calm) return;
            w.Mood = WorkerMood.Calm;
            w.Spared = w.Chasing;
            w.SparedTime = Tuning.SpareSeconds;
            w.Chasing = -1;
            w.Path.Clear();
        }

        public void Step(SimWorker w, float dt)
        {
            var p = w.Chasing >= 0 && w.Chasing < State.Players.Count ? State.Players[w.Chasing] : null;
            if (p == null || !p.Present || p.Seated)
            {
                End(w);
                return;
            }
            float d = ThingSystem.Flat(w.Position, p.Position);
            bool sees = d <= Tuning.SightReach && Sees(w.Position, p.Position);
            bool near = sees && d <= Tuning.ChaseSlapReach && Mathf.Abs(p.Position.y - w.Position.y) < 1f;
            switch (w.Mood)
            {
                case WorkerMood.Angry:
                    WorkerSystem.Face(w, p.Position, dt);
                    w.MoodTimer -= dt;
                    if (w.MoodTimer > 0f) return;
                    if (Chasers(p.Id) >= Tuning.MaxChasers)
                    {
                        End(w);
                        return;
                    }
                    w.Mood = WorkerMood.Chase;
                    w.Unseen = w.Stuck = w.Repath = 0f;
                    w.Spot = p.Position;
                    return;
                case WorkerMood.Swing:
                    WorkerSystem.Face(w, p.Position, dt);
                    w.MoodTimer -= dt;
                    if (w.MoodTimer > 0f) return;
                    State.Events.Add(new SimEvent { Type = SimEventType.WorkerSlapped, PlayerId = -1, Id = w.Id, Amount = 1f });
                    if (near && p.Down <= 0f)
                    {
                        _sim.Slaps.Hit(p, _sim.Slaps.Push(w.Position, p.Position, AimSystem.Look(w.YawDeg, 0f)), true);
                        End(w);
                    }
                    else w.Mood = WorkerMood.Chase;   // 빗나갔다. 계속 쫓는다(10번)
                    return;
                default:
                    Chase(w, p, dt, d, sees, near);
                    return;
            }
        }

        private void Chase(SimWorker w, SimPlayer p, float dt, float d, bool sees, bool near)
        {
            if (sees)
            {
                w.Unseen = 0f;
                w.Spot = p.Position;
            }
            else
            {
                w.Unseen += dt;
                if (w.Unseen >= Tuning.ForgetSeconds)
                {
                    End(w);
                    return;
                }
            }
            if (near && p.Down <= 0f)
            {
                w.Mood = WorkerMood.Swing;
                w.MoodTimer = Tuning.WindupSeconds;
                w.Path.Clear();
                return;
            }
            if (sees && d < 0.95f)   // 넘어진 사람은 일어날 때까지 곁에서 기다린다
            {
                WorkerSystem.Face(w, p.Position, dt);
                w.Path.Clear();
                return;
            }
            w.Repath -= dt;
            if (sees && WorkGrid.Direct(w.Position, p.Position))
            {
                w.Path.Clear();
                w.Path.Add(new Vector3(p.Position.x, 0f, p.Position.z));
            }
            else if (w.Repath <= 0f)
            {
                w.Repath = 0.5f;
                if (ThingSystem.Flat(w.Position, w.Spot) <= 1f) w.Path.Clear();
                else if (!WorkGrid.Find(w.Position, w.Spot, 0.9f, w.Path)) w.Repath = 1.5f;
            }
            if (w.Path.Count > 0)
            {
                w.Stuck = 0f;
                _sim.Workers.Walk(w, dt, Tuning.WorkerRun);
                return;
            }
            w.YawDeg += Mathf.Sin(w.Unseen * 1.6f) * 110f * dt;   // 마지막으로 본 자리에서 두리번거린다(14번)
            if (!sees) return;
            w.Stuck += dt;   // 보이는데 갈 수 없다
            if (w.Stuck > 3f) End(w);
        }

        private int Chasers(int player)
        {
            int count = 0;
            foreach (var w in State.Workers) if (w.Chasing == player && (w.Mood == WorkerMood.Chase || w.Mood == WorkerMood.Swing)) count++;
            return count;
        }

        // 두 발 자리 사이에 벽, 기계, 상자 더미, 높은 무더기가 없는지. 울타리는 비쳐 보인다.
        public static bool Sees(Vector3 from, Vector3 to)
        {
            Vector3 eye = from + Vector3.up * WorkMap.EyeHeight, chest = to + Vector3.up * 0.55f, way = chest - eye;
            float length = way.magnitude;
            if (length < 0.05f) return true;
            var ray = new Ray(eye, way / length);
            foreach (var solid in WorkMap.Solids)
                if (solid.IntersectRay(ray, out float t) && t > 0f && t < length) return false;
            if (to.y > 0.6f) return true;
            foreach (var mound in WorkMap.Mounds)
            {
                float x = to.x - from.x, z = to.z - from.z, k = Mathf.Clamp01(((mound.x - from.x) * x + (mound.y - from.z) * z) / Mathf.Max(0.01f, x * x + z * z));
                float mx = from.x + x * k - mound.x, mz = from.z + z * k - mound.y;
                if (mx * mx + mz * mz < 1f) return false;
            }
            return true;
        }
    }
}
