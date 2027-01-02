using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    // 1_Game의 한 판(DP GameSession의 자리, DP D-36). 타이틀부터 플레이까지 같은 씬에서 한다: 타이틀 → 게임 만들기 또는 참가 → 플레이.
    // 시뮬레이션(GameSim)을 고정 틱으로 돌리고, 입력을 명령으로 바꿔 넣는다.
    // 화면 표시는 같은 오브젝트의 표시 컴포넌트가 맡는다(DP D-41): PlayersView(다른 사람의 몸), MenuView(시작 화면과 Esc 메뉴), TitleStage(인트로와 시작 화면의 카메라), GameAudio(소리), TempMenuView(F1 네트워크 상태).
    // 그 컴포넌트들은 Sim.State와 이번 프레임의 사건(FrameEvents)을 읽기만 한다.
    // 네트워크(DP D-51): 혼자면 이 오브젝트가 고정 틱으로 Step한다. 방을 열었으면(호스트) 같은 틱에 참가자들의 명령을 더해 Step하고 그 묶음을 보낸다.
    // 참가자는 틱마다 입력을 보내고, 호스트의 틱 묶음이 오면 그 명령으로 Step한다(GameNetworkSystem). 이동은 각자 정한 위치를 보낸다(DP D-36).
    // DP와 다른 점: 시작 확대 연출(Intro)·저장과 이어하기·창(SessionWindows)이 없다. 내 입력은 아래 LocalInput이 맡는다(DP는 SessionInput + GameControls).
    public sealed class GameSession : MonoBehaviour
    {
        public PlayerController Player;
        public int Seed = 1;                        // 맵 seed. 접속 승인에서 호스트의 판과 같은지 본다. 맵이 생기면 맵 배치에 쓴다
        public int LocalPlayerId;
        public WorkTuning Tuning = new WorkTuning(); // 근무 수치(노션 DATA-03, DATA-04의 시작 값)

        public GameSim Sim;
        public SessionMode Mode;
        public bool Saved;        // 하던 이 게임이 이 컴퓨터에 저장되어 있다
        public bool SaveFailed;   // 방금 저장하지 못했다. 화면이 알리고 끈다
        public List<SimEvent> FrameEvents = new List<SimEvent>();   // 이번 프레임의 사건. Update 처음에 비우고 틱마다 쌓는다
        public float Alpha;                        // 지난 틱과 이번 틱 사이 어디쯤인지(0~1). 움직이는 것의 보간에 쓴다

        // 내 입력. 프레임마다 읽고 틱마다 보낸다.
        public sealed class LocalInput
        {
            public bool Attack;                    // 주 행동(마우스 왼쪽)을 누르고 있다
            public bool InteractHeld;              // E를 누르고 있다
            private bool _interactPressed;
            public bool ThrowPressed, ThrowHeld;   // 마우스 오른쪽을 이번 프레임에 눌렀다, 누르고 있다
            public byte Drive;                     // 지게차를 몰 때 누르고 있는 WASD, Shift, Space(ForkliftSystem.Forward 등)
            public bool PocketPressed;             // 이번 프레임에 Q를 눌렀다
            public bool TapPressed;                // 이번 프레임에 마우스 왼쪽을 눌렀다(타이밍 바)

            // 이번 틱에 보낼 E 누름. 한 번 꺼내면 지운다.
            public bool TakeInteractPressed()
            {
                bool pressed = _interactPressed;
                _interactPressed = false;
                return pressed;
            }

            public void Read(bool active)
            {
                var keyboard = Keyboard.current;
                var mouse = Mouse.current;
                Attack = active && mouse != null && mouse.leftButton.isPressed;
                TapPressed = active && mouse != null && mouse.leftButton.wasPressedThisFrame;
                ThrowPressed = active && mouse != null && mouse.rightButton.wasPressedThisFrame;
                ThrowHeld = active && mouse != null && mouse.rightButton.isPressed;
                PocketPressed = active && keyboard != null && keyboard.qKey.wasPressedThisFrame;
                InteractHeld = active && keyboard != null && keyboard.eKey.isPressed;
                Drive = !active || keyboard == null ? (byte)0 : (byte)((keyboard.wKey.isPressed ? ForkliftSystem.Forward : 0) | (keyboard.sKey.isPressed ? ForkliftSystem.Back : 0) | (keyboard.aKey.isPressed ? ForkliftSystem.Left : 0) | (keyboard.dKey.isPressed ? ForkliftSystem.Right : 0) | (keyboard.leftShiftKey.isPressed ? ForkliftSystem.Shake : 0) | (keyboard.spaceKey.isPressed ? ForkliftSystem.Raise : 0));
                if (active && keyboard != null && keyboard.eKey.wasPressedThisFrame) _interactPressed = true;
            }
        }

        // 던지려고 모은 힘 0~1. 모으고 있지 않으면 -1이다. 내 화면에만 있고, 던질 때 명령에 담아 보낸다(P-207).
        public float ThrowCharge { get; private set; } = -1f;

        // 화면에 그릴 판. 시작 화면에서는 AI만 일하는 배경 판이고, 플레이 중에는 진짜 판이다. 배경 판은 네트워크와 상관없다.
        public GameSim Shown => Mode == SessionMode.Playing ? Sim : _demo;
        public bool MenuOpen;                       // Esc 메뉴가 열려 있다(MenuView)

        private const int _demoWarmTicks = 1500;    // 배경 판은 50초쯤 미리 일한 상태로 보여 준다
        private static readonly List<SimCommand> _noCommands = new List<SimCommand>();
        private GameSim _demo;
        private int _demoWarm;
        private float _demoTime;
        private TitleStage _stage;
        private bool _styleSent;

        private LocalInput _input = new LocalInput();
        private SessionTicker _ticker;
        private float _smoothUntil;                 // 스냅샷으로 다시 맞춘 뒤 이때까지 움직이는 것을 끌어당긴다(DP D-55)
        private float _farFromSimSince = -1f;       // 참가자: 내 몸이 판 위치와 멀어진 때(DP D-127)

        public SimPlayer Local => Sim != null && LocalPlayerId >= 0 && LocalPlayerId < Sim.State.Players.Count ? Sim.State.Players[LocalPlayerId] : null;

        private GameNetworkSystem Net => Main.Instance != null && Main.Instance.IsInitialized ? Main.Instance.Network : null;
        public bool Online => Net != null && Net.Online;
        public bool IsNetClient => Net != null && Net.IsClient;
        public bool IsNetHost => Net != null && Net.IsHost;

        // 혼자 할 때 Esc로 마우스를 풀면(임시 메뉴) 판이 멈춘다. 여럿이면 멈추지 않는다(P-187).
        public bool Paused => !Online && Mode == SessionMode.Playing && Player != null && !Player.CursorLocked && !Player.Typing;

        private void Awake()
        {
            _ticker = new SessionTicker(this);
        }

        private void Start()
        {
            // 화면 상태와 네트워크는 앱 수명의 Main이 맡는다. 1_Game을 바로 Play해 Main이 없으면 만든다.
            if (Main.Instance == null) new GameObject("Main").AddComponent<Main>();
            if (Player == null) Player = FindFirstObjectByType<PlayerController>();
            // 타이틀에서 시작한다. 조작은 판을 시작할 때 켠다.
            Mode = SessionMode.Title;
            SetPlayerActive(false);
            gameObject.AddComponent<PlayersView>().Session = this;
            gameObject.AddComponent<WorkView>().Session = this;
            gameObject.AddComponent<WorkHud>().Session = this;
            gameObject.AddComponent<TempMenuView>().Session = this;
            var home = gameObject.AddComponent<HomeStage>();
            home.Session = this;
            gameObject.AddComponent<DayRecordView>().Stage = home;
            _stage = gameObject.AddComponent<TitleStage>();
            _stage.Session = this;
            var menu = gameObject.AddComponent<MenuView>();
            menu.Session = this;
            menu.Stage = _stage;
            gameObject.AddComponent<InvoiceTyping>().Session = this;
            gameObject.AddComponent<UpgradePanel>().Session = this;
            var audio = gameObject.AddComponent<GameAudio>();
            audio.Session = this;
            audio.Stage = _stage;
            audio.Home = home;
            GameSettings.Load();
            if (Main.Instance != null && Main.Instance.IsInitialized)
            {
                Main.Instance.Network.SimSource = () => Sim;
                Main.Instance.UI.BindGame(this);
            }
        }

        // 타이틀의 게임 만들기. 판을 만들고 플레이어를 출발 자리에 둔다. 멀티면 TitleCommandHandler가 방을 먼저 연다.
        // saved: 저장한 게임을 이어서 할 때의 판(GameSave.Read). 새 게임이면 null
        public void StartGame(GameState saved = null)
        {
            if (Mode != SessionMode.Title) return;
            var net = Net;
            string token = net != null && net.Online ? net.SessionToken : "local";
            bool room = net != null && net.Online;
            Sim = new GameSim(1, Seed, Tuning, System.Environment.TickCount, room);   // 주문과 더미는 판마다 다르다. 방은 직원 없이 시작한다
            if (saved != null) Sim.Resume(saved, token);
            else if (room) Sim.Shifts.WaitForCards();   // 여럿이면 출근 카드를 찍어야 첫 근무가 시작된다(P-224)
            LocalPlayerId = 0;
            Sim.State.Players[LocalPlayerId].Token = token;
            Saved = saved != null;
            _ticker.Reset();
            var me = Local;
            if (Player != null && me != null) Player.Teleport(me.Position, me.YawDeg);
            SetPlayerActive(true);
            Mode = SessionMode.Playing;
        }

        // 타이틀의 참가: 호스트의 스냅샷을 받으면 그 상태로 판을 만들고 바로 시작한다.
        private void BeginJoinedGame(GameState state)
        {
            Sim = new GameSim(1, Seed, Tuning);
            Sim.RestoreState(state);
            LocalPlayerId = Net.LocalSlot;
            _ticker.Reset();
            var local = Local;
            if (Player != null && local != null) Player.Teleport(local.Position, local.YawDeg);
            SetPlayerActive(true);
            Mode = SessionMode.Playing;
        }

        // 조작을 켜고 끈다. 끄면 마우스도 풀린다(PlayerController.OnDisable). 카메라는 타이틀에서도 켜 둔다(타이틀 카메라가 따로 없다).
        private void SetPlayerActive(bool active)
        {
            if (Player != null) Player.enabled = active;
        }

        // 판 명령(Action). 참가자면 호스트로 보내고, 호스트가 다음 틱 묶음에 넣어 모두에게 적용한다.
        public void Enqueue(SimCommand command) => _ticker.Enqueue(command, Net);

        // 타이틀로 나간다. 게임 씬을 다시 열어 처음 상태로 돌린다(DP D-34). 부팅 씬이 없으면(1_Game을 바로 Play) 이 씬만 다시 연다.
        public void ReturnToTitle()
        {
            if (Online) Net.Leave();   // 호스트면 방을 닫고, 있던 사람들도 시작 화면으로 돌아간다(P-181)
            if (Main.Instance != null && SceneManager.GetSceneByPath(Main.GameScene).isLoaded && SceneManager.sceneCount > 1) Main.Instance.ReloadGameScene();
            else SceneManager.LoadScene(gameObject.scene.path);
        }

        private void Update()
        {
            UpdateSession();
            var main = Main.Instance;
            if (main != null && main.IsInitialized) main.UI.GameFrame();
        }

        private void OnDestroy()
        {
            var main = Main.Instance;
            if (main != null && main.UI != null) main.UI.UnbindGame(this);
        }

        private void UpdateSession()
        {
            FrameEvents.Clear();
            var net = Net;
            // 연결이 끊기거나 호스트가 판을 닫았다. 이유는 타이틀이 보여 준다(GameNetworkSystem.EndReasonKey).
            if (net != null && net.TakeLost())
            {
                if (Mode != SessionMode.Title) ReturnToTitle();
                return;
            }
            if (net != null && net.IsClient && net.TakeSnapshot(out var snapshot))
            {
                if (Mode == SessionMode.Title) BeginJoinedGame(snapshot);
                else if (Sim != null)
                {
                    // 어긋나서 다시 받았거나 끊겼다 다시 붙었다. 내 자리가 많이 다르면 몸도 옮긴다.
                    Sim.RestoreState(snapshot);
                    LocalPlayerId = net.LocalSlot;
                    _ticker.Reset();
                    _smoothUntil = Time.time + SmoothSeconds;
                    var me = Local;
                    if (Player != null && me != null && (Player.transform.position - me.Position).sqrMagnitude > 9f) Player.Teleport(me.Position, me.YawDeg);
                }
            }
            if (Mode == SessionMode.Title) StepDemo();
            if (Mode != SessionMode.Playing || Sim == null) return;
            SendStyle(net);
            if (Sim.State.Shift.Phase == ShiftPhase.DayOver)   // 하루의 기록을 닫았다(SYS-16 30번)
            {
                ReturnToTitle();
                return;
            }
            _input.Read(Player != null && Player.CursorLocked && !Player.Typing);
            WorkInput();
            _ticker.Advance(_input, net);
            Autosave(net);
            FeelHits();
            if (net != null && net.IsClient && net.State == NetState.Playing) PullToSim();
        }

        // 휴식 시작과 설비 구매 때 저장하고 퇴근 버스가 떠나면 지운다(P-136, SYS-16 30번). 방을 연 사람의 컴퓨터에서만 한다.
        private void Autosave(GameNetworkSystem net)
        {
            if (net != null && net.IsClient) return;
            bool save = false, left = false;
            foreach (var e in FrameEvents)
            {
                if (e.Type == SimEventType.BreakStarted || e.Type == SimEventType.LunchStarted ||
                    e.Type == SimEventType.HomeTime || e.Type == SimEventType.PrinterUpgraded || e.Type == SimEventType.StaffHired || e.Type == SimEventType.StaffTrained || e.Type == SimEventType.StaffPlaced) save = true;
                else if (e.Type == SimEventType.BusLeft) left = true;
            }
            if (left)
            {
                GameSave.Delete();
                Saved = false;
            }
            else if (save && Sim.State.Shift.Phase == ShiftPhase.Break)
            {
                SaveFailed = !GameSave.Write(Sim.State);
                if (!SaveFailed) Saved = true;
            }
        }

        // 시작 화면의 배경: AI 10마리가 송장부터 트럭까지 일한다. 처음에는 프레임마다 조금씩 앞서 돌려 일이 벌어진 상태를 만든다.
        private void StepDemo()
        {
            if (_demo == null)
            {
                _demo = new GameSim(1, Seed, WorkTuning.Demo(), System.Environment.TickCount);
                _demo.State.Players[0].Present = false;
                _demoWarm = _demoWarmTicks;
            }
            int steps = Mathf.Min(_demoWarm, 40);
            _demoWarm -= steps;
            _demoTime += Time.deltaTime;
            while (_demoTime >= _demo.TickDt && steps < 45)
            {
                _demoTime -= _demo.TickDt;
                steps++;
            }
            if (_demoTime > 0.2f) _demoTime = 0f;
            for (int i = 0; i < steps; i++)
            {
                _demo.Step(_noCommands);
                if (_demoWarm > 0) continue;
                foreach (var e in _demo.State.Events) FrameEvents.Add(e);
            }
        }

        // 배경 판이 보여 줄 만큼 일했는지. 그 전에는 화면을 가린다(TitleStage).
        public bool DemoReady => _demo != null && _demoWarm <= 0;

        // 판에 들어가면 꾸민 모습을 한 번 알린다(P-210).
        private void SendStyle(GameNetworkSystem net)
        {
            if (_styleSent || Local == null || (net != null && net.IsClient && net.State != NetState.Playing)) return;
            _styleSent = true;
            Enqueue(SimCommand.Action(LocalPlayerId, GameSettings.Style.Key));
        }

        // 판에서 내가 맞거나 넘어졌으면 내 몸을 민다. 이동은 각자 화면이 정하므로 여기서 한다.
        private void FeelHits()
        {
            if (Player == null) return;
            foreach (var e in FrameEvents)
            {
                if (e.PlayerId != LocalPlayerId) continue;
                if (e.Type == SimEventType.PlayerHit || e.Type == SimEventType.PlayerFell) Player.Knock(e.To);
                else if (e.Type == SimEventType.PlayerFlung) Player.Fling(e.To);
                else if (e.Type == SimEventType.PlayerFainted) Player.Knock(e.To);
                else if (e.Type == SimEventType.PlayerHopped) Player.Hop(e.Amount);
                else if (e.Type == SimEventType.PlayerBounced)
                {
                    Player.Knock(e.To);
                    Player.Hop(0.45f);
                }
                else if (e.Type == SimEventType.PlayerCoughed) Player.Shake(Tuning.CoughSeconds);
                else if (e.Type == SimEventType.PlayerMoved || e.Type == SimEventType.PlayerRodeBack) Player.Teleport(e.To, e.Amount);
                else if (e.Type == SimEventType.ForkliftLeft || e.Type == SimEventType.BusStepped) Player.Teleport(e.To, Player.YawDeg);
                else if (e.Type == SimEventType.CarSkewered) Player.Shake(0.35f);
                else if (e.Type == SimEventType.ForkliftBumped || e.Type == SimEventType.CarShaken || e.Type == SimEventType.BusBumped) Player.Shake(0.2f);
            }
        }

        // 내 화면에 보이는 타이밍 바의 바늘 자리(0~1)
        public float Needle(SimPlayer me) => LabelSystem.Needle(me.LabelTime + Alpha * Sim.TickDt, Tuning.NeedleSeconds);

        // 던지기, 들었을 때의 속도, 개발자 모드
        private void WorkInput()
        {
            var me = Local;
            if (me == null || Player == null) return;
            bool carrying = me.Held >= 0;
            float stagger = me.Stun > 0f ? 0.3f : 1f;   // 휘청이는 동안 느리다
            float coffee = me.Coffee > 0f ? Tuning.CoffeeSpeed : 1f, dizzy = VendorSystem.Dizzy(me);
            coffee *= Sim.Upgrades.Speed;   // 내 능력의 이동 속도(P-269)
            Player.WalkScale = (carrying ? Tuning.CarryWalk : 1f) * stagger * coffee;
            Player.RunScale = me.Drinking > 0f || me.Eating > 0f ? Player.WalkScale * Player.WalkSpeed / Player.RunSpeed : (carrying ? Tuning.CarryRun : 1f) * stagger * coffee * (me.Sneakers ? Tuning.SneakersSpeed : 1f);   // 마시거나 먹는 동안 달리지 못한다
            var held = Sim.Hands.Held(me);
            if (held != null && held.Type == ThingType.Sack)   // 자루가 클수록 느리고, 달리지 못한다(SYS-16 19번)
            {
                Player.WalkScale = HomeSystem.CarrySpeed(held.Size) / Player.WalkSpeed * stagger;
                Player.RunScale = Player.WalkScale * Player.WalkSpeed / Player.RunSpeed;
            }
            Player.DizzyRollDeg = Tuning.DizzyRollDeg * dizzy;
            Player.DizzyWalkDeg = Tuning.DizzyWalkDeg * dizzy;
            Player.Driving = me.Driving;
            Player.Fallen = me.Down > 0f;
            Player.Frozen = me.Cough > 0f;
            Player.Heavy = held != null && held.Type == ThingType.Sack;
            Player.Belt = Sim.Rail.Running ? WorkMap.BeltAt(Player.transform.position) * Tuning.BeltSpeed : Vector3.zero;
            if (me.LabelBox >= 0 && _input.TapPressed) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.TapKey(me.LabelRound, Needle(me))));
            ChargeThrow(me);
            if (_input.PocketPressed) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.PocketAction));
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f10Key.wasPressedThisFrame) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.FinishAction));
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f11Key.wasPressedThisFrame) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.HomeAction));
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.LunchAction));
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f7Key.wasPressedThisFrame) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.BossAction));
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f6Key.wasPressedThisFrame) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.RailAction));
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.CrowbarAction));
            if (Debug.isDebugBuild && Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.SojuAction));
        }

        // 마우스 오른쪽을 누르고 있으면 힘이 모이고, 떼면 던진다. 바로 떼면 예전과 같은 거리로 간다(P-207).
        // 맞거나 넘어져 떨어뜨리거나, 다른 것을 들거나, 마우스를 풀면 모은 힘이 사라진다.
        private void ChargeThrow(SimPlayer me)
        {
            var held = Sim.Hands.Held(me);
            if (held != null && !HandSystem.Throwable(held) && _input.ThrowPressed) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.ThrowKey(0f)));   // 못 던지는 까닭은 판이 알린다
            if (held == null || !HandSystem.Throwable(held) || SlapSystem.Helpless(me) || !Player.CursorLocked)
            {
                ThrowCharge = -1f;
                return;
            }
            if (held.Type == ThingType.Invoice || held.Type == ThingType.Carton)   // 송장과 접힌 박스는 힘을 모으지 않는다. 늘 2m쯤 날아가 흩어진다(P-231)
            {
                ThrowCharge = -1f;
                if (_input.ThrowPressed) Enqueue(SimCommand.Action(LocalPlayerId, GameSim.ThrowKey(0f)));
                return;
            }
            if (ThrowCharge < 0f)
            {
                if (_input.ThrowPressed) ThrowCharge = 0f;
                return;
            }
            if (_input.ThrowHeld)
            {
                ThrowCharge = Mathf.Min(1f, ThrowCharge + Time.deltaTime / Mathf.Max(0.05f, Tuning.ChargeSeconds));
                return;
            }
            Enqueue(SimCommand.Action(LocalPlayerId, GameSim.ThrowKey(ThrowCharge)));
            ThrowCharge = -1f;
        }

        // 참가자: 호스트가 내 위치를 받지 않으면(위치 검사, DP D-127) 판의 내 위치는 그대로 남는다. 내 몸이 판 위치와 오래 멀리 떨어져 있으면 판 위치로 옮긴다.
        // 보통 이동으로 생기는 차이(왕복 지연 + 틱 버퍼)는 PullToSimSeconds 안에 줄어든다.
        private void PullToSim()
        {
            var me = Local;
            if (Player == null || me == null || me.Cargo >= 0)   // 실려 가는 동안은 트럭이 몸을 옮긴다(WorkView.Ride)
            {
                _farFromSimSince = -1f;
                return;
            }
            float far = NetProtocol.PullToSimDistance;
            if ((Player.transform.position - me.Position).sqrMagnitude <= far * far)
            {
                _farFromSimSince = -1f;
                return;
            }
            if (_farFromSimSince < 0f) _farFromSimSince = Time.time;
            if (Time.time - _farFromSimSince < NetProtocol.PullToSimSeconds) return;
            _farFromSimSince = -1f;
            Player.Teleport(me.Position, Player.YawDeg);
        }

        public const float SmoothSeconds = 0.25f;

        // 스냅샷으로 다시 맞춘 직후에는 움직이는 것을 새 자리로 순간이동하지 않고 0.25초 동안 끌어당긴다(DP D-55). 8m 넘게 차이 나면 바로 옮긴다.
        public Vector3 Smooth(Vector3 drawn, Vector3 target)
        {
            if (Time.time >= _smoothUntil || (drawn - target).sqrMagnitude > 64f) return target;
            return Vector3.Lerp(drawn, target, 1f - Mathf.Exp(-Time.deltaTime * 18f));
        }
    }
}
