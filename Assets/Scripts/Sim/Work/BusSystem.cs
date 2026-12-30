using UnityEngine;

namespace Assets.Scripts
{
    // 쉬는 시간의 통근 버스 운전: 먼저 탄 사람이 몰고 다음 사람은 승객으로 앉는다. 승용차는 밀쳐 내고, 벽과 지게차에는 막힌다.
    // 지게차처럼 판이 움직인다. 퇴근 시간에는 HomeSystem이 버스를 쓰므로 정류장에 세워 둔다.
    public sealed class BusSystem
    {
        public const float HalfWide = 1.4f, HalfLong = 4.8f, Tall = 3.2f;   // 거울은 뺐다
        private const float _axle = -2.6f;      // 뒷바퀴. 버스는 여기를 축으로 돈다
        private const float _gas = 2.6f, _brake = 9f, _roll = 2.5f, _bumpSpeed = 1.5f, _hurtSpeed = 1.2f, _floor = 0.3f;

        // 버스에서 본 자리. 0번이 운전석이다.
        private static readonly Vector3[] _seats =
        {
            new Vector3(-0.72f, 1.05f, 3.35f), new Vector3(0.79f, 1.23f, 0.74f), new Vector3(-0.79f, 1.23f, 0.74f), new Vector3(0.79f, 1.23f, -0.42f),
            new Vector3(-0.79f, 1.23f, -0.42f), new Vector3(0.79f, 1.23f, -1.58f), new Vector3(-0.79f, 1.23f, -1.58f), new Vector3(0.79f, 1.23f, -2.74f),
        };
        public static Vector3 Seat(int seat) => _seats[Mathf.Clamp(seat, 0, _seats.Length - 1)];

        private static readonly Vector3[] _exits =
        {
            new Vector3(2.1f, 0f, 3.7f), new Vector3(-2.1f, 0f, 3.7f), new Vector3(2.1f, 0f, 0f), new Vector3(-2.1f, 0f, 0f), new Vector3(2.1f, 0f, -3.7f), new Vector3(-2.1f, 0f, -3.7f), new Vector3(0f, 0f, 5.5f), new Vector3(0f, 0f, -5.5f),
        };

        private readonly GameSim _sim;

        public BusSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private SimBus Bus => _sim.State.Bus;
        private WorkTuning Tuning => _sim.Tuning;

        public static Slab Shape(Vector3 at, float yaw) => new Slab(at, yaw, HalfWide, HalfLong);
        private static Vector3 Place(Vector3 at, float yaw, Vector3 local) => at + Quaternion.Euler(0f, yaw, 0f) * local;
        private Vector3 World(Vector3 local) => Place(Bus.Position, Bus.YawDeg, local);

        // 판을 새로 만들었거나 쉬는 시간이 바뀌었다. 정류장으로 돌아간다.
        public void Reset()
        {
            Bus.Position = WorkMap.BusSpot;
            Bus.YawDeg = WorkMap.BusYaw;
            Bus.Speed = 0f;
        }

        public void Step()
        {
            bool here = State.Shift.Phase == ShiftPhase.Break && !State.Shift.Leaving;
            foreach (var p in State.Players)
                if (p.BusSeat >= 0 && (!here || !p.Present || p.Seated || p.Out || p.Down > 0f)) Leave(p);
            if (here != Bus.Here)
            {
                Reset();
                Bus.Here = here;
            }
            if (!here) return;
            var driver = At(0);
            Drive(driver, _sim.TickDt);
            float speed = Mathf.Abs(Bus.Speed);
            if (speed > 0.3f) PickUp();
            foreach (var p in State.Players) if (p.BusSeat >= 0) p.Position = World(Seat(p.BusSeat));
            if (speed >= _hurtSpeed) _sim.Forklifts.Strike(Shape(Bus.Position, Bus.YawDeg), Bus.Position, Quaternion.Euler(0f, Bus.YawDeg, 0f) * Vector3.forward * Bus.Speed);
        }

        // ---------- 타고 내리기 ----------

        // 그 자리에 앉은 사람. 비었으면 null
        public SimPlayer At(int seat)
        {
            foreach (var p in State.Players) if (p.Present && p.BusSeat == seat) return p;
            return null;
        }

        // 눈에서 버스까지의 거리. 닿지 않으면 아주 먼 값(AimSystem)
        public float Touch(Ray ray)
        {
            if (!Bus.Here) return float.MaxValue;
            var turn = Quaternion.Euler(0f, -Bus.YawDeg, 0f);
            var local = new Ray(turn * (ray.origin - Bus.Position), turn * ray.direction);
            var body = new Bounds(new Vector3(0f, Tall * 0.5f, 0f), new Vector3(HalfWide * 2f, Tall, HalfLong * 2f));
            if (body.Contains(local.origin)) return 0f;
            return body.IntersectRay(local, out float t) && t >= 0f ? t : float.MaxValue;
        }

