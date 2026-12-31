using UnityEngine;

namespace Assets.Scripts
{
    // 쉬는 시간의 지게차: 타고 내리기, 운전, 주차된 차에 박기, 털어 내기, 사람 치기. 미끄러지는 차도 여기서 움직인다.
    // 걷는 것과 달리 지게차는 판이 움직인다(운전하는 사람은 누른 키만 보낸다). 그래서 박힌 차가 모두의 화면에서 같은 자리에 있다.
    // 부딪히는 것은 위에서 본 네모끼리 계산한다. Unity 물리는 쓰지 않는다(P-199).
    public sealed class ForkliftSystem
    {
        public const byte Forward = 1, Back = 2, Left = 4, Right = 8, Shake = 16, Raise = 32;   // SimPlayer.Drive. 버스도 쓴다(Shake와 Raise는 지게차만). Shake는 박힌 차가 있으면 털기, 없으면 포크 내리기다

        // 지게차의 크기. 앞은 z+다. 모양(ForkliftView)도 이 값을 쓴다.
        public const float HalfWide = 0.62f, Rear = -1.15f, Mast = 0.75f, ForkTip = 1.95f, ForkHalf = 0.42f, Tall = 2.35f;
        public static readonly Vector3 Seat = new Vector3(0f, 0.9f, -0.3f);
        private const float _carWide = 0.92f, _carLong = 2.11f;

        private const float _gas = 3.5f, _brake = 9f, _roll = 4f;   // 빨라지는, 멈추는, 놓았을 때 느려지는 정도(m/s²)
        private const float _bumpSpeed = 1.5f, _hurtSpeed = 1.2f, _slideSpeed = 4f, _crumple = 0.35f, _slipDrag = 6f;
        private const float _roof = 1.2f, _head = 1.1f, _asideSpeed = 2f;   // 포크가 이보다 높으면 차의 지붕 위로, 햄스터의 머리 위로 지나간다

        private static readonly Slab[] _walls = Walls();
        private Slab BusSlab => BusSystem.Shape(State.Bus.Position, State.Bus.YawDeg);

        private readonly GameSim _sim;

        public ForkliftSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private SimForklift Lift => _sim.State.Forklift;
        private WorkTuning Tuning => _sim.Tuning;

        private static Slab[] Walls()
        {
            var walls = new Slab[WorkMap.YardSolids.Length];
            for (int i = 0; i < walls.Length; i++)
            {
                var b = WorkMap.YardSolids[i];
                walls[i] = new Slab(b.center, 0f, b.extents.x, b.extents.z);
            }
            return walls;
        }

        // 판을 새로 만들었다.
        public void Begin()
        {
            State.Cars.Clear();
            for (int i = 0; i < WorkMap.CarSpots.Length; i++) State.Cars.Add(new SimCar());
            Reset();
        }

        // 지게차와 차가 모두 처음 자리로 돌아간다.
        private void Reset()
        {
            Lift.Position = WorkMap.ForkliftSpot;
            Lift.YawDeg = WorkMap.ForkliftYaw;
            Lift.Speed = Lift.Shake = Lift.Height = Lift.Rise = 0f;
            for (int i = 0; i < State.Cars.Count; i++)
            {
                var car = State.Cars[i];
                car.Position = WorkMap.CarSpots[i];
                car.YawDeg = WorkMap.CarYaw(i);
                car.Stuck = false;
                car.Local = car.Slip = Vector3.zero;
                car.LocalYaw = car.Slide = car.Hang = 0f;
            }
        }

        public void Step()
        {
            bool here = State.Shift.Phase == ShiftPhase.Break;
            var driver = Driver();
            if (driver != null && (!here || !driver.Present || driver.Seated || driver.Out || driver.Down > 0f))
            {
                Leave(driver);
                driver = null;
            }
            if (here != Lift.Here)   // 쉬는 시간이 시작되거나 끝났다
            {
                Reset();
                Lift.Here = here;
            }
            if (!here) return;
            float dt = _sim.TickDt;
            Drive(driver, dt);
            ShakeOff(driver, dt);
            MoveForks(driver, dt);
            Carry(dt);
            Slip(dt);
            if (driver != null) driver.Position = World(Seat);
            RunOver();
        }

