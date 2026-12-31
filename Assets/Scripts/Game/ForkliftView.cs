using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    // 지게차와 포크에 걸린 승용차를 표시한다. 승용차는 맵에 주차된 Sedan을 그대로 옮긴다.
    // 내가 타고 있으면 내 몸과 카메라도 여기서 자리에 앉힌다. 그래야 지게차와 화면이 같은 프레임에 움직인다.
    public sealed class ForkliftView
    {
        private sealed class Car
        {
            public Transform Body;
            public bool Stuck;
            public Vector3 Local;
            public float LocalYaw, Lift, Fall;   // 들린 정도 0~1, 떨어지는 빠르기(m/s)
        }

        private readonly Transform _root, _fork, _wheel;
        private readonly Transform[] _front, _rear;
        private readonly Material _paint;
        private readonly Car[] _cars = new Car[WorkMap.CarSpots.Length];
        private GameSim _sim;
        private Vector3 _from, _to;
        private float _fromYaw, _toYaw, _yaw, _jolt, _wag, _rise, _hop, _fromUp, _toUp, _up;   // _up: 포크를 올린 높이
        private readonly BoxCollider _forkSolid;
        private int _tick = -1, _frame = -1;
        private bool _riding;

        public ForkliftView(Transform parent, Scene scene, GoodsModel paint)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "Sedan") continue;
                    for (int i = 0; i < _cars.Length; i++)
                        if (_cars[i] == null && ThingSystem.Flat(t.position, WorkMap.CarSpots[i]) < 0.5f)
                        {
                            _cars[i] = new Car { Body = t };
                            break;
                        }
                }
            for (int i = 0; i < _cars.Length; i++) if (_cars[i] == null) Debug.LogWarning("주차장에서 " + (i + 1) + "번 승용차를 찾지 못했습니다(WorkMap.CarSpots).");

            _root = new GameObject("Forklift").transform;
            _root.SetParent(parent, false);
            var model = Object.Instantiate(Resources.Load<GameObject>("Forklift"), _root, false).transform;
            model.localRotation = Quaternion.Euler(0f, 180f, 0f);   // FBX 앞쪽은 -Z, 시뮬레이션은 +Z
            _paint = new Material(paint.Paint(Color.white))
            {
                name = "Forklift",
                mainTexture = Resources.Load<Texture2D>("Forklift_BaseColor"),
                mainTextureScale = Vector2.one,
                mainTextureOffset = Vector2.zero
            };
            _paint.SetFloat("_Smoothness", 0.16f);
            _paint.EnableKeyword("_EMISSION");
            _paint.SetTexture("_EmissionMap", Resources.Load<Texture2D>("Forklift_Emission"));
            _paint.SetColor("_EmissionColor", Color.white * 0.86f);
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>()) part.sharedMaterial = _paint;

            // FBX에 저장된 축과 각도를 유지하면서 차량 좌표계에서 움직인다.
            Transform Pivot(string name)
            {
                var part = model.Find(name);
                var pivot = new GameObject(name + " pivot").transform;
                pivot.SetParent(_root, false);
                pivot.position = part.position;
                part.SetParent(pivot, true);
                return pivot;
            }

            _fork = Pivot("Carriage");
            _wheel = Pivot("Steering");
            _front = new[] { Pivot("Wheel_Front_L"), Pivot("Wheel_Front_R") };
            _rear = new[] { Pivot("Wheel_Rear_L"), Pivot("Wheel_Rear_R") };

            const float wide = ForkliftSystem.HalfWide, rear = ForkliftSystem.Rear, mast = ForkliftSystem.Mast, tall = ForkliftSystem.Tall;
            const float reach = ForkliftSystem.ForkTip - mast;
            Solid(new Vector3(0f, tall * 0.5f, (mast + rear) * 0.5f), new Vector3(wide * 2f, tall, mast - rear));
            _forkSolid = Solid(new Vector3(0f, 0.09f, mast + reach * 0.5f), new Vector3(ForkliftSystem.ForkHalf * 2f, 0.18f, reach));
            _root.gameObject.SetActive(false);
        }

        public void Dispose() => Object.Destroy(_paint);

        private BoxCollider Solid(Vector3 at, Vector3 size)
        {
            var box = _root.gameObject.AddComponent<BoxCollider>();
            box.center = at;
            box.size = size;
            return box;
        }

        // 타고 있는 사람의 발 자리와 방향
        public Vector3 SeatAt => _root.TransformPoint(ForkliftSystem.Seat);
        public Quaternion SeatTurn => _root.rotation;

        // 한 프레임에 한 번만 그린다. PlayersView가 먼저 불러도 된다.
        public void Draw(GameSession session, GameSim sim)
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            var lift = sim.State.Forklift;
            if (_root.gameObject.activeSelf != lift.Here) _root.gameObject.SetActive(lift.Here);
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.CarSkewered || e.Type == SimEventType.ForkliftBumped) _jolt = 1f;
            _jolt = Mathf.MoveTowards(_jolt, 0f, Time.deltaTime * 3f);
            if (lift.Here) Move(session, sim, lift);
            else
            {
                _tick = -1;
                _riding = false;
            }
            for (int i = 0; i < _cars.Length && i < sim.State.Cars.Count; i++) if (_cars[i] != null) DrawCar(session, _cars[i], sim.State.Cars[i], lift);
            Ride(session, lift);
            _sim = sim;
        }

        // 지난 틱과 이번 틱 사이를 잇는다.
        private void Move(GameSession session, GameSim sim, SimForklift lift)
        {
            if (_tick < 0 || _sim != sim || (lift.Position - _to).sqrMagnitude > 4f)
            {
                _from = _to = lift.Position;
                _fromYaw = _toYaw = _yaw = lift.YawDeg;
                _fromUp = _toUp = _up = lift.Height;
            }
            else if (_tick != sim.State.Tick)
            {
                _from = _to;
                _fromYaw = _toYaw;
                _fromUp = _toUp;
                _toUp = lift.Height;
                _to = lift.Position;
                _toYaw = lift.YawDeg;
            }
            _tick = sim.State.Tick;
            float before = _yaw;
            _yaw = Mathf.LerpAngle(_fromYaw, _toYaw, session.Alpha);
            float shake = GameSettings.Calm ? 0f : _jolt * Mathf.Sin(Time.time * 48f);
            _wag = Mathf.MoveTowards(_wag, lift.Shake > 0f ? 1f : 0f, Time.deltaTime * 8f);   // 차를 터는 중이다
            float wag = GameSettings.Calm ? 0f : _wag * Mathf.Sin(Time.time * 26f);
            _root.SetPositionAndRotation(Vector3.Lerp(_from, _to, session.Alpha), Quaternion.Euler(shake * 1.5f + wag * 1.2f, _yaw, shake + wag * 2f));
            float travel = lift.Speed * Time.deltaTime * Mathf.Rad2Deg;
            foreach (var tyre in _front) tyre.Rotate(Vector3.right, travel / 0.307f);
            foreach (var tyre in _rear) tyre.Rotate(Vector3.right, travel / 0.256f);
            float turned = Time.deltaTime > 0f ? Mathf.DeltaAngle(before, _yaw) / Time.deltaTime : 0f;
            var steering = Quaternion.AngleAxis(Mathf.Clamp(turned * 1.4f, -110f, 110f), new Vector3(0f, 0.882f, 0.471f));
            _wheel.localRotation = Quaternion.Slerp(_wheel.localRotation, steering, 1f - Mathf.Exp(-Time.deltaTime * 8f));
            _rise = Mathf.MoveTowards(_rise, Loaded(sim) ? 0.14f : 0f, Time.deltaTime * 0.5f);
            _hop = Mathf.Abs(Mathf.Sin(Time.time * 17f)) * 0.22f * _wag;   // 포크가 위아래로 턴다
            float up = Mathf.Lerp(_fromUp, _toUp, session.Alpha), moved = up - _up;
            _up = up;
            _fork.localPosition = Vector3.up * (_up + _rise + _hop);
            if (moved == 0f && _forkSolid.center.y == _up + 0.09f) return;
            _forkSolid.center = new Vector3(0f, _up + 0.09f, _forkSolid.center.z);
            if (moved != 0f) MovePlayer(session, sim, moved);
        }

        // 오르는 포크 위에 서 있으면 함께 오르고, 내려오는 포크 밑에 있으면 옆으로 밀려난다. 남의 몸은 각자의 화면이 옮긴다.
        private void MovePlayer(GameSession session, GameSim sim, float moved)
        {
            var player = session.Player;
            var me = session.Local;
            if (player == null || me == null || me.Driving || session.Mode != SessionMode.Playing) return;
            var feet = _root.InverseTransformPoint(player.transform.position);
            if (Mathf.Abs(feet.x) > ForkliftSystem.ForkHalf + 0.3f || feet.z < ForkliftSystem.Mast - 0.1f || feet.z > ForkliftSystem.ForkTip + 0.3f) return;
            float top = _up + 0.18f;
            if (moved > 0f && feet.y > top - moved - 0.12f && feet.y < top + 0.03f) player.Nudge(Vector3.up * (top + 0.02f - feet.y));
            else if (moved < 0f && feet.y < _up - 0.2f && feet.y + 1.05f > _up) player.Nudge(sim.Forklifts.AsideWay(player.transform.position) * (2f * Time.deltaTime));
        }

        private static bool Loaded(GameSim sim)
        {
            foreach (var car in sim.State.Cars) if (car.Stuck) return true;
            return false;
        }

        private void DrawCar(GameSession session, Car view, SimCar car, SimForklift lift)
        {
            if (!car.Stuck || !lift.Here)
            {
                view.Stuck = false;
                view.Lift = 0f;
                var turn = Quaternion.Euler(0f, car.YawDeg, 0f);
                float away = (view.Body.position - car.Position).sqrMagnitude;
                if (away < 0.0001f && Quaternion.Angle(view.Body.rotation, turn) < 0.1f) return;
                if (lift.Here && away < 16f)   // 털려 나왔거나 밀려서 미끄러진다
                {
                    float pull = 1f - Mathf.Exp(-Time.deltaTime * 18f);
                    var at = Vector3.Lerp(view.Body.position, car.Position, pull);
                    view.Fall += 14f * Time.deltaTime;   // 높이 들려 있던 차는 떨어진다
                    at.y = Mathf.Max(car.Position.y, view.Body.position.y - view.Fall * Time.deltaTime);
                    view.Body.SetPositionAndRotation(at, Quaternion.Slerp(view.Body.rotation, turn, pull));
                    return;
                }
                view.Body.SetPositionAndRotation(car.Position, turn);   // 주차 자리로 돌아왔다
                StepAside(session, car);
                return;
            }
            if (!view.Stuck)
            {
                view.Stuck = true;
                view.Fall = 0f;
                view.Local = _root.InverseTransformPoint(view.Body.position);
                view.LocalYaw = car.LocalYaw;
            }
            view.Local = Vector3.MoveTowards(new Vector3(view.Local.x, 0f, view.Local.z), car.Local, Time.deltaTime * 6f);
            view.LocalYaw = car.LocalYaw;
            view.Lift = Mathf.MoveTowards(view.Lift, 1f, Time.deltaTime * 3f);
            // 포크에 꽂혀 살짝 들리고, 달리면 덜컹거린다.
            float rattle = GameSettings.Calm ? 0f : Mathf.Sin(Time.time * 31f + view.Local.x) * Mathf.Clamp01(Mathf.Abs(lift.Speed) / 5f) * 0.5f;
            var tilt = Quaternion.Euler(-3f * view.Lift + rattle, 0f, 2f * view.Lift - rattle);
            view.Body.SetPositionAndRotation(_root.TransformPoint(view.Local + Vector3.up * (0.14f * view.Lift + _hop + Mathf.Max(0f, _up - car.Hang))), _root.rotation * tilt * Quaternion.Euler(0f, view.LocalYaw, 0f));
        }

        // 차가 주차 자리로 돌아올 때 내가 거기 서 있으면 차 앞의 길로 비켜선다.
        private static void StepAside(GameSession session, SimCar car)
        {
            var player = session.Player;
            if (player == null || session.Mode != SessionMode.Playing) return;
            var at = Quaternion.Euler(0f, -car.YawDeg, 0f) * (player.transform.position - car.Position);
            if (Mathf.Abs(at.x) > 1.3f || Mathf.Abs(at.z) > 2.5f || at.y > 1.5f) return;
            player.Teleport(car.Position + Vector3.forward * (car.Position.z < 35f ? 3f : -3f), player.YawDeg);
        }

        private void Ride(GameSession session, SimForklift lift)
        {
            var me = session.Local;
            bool ride = lift.Here && session.Mode == SessionMode.Playing && session.Player != null && me != null && me.Driving && me.BusSeat < 0 && me.Cargo < 0;
            if (ride) session.Player.Sit(SeatAt, _yaw, !_riding);
            _riding = ride;
        }
    }
}