        public void Mount(SimPlayer p)
        {
            if (!Bus.Here) return;
            int seat = 0;
            while (seat < _seats.Length && At(seat) != null) seat++;
            if (seat < _seats.Length) Sit(p, seat);
        }

        private void Sit(SimPlayer p, int seat)
        {
            _sim.Hands.DropAll(p);
            p.Driving = true;
            p.BusSeat = seat;
            p.Drive = 0;
            p.Position = World(Seat(seat));
            State.Events.Add(new SimEvent { Type = SimEventType.BusMounted, PlayerId = p.Id, Id = seat, To = p.Position });
        }

        public void Leave(SimPlayer p)
        {
            p.BusSeat = -1;
            p.Driving = false;
            p.Drive = 0;
            p.Position = p.LastPosition = Exit();
            State.Events.Add(new SimEvent { Type = SimEventType.BusStepped, PlayerId = p.Id, Id = -1, To = p.Position });
        }

        private Vector3 Exit()
        {
            foreach (var spot in _exits) if (_sim.Forklifts.Free(World(spot))) return World(spot);
            for (int ring = 0; ring < 14; ring++)
                for (int k = 0; k < 12; k++)
                {
                    var at = Bus.Position + Quaternion.Euler(0f, Bus.YawDeg + 90f + k * 30f, 0f) * Vector3.forward * (2.1f + ring * 0.6f);
                    if (_sim.Forklifts.Free(at)) return at;
                }
            return WorkMap.BusExit;
        }

        // 안에 서 있던 사람은 버스가 움직이면 빈 자리에 앉는다.
        private void PickUp()
        {
            foreach (var p in State.Players)
            {
                if (!p.Present || p.Seated || p.Driving || p.Out || p.Down > 0f || p.Position.y < _floor || p.Position.y > 2.2f) continue;
                var at = Quaternion.Euler(0f, -Bus.YawDeg, 0f) * (p.Position - Bus.Position);
                if (Mathf.Abs(at.x) > 1.2f || Mathf.Abs(at.z) > 4.6f) continue;
                for (int seat = 1; seat < _seats.Length; seat++)
                    if (At(seat) == null)
                    {
                        Sit(p, seat);
                        break;
                    }
            }
        }

        // ---------- 운전 ----------

        private void Drive(SimPlayer driver, float dt)
        {
            int keys = driver != null && driver.Stun <= 0f ? driver.Drive : 0;
            float gas = ((keys & ForkliftSystem.Forward) != 0 ? 1f : 0f) - ((keys & ForkliftSystem.Back) != 0 ? 1f : 0f), turn = ((keys & ForkliftSystem.Right) != 0 ? 1f : 0f) - ((keys & ForkliftSystem.Left) != 0 ? 1f : 0f);
            Bus.Speed = Mathf.MoveTowards(Bus.Speed, gas * (gas < 0f ? Tuning.BusBack : Tuning.BusSpeed), (gas == 0f ? _roll : gas * Bus.Speed < 0f ? _brake : _gas) * dt);
            if (Bus.Speed == 0f) return;
            if (turn != 0f)
            {
                float yaw = Mathf.Repeat(Bus.YawDeg + turn * Tuning.BusTurnDeg * Mathf.Clamp(Bus.Speed / 4.5f, -1f, 1f) * dt, 360f);
                var axle = new Vector3(0f, 0f, _axle);
                Go(World(axle) - Quaternion.Euler(0f, yaw, 0f) * axle, yaw);
            }
            if (Go(Bus.Position + Quaternion.Euler(0f, Bus.YawDeg, 0f) * Vector3.forward * (Bus.Speed * dt), Bus.YawDeg)) return;
            float hit = Mathf.Abs(Bus.Speed);
            if (hit > _bumpSpeed) State.Events.Add(new SimEvent { Type = SimEventType.BusBumped, PlayerId = driver != null ? driver.Id : -1, Id = -1, Amount = hit, To = World(new Vector3(0f, 0.8f, Bus.Speed > 0f ? HalfLong : -HalfLong)) });
            Bus.Speed = hit > _bumpSpeed ? Bus.Speed * -0.2f : 0f;
        }

        // 갈 수 있으면 간다. 승용차는 밀쳐 내고, 차가 비킬 때까지 한 틱 기다린다(느려질 뿐 멈추지는 않는다). 벽에 막히면 false
        private bool Go(Vector3 at, float yaw)
        {
            Slab to = Shape(at, yaw), was = Shape(Bus.Position, Bus.YawDeg);
            if (_sim.Forklifts.Blocks(to, was)) return false;
            if (_sim.Forklifts.Knock(to, was, Quaternion.Euler(0f, Bus.YawDeg, 0f) * Vector3.forward * Bus.Speed))
            {
                Bus.Speed *= 0.94f;
                return true;
            }
            Bus.Position = at;
            Bus.YawDeg = yaw;
            return true;
        }
    }
}
