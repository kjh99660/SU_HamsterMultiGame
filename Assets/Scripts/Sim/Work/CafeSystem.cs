using UnityEngine;

namespace Assets.Scripts
{
    // 점심시간과 식판(SYS-13 1~19번). 근무 세 번마다의 쉬는 시간이 점심시간이다(WorkTuning.LunchShift, SimShift.Lunch).
    // 직원이 식당의 자리 10개에 차례로 앉아 먹고, 남는 자리는 일하지 않는 햄스터(WorkerRole.Filler)가 채운다, 밖에는 점심시간에만 보이는 3마리가 돌아다닌다(P-176). 아주머니는 LadySystem이 맡는다.
    public sealed class CafeSystem
    {
        private readonly GameSim _sim;

        public CafeSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        // ---------- 시작과 끝 ----------

        public void Begin()
        {
            State.Shift.Lunch = true;
            State.Shift.LunchTime = 0f;
            _sim.Ladies.Begin();
            Seat();
            var lady = _sim.Workers.Helper(HelperKind.Lady);
            if (lady != null) _sim.Workers.Leave(lady);   // 점심에는 배식대로 돌아가 식판을 나눠 준다
            for (int i = 0; i < Tuning.LunchGuests; i++)
            {
                int id = State.Workers.Count;
                State.Workers.Add(new SimWorker { Id = id, Role = WorkerRole.Guest, Position = new Vector3(22.6f + i * 0.9f, 0f, 3f + i * 5f), YawDeg = 90f * i, Stroll = 6f + i * 9f });
            }
            _sim.Emit(SimEventType.LunchStarted, -1, null);
        }

        // 자리를 차례로 정한다: 직원부터, 그다음 빈자리를 채우는 햄스터. 자리보다 많은 직원은 앉지 않는다.
        public void Seat()
        {
            int seat = 0;
            foreach (bool staff in new[] { true, false })
                foreach (var w in State.Workers)
                {
                    if (seat >= WorkMap.Seats || !(staff ? StaffSystem.Hired(w) : w.Role == WorkerRole.Filler)) continue;
                    w.Seat = seat++;
                    w.Meal = DinerState.Coming;
                    w.Path.Clear();
                    w.Stroll = w.LockerTime = 0f;
                }
        }

        // 근무가 시작된다. 식판과 손님이 사라지고, 배식하던 도우미가 돌아온다.
        public void End()
        {
            if (!State.Shift.Lunch) return;
            State.Shift.Lunch = false;
            _sim.Ladies.End();
            for (int i = State.Things.Count - 1; i >= 0; i--) if (State.Things[i].Type == ThingType.Tray) _sim.Things.Remove(State.Things[i]);
            _sim.Workers.Remove(WorkerRole.Guest);
            foreach (var w in State.Workers)
            {
                if (w.Helper == HelperKind.Lady) _sim.Workers.Return(w);
                if (w.Meal == DinerState.Hiding) w.Position = WorkMap.SeatSpot(w.Seat);
                w.Meal = DinerState.None;
                w.Seat = -1;
            }
            foreach (var p in State.Players)
            {
                p.Eating = 0f;
                p.Rice = 0f;
            }
        }

        // 식당에 자리가 있는 AI
        public static bool Diner(SimWorker w) => w.Seat >= 0;
        public static bool Hidden(SimWorker w) => w.Meal == DinerState.Hiding;

        // 식판 10개를 새로 놓는다. 싸움이 끝나면 부른다(38번, 43번).
        public void Refill()
        {
            foreach (var w in State.Workers)
            {
                if (!Diner(w)) continue;
                if (Hidden(w))
                {
                    w.Position = WorkMap.SeatSpot(w.Seat);
                    w.Meal = DinerState.Eating;
                }
                else if (w.Meal != DinerState.Coming) w.Meal = DinerState.Eating;
            }
        }

        // 싸움이 시작되면 식당 안의 AI가 식탁 밑에 숨는다(21번). 아직 밖에 있던 AI도 숨은 것으로 친다.
        public void Hide()
        {
            foreach (var w in State.Workers)
            {
                if (!Diner(w)) continue;
                _sim.Chases.End(w);
                w.Meal = DinerState.Hiding;
                w.Position = WorkMap.HideSpot(w.Seat);
                w.Path.Clear();
                w.Stun = w.Down = w.FlingTime = 0f;
            }
        }

        // ---------- AI의 점심 ----------

        // 식당으로 달려가 제자리에 앉아 먹는다(3번). 문이 막혀 오래 못 들어가면 앉은 채로 나타난다(§7).
        public void StepDiner(SimWorker w, float dt)
        {
            if (Hidden(w)) return;
            var seat = WorkMap.SeatSpot(w.Seat);
            if (ThingSystem.Flat(w.Position, seat) > 0.12f)
            {
                w.Unseen += dt;
                if (w.Path.Count == 0)
                {
                    if (ThingSystem.Flat(w.Position, seat) > 0.8f && WorkGrid.Find(w.Position, seat, 0.6f, w.Path)) w.Path.Add(seat);
                    else w.Path.Add(seat);
                }
                _sim.Workers.Walk(w, dt, Tuning.WorkerRun);
                if (w.Unseen < Tuning.LateDinerSeconds && ThingSystem.Flat(w.Position, seat) > 0.35f) return;
                w.Position = seat;
                w.Path.Clear();
            }
            w.Unseen = 0f;
            if (w.Meal == DinerState.Coming) w.Meal = DinerState.Eating;
            // 울 때는 아주머니 쪽을, 먹을 때는 식탁을 본다(14번).
            if (w.Meal == DinerState.Crying) WorkerSystem.Face(w, WorkMap.LadySpot, dt);
            else w.YawDeg = Mathf.MoveTowardsAngle(w.YawDeg, WorkMap.SeatYaw(w.Seat), 420f * dt);
        }