        // ---------- 타고 내리기 ----------

        private SimPlayer Driver()
        {
            if (Lift.Driver < 0) return null;
            var p = Lift.Driver < State.Players.Count ? State.Players[Lift.Driver] : null;
            if (p != null && p.Driving) return p;
            Lift.Driver = -1;   // 그 자리에 새 사람이 들어왔다
            return null;
        }

        // 눈에서 지게차까지의 거리. 닿지 않으면 아주 먼 값(AimSystem)
        public float Touch(Ray ray)
        {
            if (!Lift.Here) return float.MaxValue;
            var turn = Quaternion.Euler(0f, -Lift.YawDeg, 0f);
            var local = new Ray(turn * (ray.origin - Lift.Position), turn * ray.direction);
            var body = new Bounds();
            body.SetMinMax(new Vector3(-HalfWide, 0f, Rear), new Vector3(HalfWide, Tall, Mast + 0.15f));
            if (body.Contains(local.origin)) return 0f;
            return body.IntersectRay(local, out float t) && t >= 0f ? t : float.MaxValue;
        }

        public void Mount(SimPlayer p)
        {
            if (!Lift.Here || Driver() != null) return;
            _sim.Hands.DropAll(p);
            Lift.Driver = p.Id;
            p.Driving = true;
            p.Drive = 0;
            p.Position = World(Seat);
            State.Events.Add(new SimEvent { Type = SimEventType.ForkliftMounted, PlayerId = p.Id, Id = -1, To = Lift.Position });
        }

        public void Leave(SimPlayer p)
        {
            if (Lift.Driver == p.Id) Lift.Driver = -1;
            p.Driving = false;
            p.Drive = 0;
            p.Position = p.LastPosition = Exit();
            State.Events.Add(new SimEvent { Type = SimEventType.ForkliftLeft, PlayerId = p.Id, Id = -1, To = p.Position });
        }

        // 내려설 빈 바닥: 왼쪽, 오른쪽, 뒤, 그 밖에는 둘레에서 가까운 곳
        private Vector3 Exit()
        {
            foreach (var spot in new[] { new Vector3(-1.15f, 0f, -0.2f), new Vector3(1.15f, 0f, -0.2f), new Vector3(0f, 0f, -1.7f) })
                if (Free(World(spot))) return World(spot);
            for (int ring = 0; ring < 14; ring++)
                for (int k = 0; k < 12; k++)
                {
                    var at = Lift.Position + Quaternion.Euler(0f, Lift.YawDeg + 180f + k * 30f, 0f) * Vector3.forward * (1.75f + ring * 0.4f);
                    if (Free(at)) return at;
                }
            return WorkMap.ForkliftExit;
        }

        // 사람이 내려설 수 있는 바닥인지
        public bool Free(Vector3 at)
        {
            var feet = new Slab(at, 0f, 0.38f, 0.38f);
            foreach (var wall in _walls) if (Slab.Depth(feet, wall) > 0f) return false;
            if (Slab.Depth(feet, BusSlab) > 0f) return false;
            foreach (var car in State.Cars) if (Slab.Depth(feet, Shape(car)) > 0f) return false;
            return Slab.Depth(feet, Body(Lift.Position, Lift.YawDeg)) <= 0f && Slab.Depth(feet, Forks(Lift.Position, Lift.YawDeg)) <= 0f;
        }

        // ---------- 운전 ----------

        private static Vector3 Place(Vector3 at, float yaw, Vector3 local) => at + Quaternion.Euler(0f, yaw, 0f) * local;
        private Vector3 World(Vector3 local) => Place(Lift.Position, Lift.YawDeg, local);

