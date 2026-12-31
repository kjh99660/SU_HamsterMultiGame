using UnityEngine;

namespace Assets.Scripts
{
    // 근무의 시작과 끝, 쉬는 시간, 출근 카드(SYS-09 1~6번, 55~61번).
    public sealed class ShiftSystem
    {
        private readonly GameSim _sim;

        public ShiftSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private SimShift Shift => _sim.State.Shift;

        // 판을 새로 만들었다. 버스가 생기기 전에는 바로 첫 근무를 준비한다(SYS-09 1번).
        public void Begin()
        {
            _sim.Things.FillPile();
            _sim.Pack.Begin();
            _sim.Printer.Begin();
            _sim.Workers.Begin();
            GetReady(1);
        }

        // 여럿이 하는 판: 첫 근무 앞에도 쉬는 시간을 둔다. 친구가 모인 뒤 모두 출근 카드를 찍으면 첫 근무가 시작된다(P-180, P-224).
        // 판을 만든 바로 뒤, 첫 Step 전에 방장만 부른다. 참가자는 스냅샷으로 받는다.
        public void WaitForCards()
        {
            _sim.Trucks.Clear();
            Shift.Number = 0;   // 카드를 다 찍으면 다음 번호(1)로 간다
            Shift.Phase = ShiftPhase.Break;
            _sim.Lockers.BeginBreak();
            _sim.Barn.BeginBreak();
            _sim.Workers.BeginBreak();
            _sim.Staff.BeginBreak();
            _sim.Bosses.BeginBreak();
            foreach (var p in State.Players) p.YawDeg = _sim.SpawnYaw(p.Position);
        }

        private void GetReady(int number)
        {
            _sim.Cafe.End();
            Shift.Phase = ShiftPhase.Ready;
            Shift.Number = number;
            Shift.Timer = _sim.Tuning.ReadySeconds;
            Shift.Sent = Shift.Earned = Shift.Golden = Shift.Woken = Shift.EarlySeeds = 0;
            foreach (var p in State.Players)
            {
                p.Carded = false;
                p.CardHold = 0f;
                p.Typing = false;   // 업그레이드 창을 닫는다
            }
            Shift.Crew = Mathf.Max(1, State.PlayerCount);
            Shift.Goal = _sim.Tuning.Goal(number, Shift.Crew) + _sim.Upgrades.ExtraTrucks;   // 단골 트럭(P-267)
            Shift.TimeLeft = _sim.Tuning.ShiftSeconds;
            Shift.Called = false;
            _sim.Lockers.BeginShift();
            _sim.Bosses.BeginShift();
            _sim.Trucks.Begin();
            _sim.Workers.Ready();
        }

        public void Step()
        {
            float dt = _sim.TickDt;
            switch (Shift.Phase)
            {
                case ShiftPhase.Ready:
                    Shift.Timer -= dt;
                    if (Shift.Timer > 0f) break;
                    Shift.Phase = ShiftPhase.Working;
                    Shift.PrintTimer = _sim.Tuning.FirstPrintSeconds;
                    _sim.Emit(SimEventType.ShiftStarted, -1, null);
                    break;
                case ShiftPhase.Working:
                    Shift.TimeLeft = Mathf.Max(0f, Shift.TimeLeft - dt);
                    if (_sim.Trucks.AllGone() || Shift.TimeLeft <= 0f) End();   // 올 트럭이 모두 떠나면 일찍 끝난다(P-263)
                    break;
                case ShiftPhase.Clearing:
                    Shift.Timer -= dt;
                    if (Shift.Timer > 0f) break;
                    Rest();
                    if (Finished) _sim.Home.Begin();   // 엔딩 목표를 채운 근무까지 마치고 퇴근한다(P-258, Q-66)
                    break;
                case ShiftPhase.Break:
                    if (Shift.Leaving) _sim.Home.Step(dt);
                    else StepCards(dt);
                    break;
                case ShiftPhase.Ride:
                    _sim.Home.Step(dt);
                    break;
            }
        }