        // 자리에 앉아 먹고 있어 식판을 뺏거나 엎을 수 있는지
        public static bool CanTouch(SimWorker w) => w.Meal == DinerState.Eating && Diner(w) && ThingSystem.Flat(w.Position, WorkMap.SeatSpot(w.Seat)) < 0.5f;

        // 식판을 뺏어 든다. 훔친 것으로 보지는 않는다(10번).
        public void Snatch(SimPlayer p, SimWorker w)
        {
            if (!CanTouch(w) || p.Held >= 0) return;
            w.Meal = DinerState.Crying;
            Give(p, WorkMap.PlateSpot(w.Seat));
            State.Events.Add(new SimEvent { Type = SimEventType.TraySnatched, PlayerId = p.Id, Id = w.Id, To = WorkMap.PlateSpot(w.Seat) });
            _sim.Ladies.Anger();
        }

        // 먹던 AI가 맞았다. 식판이 엎어진다(11번).
        public void Knock(SimWorker w, Vector3 push)
        {
            if (!State.Shift.Lunch || !CanTouch(w)) return;
            w.Meal = DinerState.Crying;
            var from = WorkMap.PlateSpot(w.Seat);
            var tray = _sim.Things.Create(ThingType.Tray, GoodsKind.Carrot, ThingPlace.Floor, from);
            tray.YawDeg = _sim.Things.Range(360);
            _sim.Things.Throw(tray, from + Vector3.up * 0.15f, push * 2f + AimSystem.Look(WorkMap.SeatYaw(w.Seat) + 180f, 0f) * 1.6f + Vector3.up * 1.8f);
            Spill(tray, -1);
            _sim.Ladies.Anger();
        }

        // ---------- 식판 ----------

        // 배식대에서 하나를 받는다(7번). 싸우는 동안에는 받지 못한다(22번).
        public void Serve(SimPlayer p)
        {
            if (!State.Shift.Lunch || p.Held >= 0) return;
            if (State.Lady.Stage != LadyStage.Serving)
            {
                _sim.Fail(p.Id, FailReason.NoServing);
                return;
            }
            Give(p, WorkMap.CounterArea.center);
        }

        private void Give(SimPlayer p, Vector3 from)
        {
            var tray = _sim.Things.Create(ThingType.Tray, GoodsKind.Carrot, ThingPlace.Held, from);
            tray.Holder = p.Id;
            p.Held = tray.Id;
            _sim.Emit(SimEventType.ThingPicked, p.Id, tray);
        }

        // 음식이 쏟아졌다.
        public void Spill(SimThing tray, int playerId)
        {
            if (tray.Meal != MealState.Full) return;
            tray.Meal = MealState.Spilled;
            _sim.Emit(SimEventType.TraySpilled, playerId, tray);
        }

        // 든 식판을 먹기 시작한다(8번).
        public void Eat(SimPlayer p, SimThing tray)
        {
            if (p.Eating > 0f || tray.Meal != MealState.Full) return;
            p.Eating = Tuning.EatSeconds;
            _sim.Emit(SimEventType.EatStarted, p.Id, tray);
        }

        public void Step()
        {
            float dt = _sim.TickDt;
            if (State.Shift.Lunch) State.Shift.LunchTime += dt;
            foreach (var p in State.Players)
            {
                if (p.Rice > 0f) p.Rice -= dt;
                if (p.Eating <= 0f) continue;
                var tray = _sim.Hands.Held(p);
                if (tray == null || tray.Type != ThingType.Tray)
                {
                    p.Eating = 0f;   // 떨어뜨렸다
                    continue;
                }
                p.Eating -= dt;
                if (p.Eating > 0f) continue;
                p.Eating = 0f;
                p.Held = -1;
                tray.Meal = MealState.Empty;   // 빈 식판은 떨어뜨린다(9번)
                _sim.Things.Throw(tray, p.Position + Vector3.up * 0.55f, AimSystem.Look(p.YawDeg + 60f, 0f) * 1.1f + Vector3.up * 0.8f);
                _sim.Emit(SimEventType.EatFinished, p.Id, tray);
            }
            for (int i = State.Things.Count - 1; i >= 0; i--)
            {
                var tray = State.Things[i];
                if (tray.Type != ThingType.Tray || tray.Place != ThingPlace.Floor || tray.Meal == MealState.Full) continue;
                tray.Timer += dt;
                if (tray.Timer >= (tray.Meal == MealState.Empty ? Tuning.EmptyTraySeconds : Tuning.SpiltTraySeconds)) _sim.Things.Remove(tray);
            }
        }
    }
}