        private static Slab Body(Vector3 at, float yaw) => new Slab(Place(at, yaw, new Vector3(0f, 0f, (Mast + Rear) * 0.5f)), yaw, HalfWide, (Mast - Rear) * 0.5f);
        private static Slab Forks(Vector3 at, float yaw) => new Slab(Place(at, yaw, new Vector3(0f, 0f, (ForkTip + Mast) * 0.5f)), yaw, ForkHalf, (ForkTip - Mast) * 0.5f);
        private static Slab Shape(SimCar car) => new Slab(car.Position, car.YawDeg, _carWide, _carLong);
        private static Slab Shape(SimCar car, Vector3 at, float yaw) => new Slab(Place(at, yaw, car.Local), yaw + car.LocalYaw, _carWide, _carLong);

        // 박혀 있는 차의 수
        public int Load()
        {
            int count = 0;
            foreach (var car in State.Cars) if (car.Stuck) count++;
            return count;
        }

        private void Drive(SimPlayer driver, float dt)
        {
            int keys = driver != null && driver.Stun <= 0f ? driver.Drive : 0;
            float gas = ((keys & Forward) != 0 ? 1f : 0f) - ((keys & Back) != 0 ? 1f : 0f), turn = ((keys & Right) != 0 ? 1f : 0f) - ((keys & Left) != 0 ? 1f : 0f);
            float top = (gas < 0f ? Tuning.ForkliftBack : Tuning.ForkliftSpeed) * Mathf.Max(0.4f, 1f - 0.12f * Load());   // 차를 매달수록 느리다
            Lift.Speed = Mathf.MoveTowards(Lift.Speed, gas * top, (gas == 0f ? _roll : gas * Lift.Speed < 0f ? _brake : _gas) * dt);
            if (turn != 0f && Lift.Speed != 0f)
            {
                float yaw = Mathf.Repeat(Lift.YawDeg + turn * Tuning.ForkliftTurnDeg * Mathf.Clamp(Lift.Speed / 2.5f, -1f, 1f) * dt, 360f);
                if (!Blocked(Lift.Position, yaw, false, driver)) Lift.YawDeg = yaw;
            }
            if (Lift.Speed == 0f) return;
            var to = Lift.Position + Quaternion.Euler(0f, Lift.YawDeg, 0f) * Vector3.forward * (Lift.Speed * dt);
            if (!Blocked(to, Lift.YawDeg, Lift.Speed > 0f, driver))
            {
                Lift.Position = to;
                return;
            }
            float hit = Mathf.Abs(Lift.Speed);
            if (hit > _bumpSpeed) State.Events.Add(new SimEvent { Type = SimEventType.ForkliftBumped, PlayerId = Lift.Driver, Id = -1, Amount = hit, To = World(new Vector3(0f, 0.6f, Lift.Speed > 0f ? ForkTip : Rear)) });
            Lift.Speed = hit > _bumpSpeed ? Lift.Speed * -0.25f : 0f;
        }

        // 마당의 벽이나 버스에 더 파고드는지
        private bool Walled(Slab to, Slab was)
        {
            foreach (var wall in _walls) if (Slab.Deeper(to, was, wall)) return true;
            return Slab.Deeper(to, was, BusSlab);
        }

        // 지게차나 거기 박힌 차에 더 파고드는지
        private bool Lifted(Slab to, Slab was)
        {
            if (!Lift.Here) return false;
            if (Slab.Deeper(to, was, Body(Lift.Position, Lift.YawDeg)) || Slab.Deeper(to, was, Forks(Lift.Position, Lift.YawDeg))) return true;
            foreach (var car in State.Cars) if (car.Stuck && Slab.Deeper(to, was, Shape(car))) return true;
            return false;
        }

        // 버스가 가는 길을 벽이나 지게차가 막는지(BusSystem)
        public bool Blocks(Slab to, Slab was)
        {
            foreach (var wall in _walls) if (Slab.Deeper(to, was, wall)) return true;
            return Lifted(to, was);
        }

