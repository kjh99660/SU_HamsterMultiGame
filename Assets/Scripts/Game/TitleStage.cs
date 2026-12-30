using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    // 시작 화면의 무대: 인트로, 일하는 물류센터를 보여 주는 카메라, 꾸미기의 햄스터. 화면의 글과 단추는 MenuView가 맡는다.
    // 인트로(P-212, 글 없이): 새벽 버스로 출근해 줄지어 들어가는 햄스터들(CommuteIntro) → 바쁜 물류센터와 제목. 아무 키나 누르면 넘어간다.
    // 인트로는 게임을 켰을 때 한 번만 나온다. 판에서 시작 화면으로 돌아오면 바로 메뉴다.
    public sealed class TitleStage : MonoBehaviour
    {
        private struct Shot
        {
            public Vector3 From, To, LookFrom, LookTo;
            public float Fov;

            public Shot(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float fov)
            {
                From = from;
                To = to;
                LookFrom = lookFrom;
                LookTo = lookTo;
                Fov = fov;
            }
        }

        // 센터 안을 번갈아 보여 준다. 첫 구도는 아트 담당이 잡은 카메라 자리에서 시작한다. 메뉴가 왼쪽에 있어서 볼거리를 오른쪽에 둔다.
        private static readonly Shot[] _shots =
        {
            new Shot(new Vector3(12.3f, 4.6f, -10.3f), new Vector3(9.4f, 4.2f, -8.4f), new Vector3(-6.5f, 0.6f, 5f), new Vector3(-7.5f, 0.6f, 6f), 52f),
            new Shot(new Vector3(3.4f, 3.2f, 11.6f), new Vector3(1.2f, 2.6f, 9.2f), new Vector3(-8.5f, 0.4f, 6f), new Vector3(-9f, 0.5f, 5f), 50f),
            new Shot(new Vector3(-16.5f, 4.4f, -13f), new Vector3(-15.5f, 3.4f, -9f), new Vector3(-3f, 0.6f, 0f), new Vector3(-4f, 0.8f, 4f), 54f),
            new Shot(new Vector3(6f, 7f, 44f), new Vector3(1f, 5f, 38f), new Vector3(-1f, 3f, 15f), new Vector3(-2f, 2.4f, 16f), 48f),
        };
        private const float _shotSeconds = 16f, _fade = 0.6f;
        private const float _introEnd = CommuteIntro.Length + 1.2f;
        private static readonly Vector3 _dressSpot = new Vector3(5f, 0f, 2f);     // 센터 안의 빈 바닥. 뒤로 레일과 트럭이 보인다

        private static bool _introShown;

        public GameSession Session;

        public bool InIntro => _intro >= 0f;
        public float IntroTime => _intro;                 // 인트로의 초. 인트로가 아니면 음수다
        public float Veil { get; private set; } = 1f;     // 화면을 덮는 검은색 0~1
        public float Bars { get; private set; }           // 위아래 검은 띠 0~1
        public bool LogoOut => _intro < 0f || _intro >= CommuteIntro.Length;
        public bool Dressing { get; private set; }

        private int _shot;
        private float _intro = -1f, _tour, _spin = 18f, _blink = 1f;
        private bool _ready, _left;
        private int _pose = -1;
        private float _poseTime, _startHeight, _endHeight;
        private Quaternion _startLean, _endLean;
        private float _fov;
        private GoodsModel _paint;
        private CommuteIntro _commute;
        private HamsterModel _model;

        private Camera Lens => Session != null && Session.Player != null && Session.Player.CameraPivot != null ? Session.Player.CameraPivot.GetComponent<Camera>() : null;

        // 꾸미기를 열고 닫는다. 검은 화면으로 한 번 덮었다가 바뀐다.
        public void Dress(bool on)
        {
            if (Dressing == on) return;
            Dressing = on;
            _blink = 1f;
            _spin = 18f;
            if (on) Restyle(false);
            else if (_model != null) _model.Root.gameObject.SetActive(false);
        }

        // 바꿀 때마다 따봉, 브이, 양손 포즈를 번갈아 보여 준다.
        public void Restyle(bool react = true)
        {
            if (_paint == null) return;
            if (!react || _model == null)
            {
                if (_model != null) Destroy(_model.Root.gameObject);
                _model = HamsterModel.Build(transform, _paint, GameSettings.Style);
                _pose = -1;
                if (!react) return;
            }
            _pose = (_pose + 1) % 3;
            _poseTime = 0f;
            float side = _pose == 0 ? 1f : _pose == 1 ? -1f : 0f;
            _startLean = _model.Body.localRotation;
            _startHeight = _model.Body.localPosition.y;
            _endLean = Quaternion.Euler(-3f, -(16f + side * 9f), side * 6f);
            _endHeight = Mathf.Abs(side) * 0.022f;
            _model.BeginPose(GameSettings.Style, _pose);
        }

        public void Spin(float degrees) => _spin += degrees;

        private void LateUpdate()
        {
            var lens = Lens;
            if (lens == null) return;
            if (Session.Mode != SessionMode.Title)
            {
                Leave(lens);
                return;
            }
            if (_paint == null)
            {
                var work = GetComponent<WorkView>();
                _paint = work != null ? work.Models : null;
                if (_paint == null)
                {
                    if (work != null && !work.enabled) Veil = 0f;   // 맵을 찾지 못했다. 메뉴는 쓸 수 있게 화면을 연다
                    return;
                }
                _fov = lens.fieldOfView;
            }
            if (!_ready)
            {
                Veil = 1f;
                if (!Session.DemoReady) return;
                _ready = true;
                if (!_introShown) BeginIntro();
                _introShown = true;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (_intro >= 0f) Intro(lens, dt);
            else if (Dressing) ShowModel(lens, dt);
            else Tour(lens, dt);
        }

        private void Leave(Camera lens)
        {
            if (_left) return;
            _left = true;
            if (_fov > 0f) lens.fieldOfView = _fov;
            Veil = Bars = 0f;
            _intro = -1f;
            Clear();
            if (_model != null) Destroy(_model.Root.gameObject);
            _model = null;
        }

        private static void Aim(Camera lens, Vector3 at, Vector3 look, float fov)
        {
            lens.transform.SetPositionAndRotation(at, Quaternion.LookRotation(look - at));
            lens.fieldOfView = fov;
        }

        // ---------- 물류센터 구경 ----------

        private void Tour(Camera lens, float dt)
        {
            _tour += dt;
            if (_tour >= _shotSeconds)
            {
                _tour = 0f;
                _shot = (_shot + 1) % _shots.Length;
            }
            var shot = _shots[_shot];
            float k = Mathf.SmoothStep(0f, 1f, _tour / _shotSeconds);
            Aim(lens, Vector3.Lerp(shot.From, shot.To, k), Vector3.Lerp(shot.LookFrom, shot.LookTo, k), shot.Fov);
            _blink = Mathf.MoveTowards(_blink, 0f, dt / _fade);
            float edge = Mathf.Min(_tour, _shotSeconds - _tour) / _fade;
            Veil = Mathf.Max(_blink, 1f - Mathf.Clamp01(edge));
            Bars = Mathf.MoveTowards(Bars, 0f, dt * 2f);
        }

        // ---------- 꾸미기 ----------

        private void ShowModel(Camera lens, float dt)
        {
            if (_model == null) Restyle(false);
            _blink = Mathf.MoveTowards(_blink, 0f, dt / 0.35f);
            Veil = _blink;
            Bars = 0f;
            var view = new Vector3(-1f, 0f, 1f).normalized;     // 카메라가 보는 쪽
            var right = new Vector3(1f, 0f, 1f).normalized;
            var from = _dressSpot - view * 3.3f - right * 0.75f + Vector3.up * 1.05f;   // 햄스터가 화면 오른쪽에 선다
            Aim(lens, from, from + view * 3.3f + Vector3.down * 0.4f, 42f);
            var turn = Quaternion.LookRotation(-view) * Quaternion.Euler(0f, _spin, 0f);
            if (_pose < 0)
            {
                _model.Move(_dressSpot, turn, false, false, false, 0f);
                return;
            }
            // 드래그 회전은 포즈가 끝난 뒤에도 계속 반영한다.
            _model.Root.SetPositionAndRotation(_dressSpot, turn);
            const float duration = 0.34f;
            if (_poseTime >= duration) return;
            _poseTime = Mathf.Min(_poseTime + dt, duration);

            // 발을 살짝 딛고 몸부터 돌린 다음 팔, 손끝 순서로 마무리한다.
            float body = Mathf.SmoothStep(0f, 1f, _poseTime / 0.28f);
            float arm = Mathf.SmoothStep(0f, 1f, (_poseTime - 0.025f) / 0.28f);
            float hand = Mathf.SmoothStep(0f, 1f, (_poseTime - 0.06f) / (duration - 0.06f));
            float height = Mathf.Lerp(_startHeight, _endHeight, body);
            height = Mathf.Lerp(height, 0.041f, 4f * body * (1f - body));
            _model.Body.SetLocalPositionAndRotation(Vector3.up * height, Quaternion.Slerp(_startLean, _endLean, body));
            _model.BlendPose(arm, hand);
        }

        // ---------- 인트로 ----------

        private void BeginIntro()
        {
            _commute = CommuteIntro.Begin(transform, _paint, gameObject.scene == SceneManager.GetActiveScene());
            if (_commute == null) return;   // 버스가 없는 맵이면 바로 시작 화면이다
            _intro = 0f;
            Bars = 1f;
        }

        private void Intro(Camera lens, float dt)
        {
            _intro += dt;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            bool skip = (keyboard != null && keyboard.anyKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame);
            if (skip && _intro > 0.3f && _intro < CommuteIntro.Length) _intro = CommuteIntro.Length;
            if (_intro < CommuteIntro.Length)
            {
                _commute.Draw(lens, _intro);
                Veil = _commute.Veil;
                return;
            }
            Clear();   // 화면이 검을 때 버스와 조명을 되돌린다
            Tour(lens, dt);
            Veil = 1f - Mathf.Clamp01((_intro - CommuteIntro.Length) / 0.5f);
            if (_intro < _introEnd) return;
            _intro = -1f;
            _blink = 0f;
        }

        private void Clear()
        {
            if (_commute != null) _commute.Remove();
            _commute = null;
        }

        private void OnDestroy() => Clear();
    }
}
