using UnityEngine;

namespace Assets.Scripts
{
    // 곡식창고(SYS-14): 쉬는 시간마다 닫히는 문, 인원수만큼 놓이는 해바라기씨, 근무 중에 AI에게 먹이기.
    // 문을 따는 것과 꺼내는 것, 들키는 것은 사물함과 같아서 LockerSystem이 함께 맡는다.
    public sealed class BarnSystem
    {
        public const int Door = 100;   // SimPlayer.PryLocker에 적는 창고 문의 번호. 사물함 번호와 겹치지 않는다

        private readonly GameSim _sim;

        public BarnSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        public static bool IsSeed(SimThing thing) => thing != null && thing.Type == ThingType.Loot && thing.Loot == LootKind.Seed;

        // 닫힌 창고 안이라 손이 닿지 않는 자리인지
        public bool Shut(Vector3 at) => !State.BarnOpen && WorkMap.InBarn(at);

        // ---------- 문과 해바라기씨 ----------

        // 쉬는 시간이 시작됐다. 문이 닫히고 지금 인원수만큼 새로 놓인다. 남아 있던 것은 LockerSystem.BeginBreak가 먼저 치운다.
        public void BeginBreak()
        {
            State.BarnOpen = false;
            foreach (var p in State.Players) if (p.Present && !p.Driving && !p.Seated && (WorkMap.InBarn(p.Position) || WorkMap.InBarn(p.Position + Vector3.back * WorkMap.BodyRadius))) MoveOut(p);   // 문틀에 선 사람도
            int count = Mathf.Min(State.PlayerCount, WorkMap.BarnSeeds.Length);
            for (int i = 0; i < count; i++)
            {
                var seed = _sim.Things.Create(ThingType.Loot, GoodsKind.Carrot, ThingPlace.Barn, WorkMap.BarnSeeds[i]);
                seed.Loot = LootKind.Seed;
                seed.Slot = i;
            }
        }

        // 문이 닫힐 때 안에 있던 사람은 문 앞으로 나온다. 빠루가 없으면 나올 수 없기 때문이다.
        private void MoveOut(SimPlayer p)
        {
            p.Position = WorkMap.BarnFront + new Vector3((p.Id - 1.5f) * 0.9f, 0f, 0f);
            p.LastPosition = p.Position;
            p.Velocity = Vector3.zero;
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerMoved, PlayerId = p.Id, Id = -1, To = p.Position, Amount = 0f });
        }

        // 다 땄다. 다음 쉬는 시간까지 열려 있다.
        public void Open(SimPlayer p)
        {
            if (State.BarnOpen) return;
            State.BarnOpen = true;
            State.Events.Add(new SimEvent { Type = SimEventType.BarnOpened, PlayerId = p.Id, Id = -1, To = WorkMap.BarnDoor.center });
        }

        // ---------- 먹이기 ----------

        // 이 AI가 지금 안 먹는 까닭. 먹으면 None이다.
        public FailReason Why(SimWorker w)
        {
            if (WorkerSystem.Rests(w) || StaffSystem.Helps(w)) return FailReason.FeedIdler;
            if (State.Shift.Phase != ShiftPhase.Working) return FailReason.FeedNotWorking;
            if (w.Down > 0f || w.Stun > 0f || w.Mood != WorkerMood.Calm) return FailReason.FeedDazed;
            return w.Fed ? FailReason.FeedFull : FailReason.None;
        }

        // 손에 든 해바라기씨를 먹인다. 볼에 넣는 1초 사이에 맞아도 먹은 것이다.
        public void Feed(SimPlayer p, SimThing seed, SimWorker w)
        {
            if (!IsSeed(seed)) return;
            var why = Why(w);
            if (why != FailReason.None)
            {
                if (why == FailReason.FeedFull) State.Events.Add(new SimEvent { Type = SimEventType.WorkerRefused, PlayerId = p.Id, Id = w.Id, To = w.Position });
                _sim.Fail(p.Id, why);
                return;
            }
            _sim.Things.Remove(seed);
            w.Fed = true;
            w.Chew = Tuning.ChewSeconds;
            w.Boost = Tuning.BoostSeconds;
            w.Loaf = 0f;   // 졸거나 춤추던 AI도 바로 일한다
            if (w.Stage == WorkerStage.Idle) w.Timer *= Tuning.BoostWait;
            State.Events.Add(new SimEvent { Type = SimEventType.WorkerFed, PlayerId = p.Id, Id = w.Id, To = w.Position });
        }

        public static bool Boosted(SimWorker w) => w.Boost > 0f;

        // 걷기와 집고 놓는 빠르기
        public float Rate(SimWorker w) => Boosted(w) ? Tuning.BoostRate : 1f;

        // 볼에 넣는 동안과 빨라진 동안의 시간을 센다. 멈춰 있어야 하면 true.
        public bool StepFed(SimWorker w, float dt)
        {
            if (w.Chew > 0f)
            {
                w.Chew -= dt;
                return true;
            }
            if (w.Boost <= 0f) return false;
            w.Boost -= dt;
            if (w.Boost <= 0f) State.Events.Add(new SimEvent { Type = SimEventType.WorkerSlowed, PlayerId = -1, Id = w.Id, To = w.Position });
            return false;
        }

        // 근무가 끝나면 효과도 끝난다. 다음 근무에 다시 먹일 수 있다.
        public static void Digest(SimWorker w)
        {
            w.Fed = false;
            w.Chew = w.Boost = 0f;
        }
    }
}