        // 그 자리로 갈 수 없는지. 이미 겹쳐 있으면 더 깊어질 때만 막아서 끼지 않고 빠져나온다.
        // ram: 앞으로 가는 중이다. 포크나 박힌 차에 닿은 차는 막지 않고 박힌다.
        private bool Blocked(Vector3 at, float yaw, bool ram, SimPlayer driver)
        {
            Slab body = Body(at, yaw), bodyWas = Body(Lift.Position, Lift.YawDeg), forks = Forks(at, yaw), forksWas = Forks(Lift.Position, Lift.YawDeg);
            if (Walled(body, bodyWas) || Walled(forks, forksWas)) return true;
            foreach (var car in State.Cars) if (car.Stuck && Walled(Shape(car, at, yaw), Shape(car, Lift.Position, Lift.YawDeg))) return true;
            int load = Load();
            for (int i = 0; i < State.Cars.Count; i++)
            {
                var car = State.Cars[i];
                if (car.Stuck) continue;
                var shape = Shape(car);
                if (Slab.Deeper(body, bodyWas, shape)) return true;
                bool touched = Lift.Height <= _roof && Slab.Deeper(forks, forksWas, shape);
                foreach (var other in State.Cars)
                    if (!touched && other.Stuck) touched = Slab.Deeper(Shape(other, at, yaw), Shape(other, Lift.Position, Lift.YawDeg), shape);
                if (!touched) continue;
                if (!ram || load >= Tuning.ForkliftCars) return true;
                Skewer(car, i, driver);
                load++;
            }
            return false;
        }

        // ---------- 박힌 차 ----------

        // 차가 포크에 꽂힌다. 달리던 힘으로 몸통이나 먼저 박힌 차에 닿을 때까지 파고든다.
        private void Skewer(SimCar car, int index, SimPlayer driver)
        {
            car.Local = Quaternion.Euler(0f, -Lift.YawDeg, 0f) * (car.Position - Lift.Position);
            car.LocalYaw = Mathf.DeltaAngle(Lift.YawDeg, car.YawDeg);
            var body = Body(Vector3.zero, 0f);
            float slide = 0f;
            for (; slide < 1.6f; slide += 0.05f)
            {
                var next = new Slab(car.Local - Vector3.forward * (slide + 0.05f), car.LocalYaw, _carWide, _carLong);
                bool deep = Slab.Depth(next, body) > 0.05f;
                foreach (var other in State.Cars)
                    if (other.Stuck && Slab.Depth(next, new Slab(other.Local - Vector3.forward * other.Slide, other.LocalYaw, _carWide, _carLong)) > _crumple) deep = true;
                if (deep) break;
            }
            car.Slide = slide;
            car.Hang = Lift.Height;
            car.Slip = Vector3.zero;
            car.Stuck = true;
            State.Events.Add(new SimEvent { Type = SimEventType.CarSkewered, PlayerId = driver != null ? driver.Id : -1, Id = index, Amount = Lift.Speed, To = World(new Vector3(0f, 0.6f, ForkTip)) });
            Lift.Speed *= 0.5f;
        }

        private void Carry(float dt)
        {
            foreach (var car in State.Cars)
            {
                if (!car.Stuck) continue;
                float deeper = Mathf.Min(car.Slide, _slideSpeed * dt);
                car.Slide -= deeper;
                car.Local.z -= deeper;
                car.Position = World(car.Local);
                car.YawDeg = Mathf.Repeat(Lift.YawDeg + car.LocalYaw, 360f);
            }
        }

        // ---------- 포크 올리고 내리기(P-174) ----------

