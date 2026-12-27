using UnityEngine;
using UnityEngine.InputSystem;

namespace Assets.Scripts
{
    // 내 몸의 이동과 카메라(DP FirstPersonController의 자리). 결정 번호는 노션 "햄스터 물류센터" 허브의 번호다. 수치는 DATA-04의 시작 값이다.
    // 시점은 1인칭만 있다(P-101, P-137). WASD 걷기, 왼쪽 Shift 달리기(P-157, 지치지 않는다 P-153), Space 점프(P-196, P-197), 마우스 시점.
    // Esc를 누르면 마우스가 풀리고 메뉴가 열린다(MenuView). 마우스가 풀려 있으면 시점과 이동 입력을 받지 않는다(중력은 계속).
    // 이동은 클라이언트 권한이다(DP D-36): 이 위치를 틱마다 판에 보낸다. 다른 사람은 PlayersView가 그린다.
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        public Transform CameraPivot;
        public float WalkSpeed = 3f;
        [System.NonSerialized] public bool Fallen;                        // 넘어져 있다. 못 움직이고 화면이 옆으로 눕는다
        [System.NonSerialized] public bool Riding;                        // 퇴근 버스에 앉아 있다. 몸을 멈추고 카메라는 HomeStage가 잡는다
        [System.NonSerialized] public bool Typing;                        // 송장을 치고 있다. 마우스는 잠근 채로 시점과 이동, Esc를 받지 않는다(InvoiceTyping)
        [System.NonSerialized] public bool Frozen;                        // 콜록거린다. 서 있지만 못 움직인다
        [System.NonSerialized] public float WalkScale = 1f, RunScale = 1f;   // 물건을 들면 느려진다(GameSession이 정한다)
        [System.NonSerialized] public float DizzyRollDeg, DizzyWalkDeg;      // 술에 취해 기우는 각도와 비뚤어지는 각도(GameSession이 정한다)
        public float RunSpeed = 5f;           // GameSim.RunSpeed(위치 검사)와 맞춘다
        public float JumpSpeed = 4.8f;        // 0.6m 높이, 0.5초 동안 떠 있다(P-197). 높이 = v²/2g, 시간 = 2v/g
        public float Gravity = 19.2f;
        public float EyeHeight = 0.85f;       // 햄스터 눈높이(m). 키는 1m다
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
        private float _lie, _shake;  // 누운 정도 0~1, 화면 흔들림 남은 초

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
            _body.enabled = false;
            transform.position = position;
            _body.enabled = true;
            _yaw = yawDeg;
            _verticalSpeed = 0f;
            _launch = 0f;
            _fling = _knock = Vector3.zero;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        // 맞거나 부딪혀 distance만큼 밀린다. 화면이 0.2초 흔들린다(DATA-04).
        public void Knock(Vector3 distance)
        {
            _knock = distance * _knockDrag;
            _shake = 0.2f;
        }

        // 빠루에 맞아 1.1m 떠올라 distance만큼 날아간다(SYS-11). 위치 검사(NetMoveGuard)의 속도 한도 안이다.
        public void Fling(Vector3 distance)
        {
            const float up = 6.5f;
            _launch = up;
            _fling = distance / (2f * up / Gravity + 1f / _flingDrag);
            _shake = 0.4f;
        }

        private const float _flingDrag = 6f;

        // 꽁초를 밟고 height만큼 뛰어오른다(SYS-12 29번).
        public void Hop(float height)
        {
            _launch = Mathf.Sqrt(2f * Gravity * height);
            _shake = 0.3f;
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
            if (_body.enabled == Riding) _body.enabled = !Riding;   // 앉은 동안 몸이 버스 문에 끼지 않게 판정을 끈다
            if (Riding) return;

            var move = Vector3.zero;
            bool jump = false, run = false;
            if (CursorLocked && !Typing && keyboard != null && mouse != null)
            {
                var look = mouse.delta.ReadValue();
                _yaw += look.x * MouseSensitivity * GameSettings.Sensitivity;
                _pitch = Mathf.Clamp(_pitch - look.y * MouseSensitivity * GameSettings.Sensitivity, -85f, 85f);
                float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
                float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
                move = Vector3.ClampMagnitude(new Vector3(x, 0f, z), 1f);
                jump = keyboard.spaceKey.wasPressedThisFrame;
                run = keyboard.leftShiftKey.isPressed;
            }
            if (Fallen || Frozen)
            {
                move = Vector3.zero;
                jump = false;
            }
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);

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
            _knock *= Mathf.Exp(-_knockDrag * Time.deltaTime);
            velocity.y = _verticalSpeed;
            if ((_body.Move(velocity * Time.deltaTime) & CollisionFlags.Above) != 0 && _verticalSpeed > 0f) _verticalSpeed = 0f;   // 머리가 닿으면 바로 내려온다

            UpdateCamera();
        }

        private void UpdateCamera()
        {
            if (CameraPivot == null) return;
            _lie = Mathf.MoveTowards(_lie, Fallen ? 1f : 0f, Time.deltaTime * (Fallen ? 5f : 3f));
            _shake = Mathf.Max(0f, _shake - Time.deltaTime);
            float lie = Mathf.SmoothStep(0f, 1f, _lie), shake = GameSettings.Calm ? 0f : Mathf.Min(_shake, 0.4f) * 5f;
            var tremble = Quaternion.Euler(Mathf.Sin(Time.time * 71f) * 2.5f * shake, 0f, Mathf.Sin(Time.time * 57f) * 4f * shake);
            CameraPivot.SetPositionAndRotation(transform.position + Vector3.up * Mathf.Lerp(EyeHeight, 0.3f, lie), Quaternion.Euler(_pitch, _yaw, 62f * lie + (GameSettings.Calm ? 0f : Reel * DizzyRollDeg)) * tremble);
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