        // ---------- 엔딩 목표(P-258, P-259) ----------

        public bool Finished => State.Progress >= 0.9999f;

        // 전광판의 두 수: 지금까지 보낸 상자(근무 중에는 떠난 트럭과 서 있는 트럭에 실은 것까지)와 엔딩 목표
        public int BoxesShown => State.BoxesSent + (Shift.Phase == ShiftPhase.Working ? Shift.Boxes : 0);
        public int EndingGoal => State.BoxesSent + Mathf.CeilToInt(Mathf.Max(0f, 1f - State.Progress) * UpgradeTable.Ending(State.PlayerCount) - 0.01f);

        // 다 치우고 쉬는 시간이 된다.
        private void Rest()
        {
            _sim.Trucks.Clear();
            Sweep();   // 치우는 동안 짐칸에서 꺼낸 상자
            Shift.DaySent += Shift.Sent;
            Shift.Phase = ShiftPhase.Break;
            _sim.Lockers.BeginBreak();
            _sim.Barn.BeginBreak();
            _sim.Workers.BeginBreak();
            _sim.Staff.BeginBreak();
            _sim.Bosses.BeginBreak();
            _sim.Emit(SimEventType.BreakStarted, -1, null);
            if (!Finished && Shift.Number > 0 && Shift.Number % _sim.Tuning.LunchShift == 0) _sim.Cafe.Begin();   // 네 번마다(P-260)
        }

        // 개발자 모드(F5): 하던 근무를 끝내고 바로 점심시간으로 간다.
        public void GoLunch()
        {
            if (Shift.Lunch || Shift.Leaving || Shift.Phase == ShiftPhase.Ride || Shift.Phase == ShiftPhase.DayOver || State.Boss.Fighting) return;
            if (Shift.Phase == ShiftPhase.Ready) Shift.Goal = 0;   // 시작하지 않은 근무는 세지 않는다
            if (Shift.Phase == ShiftPhase.Ready || Shift.Phase == ShiftPhase.Working) End();
            if (Shift.Phase == ShiftPhase.Clearing) Rest();
            if (!Shift.Lunch) _sim.Cafe.Begin();
        }

        // 개발자 모드(F11): 바로 퇴근 시간으로 간다. 퇴근 시간에 한 번 더 누르면 자루를 싣고 버스가 떠난다(SYS-16 44번).
        public void GoHome()
        {
            if (Shift.Phase == ShiftPhase.Ride || Shift.Phase == ShiftPhase.DayOver || State.Boss.Fighting || State.Lady.Fighting) return;
            _sim.Cafe.End();
            if (Shift.Leaving)
            {
                _sim.Home.Depart();
                return;
            }
            if (Shift.Phase == ShiftPhase.Ready) Shift.Goal = 0;   // 시작하지 않은 근무는 세지 않는다
            if (Shift.Phase == ShiftPhase.Ready || Shift.Phase == ShiftPhase.Working) End();
            if (Shift.Phase == ShiftPhase.Clearing) Rest();
            _sim.Cafe.End();
            _sim.Home.Begin();
        }

        // 개발자 모드: 목표를 다 채운 것으로 보고 근무를 끝낸다(P-144, P-175).
        public void Finish()
        {
            if (Shift.Phase != ShiftPhase.Working) return;
            Shift.Sent = Shift.Goal;
            End(true);
        }