        // Space를 누르고 있으면 오르고, 박힌 차가 없을 때 Shift를 누르고 있으면 내려간다. 떼거나 둘 다 누르면 그 높이에 멈춘다.
        private void MoveForks(SimPlayer driver, float dt)
        {
            int keys = driver != null && driver.Stun <= 0f ? driver.Drive & (Raise | Shake) : 0;
            float was = Lift.Height, step = Tuning.ForkHeight / Tuning.ForkSeconds * dt;
            if (keys == Raise) Lift.Height = Mathf.Min(Tuning.ForkHeight, was + step);
            else if (keys == Shake && Load() == 0)
            {
                Lift.Height = Mathf.Max(0f, was - step);
                var forks = Forks(Lift.Position, Lift.YawDeg);
                if (was >= _roof && Lift.Height < _roof)   // 밑에 차가 있으면 지붕 위에서 멈춘다
                    foreach (var car in State.Cars) if (Slab.Depth(forks, Shape(car)) > 0f) Lift.Height = _roof + 0.001f;
                if (Lift.Height < was && Lift.Height < _head) Aside(forks, dt);
            }
            Lift.Rise = (Lift.Height - was) / dt;
        }

        // 내려오는 포크 밑의 AI는 옆으로 밀려난다. 플레이어는 자기 화면이 민다(ForkliftView).
        private void Aside(Slab forks, float dt)
        {
            foreach (var w in State.Workers)
            {
                if (CafeSystem.Hidden(w) || Slab.Depth(new Slab(w.Position, 0f, 0.3f, 0.3f), forks) <= 0f) continue;
                w.Position += AsideWay(w.Position) * (_asideSpeed * dt);
            }
        }

        // 포크 밑에서 비켜날 쪽: 가까운 옆
        public Vector3 AsideWay(Vector3 feet)
        {
            var right = Quaternion.Euler(0f, Lift.YawDeg, 0f) * Vector3.right;
            return Vector3.Dot(feet - Lift.Position, right) < 0f ? -right : right;
        }

        // ---------- 털기와 미끄러지는 차 ----------

        // 왼쪽 Shift를 누르고 있으면 포크를 흔들어, 맨 앞에 박힌 차부터 하나씩 앞으로 튕겨 낸다.
        private void ShakeOff(SimPlayer driver, float dt)
        {
            if (driver == null || driver.Stun > 0f || (driver.Drive & Shake) == 0 || Load() == 0)
            {
                Lift.Shake = 0f;
                return;
            }
            Lift.Shake += dt;
            if (Lift.Shake < Tuning.ForkliftShakeSeconds) return;
            Lift.Shake = dt;
            int first = -1;
            for (int i = 0; i < State.Cars.Count; i++)
                if (State.Cars[i].Stuck && (first < 0 || State.Cars[i].Local.z > State.Cars[first].Local.z)) first = i;
            if (first < 0) return;
            var car = State.Cars[first];
            car.Stuck = false;
            car.Slide = 0f;
            car.Slip = Quaternion.Euler(0f, Lift.YawDeg, 0f) * Vector3.forward * (Tuning.ForkliftTossSpeed + Mathf.Max(0f, Lift.Speed));
            State.Events.Add(new SimEvent { Type = SimEventType.CarShaken, PlayerId = driver.Id, Id = first, To = car.Position + Vector3.up * 0.6f });
        }

        // 털려 나왔거나 밀린 차가 미끄러지다 멈춘다. 벽에 닿으면 서고, 다른 차에 닿으면 그 차를 민다.
        private void Slip(float dt)
        {
            for (int i = 0; i < State.Cars.Count; i++)
            {
                var car = State.Cars[i];
                if (car.Stuck || car.Slip == Vector3.zero) continue;
                Slab was = Shape(car), to = new Slab(car.Position + car.Slip * dt, car.YawDeg, _carWide, _carLong);
                if (Walled(to, was) || Lifted(to, was))
                {
                    car.Slip = Vector3.zero;
                    continue;
                }
                if (Knock(to, was, car.Slip * 0.7f, i))
                {
                    car.Slip *= 0.4f;
                    if (car.Slip.sqrMagnitude < 0.25f) car.Slip = Vector3.zero;
                    continue;
                }
                car.Position += car.Slip * dt;
                if (car.Slip.magnitude > _hurtSpeed) Strike(Shape(car), car.Position, car.Slip);
                car.Slip = Vector3.MoveTowards(car.Slip, Vector3.zero, _slipDrag * dt);
            }
        }

