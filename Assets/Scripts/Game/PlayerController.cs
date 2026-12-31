using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts
{
    // 내 몸의 이동과 카메라(DP FirstPersonController의 자리). 결정 번호는 노션 "햄스터 물류센터" 허브의 번호다. 수치는 DATA-04의 시작 값이다.
    // 시점은 1인칭만 있다(P-101, P-137). WASD 걷기, 왼쪽 Shift 달리기(P-157, 지치지 않는다 P-153), Space 점프(P-196, P-197), 뛰어서 턱에 닿으면 기어오르기(P-245), 마우스 시점.
    // Esc를 누르면 마우스가 풀리고 메뉴가 열린다(MenuView). 마우스가 풀려 있으면 시점과 이동 입력을 받지 않는다(중력은 계속).
    // 이동은 클라이언트 권한이다(DP D-36): 이 위치를 틱마다 판에 보낸다. 다른 사람은 PlayersView가 그린다.
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public Transform CameraPivot;
        public float WalkSpeed = 3f;
        [System.NonSerialized] public bool Fallen;                        // 넘어져 있다. 못 움직이고 화면이 옆으로 눕는다
        [System.NonSerialized] public bool Riding;                        // 퇴근 버스에 앉아 있다. 몸을 멈추고 카메라는 HomeStage가 잡는다
        [System.NonSerialized] public bool Driving;                       // 지게차나 버스를 타고 있다. 몸은 ForkliftView와 BusView가 자리에 앉히고, 둘러보기만 한다
        [System.NonSerialized] public bool Typing;                        // 송장을 치고 있다. 마우스가 풀리고, 시점과 이동, Esc를 받지 않는다(InvoiceTyping)
        [System.NonSerialized] public bool Heavy;                         // 해바라기씨 자루를 안고 있다. 뛰지 못한다(SYS-09 62번)
        [System.NonSerialized] public Vector3 Belt;                       // 움직이는 레일 위에서 실려 가는 속도(GameSession이 정한다)
        [System.NonSerialized] public bool Frozen;                        // 콜록거린다. 서 있지만 못 움직인다
        [System.NonSerialized] public float WalkScale = 1f, RunScale = 1f;   // 물건을 들면 느려진다(GameSession이 정한다)
        [System.NonSerialized] public float DizzyRollDeg, DizzyWalkDeg;      // 술에 취해 기우는 각도와 비뚤어지는 각도(GameSession이 정한다)
        public float RunSpeed = 5f;           // GameSim.RunSpeed(위치 검사)와 맞춘다
        public float JumpSpeed = 4.8f;        // 0.6m 높이, 0.5초 동안 떠 있다(P-197). 높이 = v²/2g, 시간 = 2v/g
        public float Gravity = 19.2f;
        public float EyeHeight = 0.85f;       // 햄스터 눈높이(m). 키는 1m다
        public float ClimbReach = 0.85f, ClimbSeconds = 0.32f;   // 뛰어서 닿은 턱이 발보다 이만큼까지 높으면 올라선다(DATA-04)
        [Tooltip("마우스 1픽셀당 회전 각도(도)")]
        public float MouseSensitivity = 0.08f;
        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;
        public float YawDeg => _yaw;
        public float PitchDeg => _pitch;

        private CharacterController _body;
        private float _yaw, _pitch, _verticalSpeed;
        private Vector3 _fling;      // 빠루에 맞아 날아가는 속도(m/s). 땅에 닿으면 미끄러지다 멈춘다
        private float _launch;       // 이번 프레임에 떠오를 속도
        private Vector3 _knock;      // 맞거나 부딪혀 밀리는 속도(m/s)
        private Vector3 _climbFrom, _climbTo;
        private float _climb = -1f;  // 기어오르기 시작한 뒤 지난 정도 0~1. 오르는 중이 아니면 -1
        private float _lie, _shake;  // 누운 정도 0~1, 화면 흔들림 남은 초
        private float _impact, _impactSide = 1f;

        private void Awake()
        {
            _body = GetComponent<CharacterController>();
            _yaw = transform.eulerAngles.y;
        }

        private void OnDisable()
        {
            SetCursorLock(false);
        }

        // 판이 정한 자리로 옮긴다(출발 자리, 다시 받은 판).
        public void Teleport(Vector3 position, float yawDeg)
        {
            if (_body == null) _body = GetComponent<CharacterController>();
            _climb = -1f;
            Driving = false;
            _body.enabled = false;
            transform.position = position;
            _body.enabled = true;
            _yaw = yawDeg;
            _verticalSpeed = 0f;
            _launch = 0f;
            _fling = _knock = Vector3.zero;
            _lie = _impact = _shake = 0f;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        // 지게차의 자리에 앉힌다. 지게차가 돈 만큼 시선도 돌고, 마우스로 둘러볼 수 있다. fresh: 방금 탔다. 앞을 본다.
        public void Sit(Vector3 seat, float yawDeg, bool fresh)
        {
            Driving = true;
            if (_body.enabled) _body.enabled = false;
            if (fresh)
            {
                _yaw = yawDeg;
                _pitch = 8f;
            }
            else _yaw += Mathf.DeltaAngle(_seatYaw, yawDeg);
            _seatYaw = yawDeg;
            _climb = -1f;
            _verticalSpeed = _launch = 0f;
            _fling = _knock = Vector3.zero;
            transform.SetPositionAndRotation(seat, Quaternion.Euler(0f, _yaw, 0f));
            UpdateCamera();
        }

        private float _seatYaw;
        private const float _seatEye = 0.2f;   // 운전석에서는 박힌 차의 지붕 너머가 보이게 조금 높이 본다

        // 타격 한 번에 시선이 한 번만 밀렸다가 돌아온다. 조준 방향에는 영향을 주지 않는다.
        public void Knock(Vector3 distance)
        {
            _knock = distance * _knockDrag;
            Impact(distance);
        }

        private void Impact(Vector3 distance)
        {
            float side = Vector3.Dot(transform.right, distance.normalized);
            _impactSide = Mathf.Abs(side) > 0.18f ? Mathf.Sign(side) : -_impactSide;
            _impact = 0.28f;
        }

        // 빠루에 맞아 1.1m 떠올라 distance만큼 날아간다(SYS-11). 위치 검사(NetMoveGuard)의 속도 한도 안이다.
        public void Fling(Vector3 distance)
        {
            const float up = 6.5f;
            _launch = up;
            _fling = distance / (2f * up / Gravity + 1f / _flingDrag);
            Impact(distance);
        }

        private const float _flingDrag = 6f;

        // 꽁초를 밟고 height만큼 뛰어오른다(SYS-12 29번).
        public void Hop(float height)
        {
            _launch = Mathf.Sqrt(2f * Gravity * height);
            _shake = 0.3f;
        }

        // 지게차의 포크가 들어 올리거나 옆으로 민다.
        public void Nudge(Vector3 by)
        {
            if (_body != null && _body.enabled) _body.Move(by);
        }

        public void Shake(float seconds) => _shake = Mathf.Max(_shake, seconds);

        // 2초에 한 번 좌우로 흔들린다(SYS-10 19번).
        private static float Reel => Mathf.Sin(Time.time * Mathf.PI);

        private const float _knockDrag = 7f;

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (!Typing && keyboard != null && keyboard.escapeKey.wasPressedThisFrame) SetCursorLock(false);
            // 다시 잠그는 것은 메뉴의 계속하기다(MenuView)
            if (_body.enabled == (Riding || Driving)) _body.enabled = !(Riding || Driving);   // 앉은 동안 몸이 버스 문이나 지게차에 끼지 않게 판정을 끈다
            if (Riding) return;

            var move = Vector3.zero;
            bool jump = false, run = false;
            if (CursorLocked && !Typing && keyboard != null && mouse != null)
            {
                var look = mouse.delta.ReadValue();
                _yaw += look.x * MouseSensitivity * GameSettings.Sensitivity;
                _pitch = Mathf.Clamp(_pitch - look.y * MouseSensitivity * GameSettings.Sensitivity, -85f, 85f);
                if (Driving) return;
                float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                move = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
                jump = keyboard.spaceKey.wasPressedThisFrame;
                run = keyboard.leftShiftKey.isPressed;
            }
            if (Driving) return;
            if (Heavy) jump = false;
            if (Fallen || Frozen)
            {
                move = Vector3.zero;
                jump = false;
            }
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

            if (_climb >= 0f && StepClimb()) return;
            if (_launch > 0f)
            {
                _verticalSpeed = _launch;
                _launch = 0f;
            }
            else if (_body.isGrounded)
            {
                _fling *= Mathf.Exp(-_flingDrag * Time.deltaTime);
                _verticalSpeed = -1f;
                if (jump) _verticalSpeed = JumpSpeed;
            }
            else _verticalSpeed -= Gravity * Time.deltaTime;
            var velocity = Quaternion.Euler(0f, Reel * DizzyWalkDeg, 0f) * transform.TransformDirection(move) * (run ? RunSpeed * RunScale : WalkSpeed * WalkScale);
            velocity += _knock + _fling;
            if (_body.isGrounded) velocity += Belt;
            _knock *= Mathf.Exp(-_knockDrag * Time.deltaTime);
            velocity.y = _verticalSpeed;
            if ((_body.Move(velocity * Time.deltaTime) & CollisionFlags.Above) != 0 && _verticalSpeed > 0f) _verticalSpeed = 0f;   // 머리가 닿으면 바로 내려온다

            if (!_body.isGrounded && _fling.sqrMagnitude < 0.5f && _knock.sqrMagnitude < 0.5f && move.sqrMagnitude > 0.1f && !Heavy) TryClimb(transform.TransformDirection(move).normalized);
            UpdateCamera();
        }

        // ---------- 기어오르기(P-245) ----------

        private const int _climbMask = ~0;   // 투명한 벽이 있는 Ignore Raycast 레이어까지 본다

        // 공중에서 가는 쪽에 올라설 수 있는 턱이 있으면 잡는다. 걸어서는 부르지 않는다.
        private void TryClimb(Vector3 way)
        {
            var feet = transform.position;
            float radius = _body.radius;
            for (int i = 0; i < 2; i++)   // 가까운 턱을 먼저, 없으면 조금 더 먼 곳을 본다
            {
                var over = feet + way * (radius + 0.12f + i * 0.2f) + Vector3.up * (ClimbReach + 0.05f);
                if (!Physics.Raycast(over, Vector3.down, out var hit, ClimbReach - 0.1f, _climbMask, QueryTriggerInteraction.Ignore)) continue;
                if (hit.normal.y < 0.75f || hit.collider is CapsuleCollider || hit.collider is CharacterController) continue;   // 가파르거나 남의 머리다
                var to = hit.point + way * 0.1f;
                to.y = hit.point.y + 0.03f;
                float keep = radius * 0.8f;
                if (Crowded(to + Vector3.up * (keep / hit.normal.y + 0.06f), to + Vector3.up * _body.height, keep)) continue;   // 위에 설 틈이 없다
                _climbFrom = feet;
                _climbTo = to;
                _climb = 0f;
                _verticalSpeed = 0f;
                return;
            }
        }

        private static readonly Collider[] _near = new Collider[8];

        // 나 말고 다른 것이 이 자리를 차지하고 있는지
        private bool Crowded(Vector3 low, Vector3 high, float radius)
        {
            int count = Physics.OverlapCapsuleNonAlloc(low, high, radius, _near, _climbMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (_near[i] != _body) return true;
            return false;
        }

        // 먼저 위로 오르고 끝에서 앞으로 넘어간다. 맞거나 넘어지면 놓친다. 아직 오르는 중이면 true.
        private bool StepClimb()
        {
            if (Fallen || _launch > 0f || _knock.sqrMagnitude > 0.5f)
            {
                _climb = -1f;
                return false;
            }
            _climb = Mathf.Min(1f, _climb + Time.deltaTime / Mathf.Max(0.05f, ClimbSeconds));
            float up = Mathf.SmoothStep(0f, 1f, _climb * 1.4f), over = Mathf.SmoothStep(0f, 1f, (_climb - 0.35f) / 0.65f);
            var at = Vector3.Lerp(_climbFrom, _climbTo, over);
            at.y = Mathf.Lerp(_climbFrom.y, _climbTo.y, up);
            _body.enabled = false;   // 턱에 걸리지 않게 판정을 끄고 옮긴다
            transform.position = at;
            _body.enabled = true;
            _verticalSpeed = -1f;
            if (_climb >= 1f) _climb = -1f;
            UpdateCamera();
            return true;
        }

        private void UpdateCamera()
        {
            if (CameraPivot == null) return;
            _lie = Mathf.MoveTowards(_lie, Fallen ? 1f : 0f, Time.deltaTime / (Fallen ? 0.31f : 0.4f));
            _impact = Mathf.Max(0f, _impact - Time.deltaTime);
            _shake = Mathf.Max(0f, _shake - Time.deltaTime);
            float drop = Mathf.SmoothStep(0f, 1f, _lie);
            float roll = Fallen ? _lie * _lie * (2f - _lie) : Mathf.SmoothStep(0f, 1f, (_lie - 0.09f) / 0.82f);
            float hit = GameSettings.Calm ? 0f : Mathf.SmoothStep(0f, 1f, (0.28f - _impact) / 0.075f)
                * Mathf.SmoothStep(0f, 1f, _impact / 0.205f);
            float shake = GameSettings.Calm ? 0f : Mathf.Min(_shake, 0.4f) * 5f;
            var tremble = Quaternion.Euler(Mathf.Sin(Time.time * 71f) * 2.5f * shake - 2f * hit, 0f,
                Mathf.Sin(Time.time * 57f) * 4f * shake - 3.5f * _impactSide * hit);
            float tilt = GameSettings.Calm ? 0f : -_impactSide * 53f * roll + Reel * DizzyRollDeg;
            CameraPivot.SetPositionAndRotation(transform.position + Vector3.up * Mathf.Lerp(EyeHeight + (Driving ? _seatEye : 0f), 0.3f, drop),
                Quaternion.Euler(_pitch, _yaw, tilt) * tremble);
        }

        // 조작을 다시 잡는다(메뉴의 계속하기, 판을 시작할 때).
        public void Lock() => SetCursorLock(true);

        private void SetCursorLock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
