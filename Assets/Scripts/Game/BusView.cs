using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    // 쉬는 시간에 모는 버스. 맵의 버스(Staff Shuttle)를 그대로 옮긴다. 판(BusSystem)을 읽기만 한다.
    // 인트로(CommuteIntro)와 퇴근(CommuteHome)도 같은 버스를 움직이므로, 몰 수 있는 동안에만 만지고 끝나면 정류장에 돌려놓는다.
    public sealed class BusView
    {
        private readonly Sunflower.ShuttleDoor _door;
        private readonly Transform _body;
        private Vector3 _from, _to;
        private float _fromYaw, _toYaw, _yaw, _jolt;
        private int _tick = -1, _frame = -1;
        private bool _riding, _held, _shut;   // 내가 탔다, 버스를 옮기고 있다, 내가 문을 닫았다
        private readonly float _ground;       // 아트가 놓은 높이

        public BusView(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (_door == null) _door = root.GetComponentInChildren<Sunflower.ShuttleDoor>(true);
            if (_door == null)
            {
                Debug.LogWarning("맵에서 버스(ShuttleDoor)를 찾지 못했습니다.");
                return;
            }
            _body = _door.transform;
            _ground = _body.position.y;
        }

        public Vector3 SeatAt(int seat) => _body != null ? _body.TransformPoint(BusSystem.Seat(seat)) : BusSystem.Seat(seat);
        public Quaternion SeatTurn => Quaternion.Euler(0f, _yaw, 0f);

        // 한 프레임에 한 번만 그린다. PlayersView가 먼저 불러도 된다.
        public void Draw(GameSession session, GameSim sim)
        {
            if (_body == null || _frame == Time.frameCount || session.Mode != SessionMode.Playing) return;
            _frame = Time.frameCount;
            var bus = sim.State.Bus;
            if (!bus.Here)
            {
                if (_held) Park(session);
                _riding = false;
                return;
            }
            foreach (var e in session.FrameEvents) if (e.Type == SimEventType.BusBumped) _jolt = 1f;
            _jolt = Mathf.MoveTowards(_jolt, 0f, Time.deltaTime * 2.5f);
            if (_tick < 0 || (bus.Position - _to).sqrMagnitude > 9f)
            {
                _from = _to = bus.Position;
                _fromYaw = _toYaw = bus.YawDeg;
            }
            else if (_tick != sim.State.Tick)
            {
                _from = _to;
                _fromYaw = _toYaw;
                _to = bus.Position;
                _toYaw = bus.YawDeg;
            }
            _tick = sim.State.Tick;
            _held = true;
            _yaw = Mathf.LerpAngle(_fromYaw, _toYaw, session.Alpha);
            float shake = GameSettings.Calm ? 0f : _jolt * Mathf.Sin(Time.time * 34f);
            _body.SetPositionAndRotation(Vector3.Lerp(_from, _to, session.Alpha) + Vector3.up * _ground, Quaternion.Euler(shake * 0.8f, _yaw, shake * 0.5f));

            bool shut = sim.Buses.At(0) != null;   // 운전하는 사람이 있으면 문을 닫는다
            if (shut != _shut)
            {
                _shut = shut;
                if (shut) _door.Close();
                else _door.Open();
            }
            var me = session.Local;
            bool ride = session.Player != null && me != null && me.BusSeat >= 0;
            if (ride) session.Player.Sit(SeatAt(me.BusSeat), _yaw, !_riding);
            _riding = ride;
        }

        // 정류장에 돌려놓는다. 내가 거기 서 있으면 길로 비켜선다.
        private void Park(GameSession session)
        {
            _held = false;
            _tick = -1;
            bool away = (_to - WorkMap.BusSpot).sqrMagnitude > 0.01f;
            _body.SetPositionAndRotation(WorkMap.BusSpot + Vector3.up * _ground, Quaternion.Euler(0f, WorkMap.BusYaw, 0f));
            if (_shut) _door.Open();
            _shut = false;
            var player = session.Player;
            if (!away || player == null) return;
            var at = _body.InverseTransformPoint(player.transform.position);
            if (Mathf.Abs(at.x) < 1.9f && Mathf.Abs(at.z) < 5.3f && at.y < 3.4f) player.Teleport(WorkMap.BusExit, player.YawDeg);
        }
    }
}