        // 서 있는 차를 밀쳐 낸다. 하나라도 밀었으면 true. self: 미는 것이 차면 그 번호
        public bool Knock(Slab to, Slab was, Vector3 velocity, int self = -1)
        {
            bool any = false;
            float speed = velocity.magnitude;
            var way = speed > 0.01f ? velocity / speed : Vector3.forward;
            for (int i = 0; i < State.Cars.Count; i++)
            {
                var car = State.Cars[i];
                if (i == self || car.Stuck || !Slab.Deeper(to, was, Shape(car))) continue;
                any = true;
                var aside = car.Position - new Vector3(to.At.x, 0f, to.At.y);
                aside -= way * Vector3.Dot(aside, way);
                bool still = car.Slip.sqrMagnitude < 0.25f;
                car.Slip = (way + Vector3.ClampMagnitude(aside, 1f) * 0.6f).normalized * Mathf.Clamp(speed * 1.5f, 2.5f, 12f);
                if (still && speed > _bumpSpeed) State.Events.Add(new SimEvent { Type = SimEventType.CarKnocked, PlayerId = -1, Id = i, Amount = speed, To = car.Position + Vector3.up * 0.6f });
            }
            return any;
        }

        // ---------- 사람 치기 ----------

        // 달리는 지게차나 박힌 차에 치이면 빠루에 맞은 것처럼 날아간다.
        private void RunOver()
        {
            if (Mathf.Abs(Lift.Speed) < _hurtSpeed) return;
            var velocity = Quaternion.Euler(0f, Lift.YawDeg, 0f) * Vector3.forward * Lift.Speed;
            Strike(Body(Lift.Position, Lift.YawDeg), Lift.Position, velocity);
            if (Lift.Height < _head) Strike(Forks(Lift.Position, Lift.YawDeg), Lift.Position, velocity);
            foreach (var car in State.Cars) if (car.Stuck && Lift.Height - car.Hang < _head) Strike(Shape(car), Lift.Position, velocity);
        }

        // 움직이는 네모에 닿은 사람과 AI를 날린다. 버스와 미끄러지는 차도 쓴다. 한 번 맞으면 넘어져 있어서 다시 세지 않는다.
        public void Strike(Slab shape, Vector3 centre, Vector3 velocity)
        {
            float speed = velocity.magnitude;
            var way = velocity / speed;
            foreach (var p in State.Players)
                if (p.Present && !p.Seated && !p.Driving && !p.Out && p.Down <= 0f && p.Safe <= 0f && p.Position.y < 0.9f && Slab.Depth(new Slab(p.Position, 0f, 0.3f, 0.3f), shape) > 0f) _sim.Slaps.Fling(p, Push(p.Position, centre, way, speed));
            foreach (var w in State.Workers)
            {
                if (w.Down > 0f || w.Safe > 0f || CafeSystem.Hidden(w) || Slab.Depth(new Slab(w.Position, 0f, 0.3f, 0.3f), shape) <= 0f) continue;
                _sim.Workers.Fling(w, Push(w.Position, centre, way, speed), -1);
                _sim.Workers.Startle(w.Position, w);
            }
        }

        // 가는 쪽으로, 가운데에서 비켜난 만큼 옆으로 날아간다.
        private static Vector3 Push(Vector3 feet, Vector3 centre, Vector3 way, float speed)
        {
            var aside = feet - centre;
            aside.y = 0f;
            aside -= way * Vector3.Dot(aside, way);
            return (way + Vector3.ClampMagnitude(aside, 1f) * 0.8f).normalized * Mathf.Clamp(speed, 2f, 5f);
        }
    }
}