        // 종이 울린다. 상자, 레일과 받는 자리와 테이블 위의 것, 들고 있던 물건과 빠루가 사라진다. 송장은 손과 인쇄기에 있는 것도 남는다(P-232).
        // 더미와 바닥의 물건, 캔, 사물함에서 나온 것도 남는다(SYS-09 5번).
        // all: 개발자 모드. 모든 트럭을 다 채운 것으로 보고 씨앗을 준다.
        private void End(bool all = false)
        {
            Shift.Phase = ShiftPhase.Clearing;
            Shift.Timer = _sim.Tuning.ClearSeconds;
            _sim.Trucks.CountClosing();   // 종소리와 AI의 모습이 이 결과를 따른다(P-220)
            if (all)
            {
                Shift.Loads.Clear();
                for (int i = 0; i < Shift.Goal; i++) Shift.Loads.Add(_sim.Tuning.Orders(Shift.Number));
            }
            State.BoxesSent += Shift.Boxes;
            State.Progress += Shift.Boxes / (float)UpgradeTable.Ending(Shift.Crew);
            Shift.EarlySeeds = all || _sim.Trucks.AllGone() ? _sim.Upgrades.EarlySeeds(Shift.TimeLeft) : 0;   // 올 트럭이 모두 떠났을 때만(P-263)
            Shift.Earned = Shift.Boxes * _sim.Tuning.SeedsPerBox + _sim.Upgrades.TruckSeeds(Shift.Sent) + Shift.EarlySeeds + Shift.Golden * UpgradeTable.GoldenSeeds + Shift.Woken;
            State.TeamSeeds += Shift.Earned;
            _sim.Workers.StopAll();
            foreach (var p in State.Players) p.Sneakers = false;   // 운동화는 근무 한 번만 신는다(SYS-11)
            Sweep();
            Shift.RailCooldown = 0f;
            _sim.Rail.Reset();
            _sim.Pack.Clear();
            foreach (var p in State.Players)
            {
                p.Typing = false;   // 곧바로 점심시간으로 넘어가도 송장 입력 창을 닫는다
                LabelSystem.Stop(p);
            }
            _sim.Emit(SimEventType.ShiftEnded, -1, null);
        }

        private void Sweep()
        {
            for (int i = State.Things.Count - 1; i >= 0; i--)
            {
                var thing = State.Things[i];
                if (thing.Place == ThingPlace.Truck) continue;   // 덜 찬 트럭과 함께 치운다
                bool held = thing.Place == ThingPlace.Held && (thing.Type == ThingType.Goods || thing.Type == ThingType.Crowbar);
                if (thing.Type == ThingType.Box || ThingSystem.Bundle(thing) || held || thing.Place == ThingPlace.Tray || (thing.Place == ThingPlace.Toss && thing.Next == ThingPlace.Tray)) _sim.Things.Remove(thing);
                else if (thing.Place == ThingPlace.Rail)
                {
                    if (thing.Type != ThingType.Invoice) _sim.Things.Remove(thing);
                    else _sim.Printer.Fall(thing);
                }
                thing.Checked = false;
            }
        }

        // 출근 카드: 기계에 E를 1초 누르고 있으면 찍힌다. 방장(1번 자리)은 한 번 더 눌러 남은 사람의 것도 찍는다(SYS-09 57번).
        private void StepCards(float dt)
        {
            bool all = false;
            foreach (var p in State.Players)
            {
                if (!p.Present || !p.InteractHeld || p.CardHold < 0f)
                {
                    if (!p.InteractHeld) p.CardHold = 0f;   // 음수는 찍은 뒤 키를 뗄 때까지다
                    continue;
                }
                var hit = _sim.Aim.Find(AimSystem.Eye(p.Position), AimSystem.Look(p.YawDeg, p.PitchDeg), _sim.Hands.Held(p), _sim.Tuning.Reach);
                if (hit.Kind != AimKind.Card || (p.Carded && p.Id != 0))
                {
                    p.CardHold = 0f;
                    continue;
                }
                p.CardHold += dt;
                if (p.CardHold < _sim.Tuning.CardSeconds) continue;
                p.CardHold = -1f;
                if (p.Carded) all = true;
                p.Carded = true;
                _sim.Emit(SimEventType.CardStamped, p.Id, null);
            }
            if (!Shift.Called)
                foreach (var p in State.Players) if (p.Present && !p.Carded && !all) return;
            if (State.PlayerCount == 0) return;
            Shift.Called = true;
            if (State.Boss.Fighting || State.Lady.Fighting) return;   // 싸움이 끝나면 시작한다(P-162)
            GetReady(Shift.Number + 1);
        }
    }
}
