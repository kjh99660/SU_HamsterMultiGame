using UnityEngine;

namespace Assets.Scripts
{
    // 퇴근(SYS-16 17~30번): 마지막 근무 뒤 큰 셔터 앞에 해바라기씨 자루가 놓인다. 자루를 버스에 싣고 모두 앉으면 버스가 떠나고, 하루의 기록을 본 뒤 방장이 하루를 끝낸다.
    // 퇴근 시간은 쉬는 시간(ShiftPhase.Break)이면서 SimShift.Leaving이다. 그래서 장난은 그대로 칠 수 있다(P-184).
    public sealed class HomeSystem
    {
        public const float ReadySeconds = 14f;                   // 버스가 떠난 뒤 이만큼 지나야 기록을 닫는다. CommuteHome의 장면 길이와 맞춘다
        private const float _small = 0.4f, _grow = 1.1f, _bellSeconds = 1f;

        private readonly GameSim _sim;

        public HomeSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private SimShift Shift => _sim.State.Shift;

        // 자루의 높이로 얼마나 보냈는지 0~1. 안고 걷는 빠르기와 화면을 가리는 양이 이 값을 따른다(SYS-16 §6).
        public static float Fullness(float height) => Mathf.Clamp01((height - _small) / _grow);
        public static float CarrySpeed(float height) => 2.7f - 1.2f * Fullness(height);

        public float SackHeight => _small + _grow * (Shift.DayGoal > 0 ? Mathf.Clamp01(Shift.DaySent / (float)Shift.DayGoal) : 0f);

        public void Begin()
        {
            Shift.Leaving = true;
            Shift.Loaded = false;
            Shift.Bell = 0f;
            var sack = _sim.Things.Create(ThingType.Sack, GoodsKind.Carrot, ThingPlace.Floor, WorkMap.SackSpot + Vector3.up * 6f);
            sack.Size = SackHeight;
            _sim.Things.Toss(sack, _sim.Things.RestPoint(sack, WorkMap.SackSpot), 0.9f, -1f, ThingPlace.Floor);
            _sim.Emit(SimEventType.HomeTime, -1, null);
        }

        // 버스 문에 E: 안고 있던 자루를 싣거나, 자루가 실려 있으면 탄다.
        public void Touch(SimPlayer p, SimThing held)
        {
            if (held != null && held.Type == ThingType.Sack)
            {
                _sim.Emit(SimEventType.SackLoaded, p.Id, held);
                _sim.Things.Remove(held);
                Shift.Loaded = true;
                return;
            }
            if (!Shift.Loaded) return;
            Sit(p);
            State.Events.Add(new SimEvent { Type = SimEventType.BusBoarded, PlayerId = p.Id, Id = -1, To = p.Position });
        }

        private void Sit(SimPlayer p)
        {
            _sim.Hands.DropAll(p);
            p.Seated = true;
            p.Stun = p.Down = p.Cough = 0f;
            foreach (var w in State.Workers) if (w.Chasing == p.Id) _sim.Chases.End(w);   // 버스에 앉으면 포기한다
        }

        // 버스가 떠나기 전에는 다시 내릴 수 있다.
        public void Stand(SimPlayer p)
        {
            if (Shift.Phase == ShiftPhase.Break) p.Seated = false;
        }

        public void Step(float dt)
        {
            if (Shift.Phase == ShiftPhase.Ride)
            {
                Shift.Timer += dt;
                foreach (var p in State.Players) if (p.Present && !p.Seated) Sit(p);   // 달리는 동안 돌아온 친구
                return;
            }
            if (!Shift.Loaded || State.Boss.Fighting || State.Lady.Fighting) return;
            var host = Host();
            if (host == null) return;
            Shift.Bell = host.Seated && host.InteractHeld ? Shift.Bell + dt : 0f;
            bool all = true;
            foreach (var p in State.Players) if (p.Present && !p.Seated) all = false;
            if (all || Shift.Bell >= _bellSeconds) Depart();   // 안 앉는 사람이 있으면 방장이 먼저 떠난다(25번)
        }

        public void Depart()
        {
            for (int i = State.Things.Count - 1; i >= 0; i--) if (State.Things[i].Type == ThingType.Sack) _sim.Things.Remove(State.Things[i]);
            foreach (var p in State.Players) if (p.Present && !p.Seated) Sit(p);
            Shift.Loaded = true;
            Shift.Phase = ShiftPhase.Ride;
            Shift.Timer = 0f;
            _sim.Emit(SimEventType.BusLeft, -1, null);
        }

        // 방장이 기록을 닫는다.
        public void Finish(SimPlayer p)
        {
            if (Shift.Timer >= ReadySeconds && p == Host()) Shift.Phase = ShiftPhase.DayOver;
        }

        public SimPlayer Host()
        {
            foreach (var p in State.Players) if (p.Present) return p;
            return null;
        }
    }
}
