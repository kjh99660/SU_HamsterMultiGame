using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Assets.Scripts
{
    // 한 판의 시뮬레이션(DP D-36, D-41). 순수 C#이고 고정 틱(30Hz)으로 Step한다. 모두가 같은 명령을 같은 순서로 Step해 같은 상태가 된다(DP D-51).
    // 여기에는 참가·나가기·끊김(자리 맡아 두기)·돌아오기와 입력이 있고, 근무 규칙은 시스템 클래스(Sim/Work)로 나눠 Step에서 차례로 부른다.
    // 지킬 것(판이 어긋나지 않게): 난수는 State.Random만, 시간은 TickDt만, 사전을 돌 때는 키 순서로, 화면·Unity 시간(Time.*)은 읽지 않는다.
    public sealed class GameSim
    {
        public const int DefaultMaxPlayers = 4;       // 1~4인(P-100)

        public const string ThrowAction = "Throw", FinishAction = "DevFinishShift", PocketAction = "Pocket", SojuAction = "DevSoju", CrowbarAction = "DevCrowbar", BossAction = "DevBoss", HomeAction = "DevHome", RailAction = "DevRail", LunchAction = "DevLunch", TypeEndAction = "TypeEnd", PrintAction = "Print:", TapAction = "Tap:";   // SimCommandType.Action의 Key

        // 던지기는 모은 힘을 0~100으로 함께 보낸다: "Throw:73"(P-207)
        public static string ThrowKey(float charge) => ThrowAction + ":" + Mathf.RoundToInt(Mathf.Clamp01(charge) * 100f);

        // 송장 뽑기: "Print:번호:그림:이름". 빈칸이면 번호 0, 그림 -1이다(P-229)
        public static string PrintKey(int number, int picture, string name) =>
            System.FormattableString.Invariant($"{PrintAction}{number}:{picture}:{name}");

        // 음수(그림 없음 = -1)도 방장과 참가자의 시스템 언어에 관계없이 같은 값으로 읽는다.
        private static bool ReadNumber(string text, out int value) =>
            int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);

        // 같은 단계에서 보낸 두 명령이 연달아 결제되지 않게, 보고 있던 단계도 보낸다.
        private const string UpgradePrefix = "Upgrade:";
        public static string UpgradeAction(UpgradeKind part, int currentLevel) =>
            System.FormattableString.Invariant($"{UpgradePrefix}{(int)part}:{currentLevel}");

        private void BuyUpgrade(SimPlayer p, string key)
        {
            var parts = key.Substring(UpgradePrefix.Length).Split(':');
            if (parts.Length == 2 && ReadNumber(parts[0], out int part) && ReadNumber(parts[1], out int level))
                Upgrades.Buy(p, (UpgradeKind)part, level);
        }

        // 강화 컴퓨터의 직원 명령: "Staff:Hire:이름", "Staff:Place:번호:업무:순위", "Staff:Train:번호:능력:보고 있던 단계"(P-270~P-272)
        private const string StaffPrefix = "Staff:";
        public static string HireAction(int name) => System.FormattableString.Invariant($"{StaffPrefix}Hire:{name}:0:0");
        public static string PlaceAction(int worker, StaffTask task, int rank) => System.FormattableString.Invariant($"{StaffPrefix}Place:{worker}:{(int)task}:{rank}");
        public static string TrainAction(int worker, StaffSkill skill, int level) => System.FormattableString.Invariant($"{StaffPrefix}Train:{worker}:{(int)skill}:{level}");

        private void ManageStaff(SimPlayer p, string key)
        {
            var parts = key.Split(':');
            if (parts.Length != 5 || !ReadNumber(parts[2], out int a) || !ReadNumber(parts[3], out int b) || !ReadNumber(parts[4], out int c)) return;
            if (parts[1] == "Hire") Staff.Hire(p, a);
            else if (parts[1] == "Place") Staff.Place(p, a, b, c);
            else if (parts[1] == "Train") Staff.Train(p, a, b, c);
        }

        // 타이밍 바를 눌렀다: "Tap:구역 번호:바늘 자리(0~1000)"(P-236)
        public static string TapKey(int round, float needle) => TapAction + round + ":" + Mathf.RoundToInt(Mathf.Clamp01(needle) * 1000f);

        private void Print(SimPlayer p, string key)
        {
            var parts = key.Substring(PrintAction.Length).Split(new[] { ':' }, 3);
            if (parts.Length == 3 && ReadNumber(parts[0], out int number) && ReadNumber(parts[1], out int picture)) Printer.Print(p, number, picture, parts[2]);
        }

        private void Tap(SimPlayer p, string key)
        {
            var parts = key.Substring(TapAction.Length).Split(':');
            if (parts.Length == 2 && int.TryParse(parts[0], out int round) && int.TryParse(parts[1], out int needle)) Labels.Tap(p, needle / 1000f, round);
        }

        private static bool IsThrow(string key, out float charge)
        {
            charge = 0f;
            if (key == null || !key.StartsWith(ThrowAction, System.StringComparison.Ordinal)) return false;
            if (key.Length > ThrowAction.Length + 1 && int.TryParse(key.Substring(ThrowAction.Length + 1), out int percent)) charge = Mathf.Clamp(percent, 0, 100) / 100f;
            return true;
        }

        public GameState State;
        public WorkTuning Tuning;
        public AimSystem Aim;
        public HandSystem Hands;
        public ThingSystem Things;
        public OrderSystem Orders;
        public PrinterSystem Printer;
        public UpgradeSystem Upgrades;
        public StaffSystem Staff;
        public RailSystem Rail;
        public PackSystem Pack;
        public LabelSystem Labels;
        public TruckSystem Trucks;
        public ShiftSystem Shifts;
        public WorkerSystem Workers;
        public SlapSystem Slaps;
        public ChaseSystem Chases;
        public VendorSystem Vendors;
        public LockerSystem Lockers;
        public BarnSystem Barn;
        public HomeSystem Home;
        public BossSystem Bosses;
        public CafeSystem Cafe;
        public LadySystem Ladies;
        public ForkliftSystem Forklifts;
        public BusSystem Buses;
        public float TickDt = 1f / 30f;               // DP와 같은 30Hz
        public int MaxPlayers = DefaultMaxPlayers;
        public readonly bool Room;                    // 친구와 하는 방. 처음 직원의 수만 다르고, 판을 만들 때만 쓴다
        public float ReconnectSeconds = 120f;         // 끊긴 자리를 맡아 두는 초. AI가 정한 임시값이다(DP는 시트 Config Net.ReconnectSeconds)
        public float RunSpeed = 5f;                   // 위치 검사(NetMoveGuard)의 기준 속도(m/s). 달리기 속도(DATA-04). PlayerController.RunSpeed와 맞춘다
        public Bounds World = new Bounds(Vector3.zero, new Vector3(200f, 120f, 200f));   // 맵을 감싼 상자. 울타리 안(x ±44, z -29~58)이 모두 들어간다

        // seed: 맵 번호(접속 승인에서 비교한다). luck: 주문과 더미를 섞는 난수의 씨앗. 0이면 seed를 쓴다. room: 친구와 하는 방인지
        public GameSim(int players, int seed, WorkTuning tuning, int luck = 0, bool room = false)
        {
            Room = room;
            Tuning = tuning ?? new WorkTuning();
            Aim = new AimSystem(this);
            Hands = new HandSystem(this);
            Things = new ThingSystem(this);
            Orders = new OrderSystem(this);
            Printer = new PrinterSystem(this);
            Upgrades = new UpgradeSystem(this);
            Staff = new StaffSystem(this);
            Rail = new RailSystem(this);
            Pack = new PackSystem(this);
            Labels = new LabelSystem(this);
            Trucks = new TruckSystem(this);
            Shifts = new ShiftSystem(this);
            Workers = new WorkerSystem(this);
            Slaps = new SlapSystem(this);
            Chases = new ChaseSystem(this);
            Vendors = new VendorSystem(this);
            Lockers = new LockerSystem(this);
            Barn = new BarnSystem(this);
            Bosses = new BossSystem(this);
            Cafe = new CafeSystem(this);
            Ladies = new LadySystem(this);
            Home = new HomeSystem(this);
            Forklifts = new ForkliftSystem(this);
            Buses = new BusSystem(this);
            int count = Mathf.Clamp(players, 1, MaxPlayers);
            State = new GameState { Seed = seed, PlayerCount = count, Random = new SimRandom(unchecked((uint)(luck != 0 ? luck : seed))) };
            for (int i = 0; i < count; i++) State.Players.Add(NewPlayer(i));
            Vendors.Begin();
            Lockers.Begin();
            Buses.Reset();
            Forklifts.Begin();
            Shifts.Begin();
        }

        public SimThing Thing(int id)
        {
            foreach (var thing in State.Things) if (thing.Id == id) return thing;
            return null;
        }

        // 근무의 사건을 알린다. thing이 있으면 그 자리도 싣는다.
        public void Emit(SimEventType type, int playerId, SimThing thing) =>
            State.Events.Add(new SimEvent { Type = type, PlayerId = playerId, Id = thing != null ? thing.Id : -1, To = thing != null ? ThingSystem.Where(thing) : Vector3.zero });

        // 하려던 일이 안 된 까닭을 그 사람에게 알린다. AI가 한 일(-1)은 알리지 않는다.
        public void Fail(int playerId, FailReason reason)
        {
            if (playerId < 0 || reason == FailReason.None) return;
            State.Events.Add(new SimEvent { Type = SimEventType.ActionFailed, PlayerId = playerId, Id = -1, Amount = (int)reason });
        }

        // 출발 자리. 버스를 만들기 전에는 출근 카드 기계(x 7.2, 위쪽 벽) 앞에서 시작한다(SYS-16 초안). 번호마다 1.2m씩 옆으로 서서 일하는 곳을 본다.
        public Vector3 SpawnPoint(int id) => new Vector3(5.4f + id * 1.2f, 0f, 12.3f);
        public float SpawnYawDeg => 230f;

        // 첫 근무를 기다리는 동안에는 출근 카드 기계를 보고 선다(P-224).
        public float SpawnYaw(Vector3 at)
        {
            return State.Shift.Number != 0 ? SpawnYawDeg : CardYaw(at);
        }

        private static float CardYaw(Vector3 at)
        {
            var to = WorkMap.Card.center - at;
            return Mathf.Repeat(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 360f);
        }

        private SimPlayer NewPlayer(int id) => new SimPlayer { Id = id, Position = SpawnPoint(id), LastPosition = SpawnPoint(id), YawDeg = SpawnYaw(SpawnPoint(id)), Style = new HamsterStyle { Vest = id } };

        // ---------- 한 틱 ----------

        public void Step(IReadOnlyList<SimCommand> commands)
        {
            State.Events.Clear();
            // 참가·나가기를 먼저 한다.
            bool roster = false;
            foreach (var cmd in commands)
            {
                if (cmd.Type == SimCommandType.Join)
                {
                    roster |= Join(cmd.Key) >= 0;
                }
                else if (cmd.Type == SimCommandType.Leave && cmd.PlayerId >= 0 && cmd.PlayerId < State.Players.Count)
                {
                    var leaving = State.Players[cmd.PlayerId];
                    if (leaving.Present) Leave(leaving);
                    else if (leaving.ReserveTimer > 0f) leaving.ReserveTimer = TickDt * 0.5f;   // 맡아 둔 자리도 이번 틱에 비운다
                    roster = true;
                }
                else if (cmd.Type == SimCommandType.Disconnect && cmd.PlayerId >= 0 && cmd.PlayerId < State.Players.Count && State.Players[cmd.PlayerId].Present)
                {
                    Disconnect(State.Players[cmd.PlayerId], ReconnectSeconds);
                    roster = true;
                }
            }
            foreach (var p in State.Players) UpdateReserve(p);
            if (roster) UpdatePlayerCount();

            foreach (var cmd in commands)
            {
                if (cmd.PlayerId < 0 || cmd.PlayerId >= State.Players.Count) continue;
                var p = State.Players[cmd.PlayerId];
                if (!p.Present) continue;
                switch (cmd.Type)
                {
                    case SimCommandType.Input:
                        if (!p.Seated && !p.Driving) p.Position = cmd.Position;
                        p.YawDeg = cmd.YawDeg;
                        p.PitchDeg = cmd.PitchDeg;
                        p.Attack = cmd.Attack;
                        p.InteractHeld = cmd.InteractHeld;
                        p.Drive = cmd.Drive;
                        if (cmd.Interact) Hands.Interact(p);
                        break;
                    case SimCommandType.Action:
                        if (IsThrow(cmd.Key, out float charge)) Hands.Throw(p, charge);
                        else if (HamsterStyle.TryParse(cmd.Key, out var style)) Dress(p, style);
                        else if (cmd.Key == TypeEndAction) p.Typing = false;
                        else if (cmd.Key != null && cmd.Key.StartsWith(PrintAction, System.StringComparison.Ordinal)) Print(p, cmd.Key);
                        else if (cmd.Key != null && cmd.Key.StartsWith(UpgradePrefix, System.StringComparison.Ordinal)) BuyUpgrade(p, cmd.Key);
                        else if (cmd.Key != null && cmd.Key.StartsWith(StaffPrefix, System.StringComparison.Ordinal)) ManageStaff(p, cmd.Key);
                        else if (cmd.Key != null && cmd.Key.StartsWith(TapAction, System.StringComparison.Ordinal)) Tap(p, cmd.Key);
                        else if (cmd.Key == PocketAction) Hands.Pocket(p);
                        else if (cmd.Key == SojuAction && p.Id == 0) State.SojuNext = true;
                        else if (cmd.Key == BossAction && p.Id == 0)
                        {
                            if (State.Lady.Here) Ladies.Cheat();   // 점심시간에는 아주머니에게 쓴다(SYS-13 44번)
                            else Bosses.Cheat();
                        }
                        else if (cmd.Key == LunchAction && p.Id == 0) Shifts.GoLunch();
                        else if (cmd.Key == CrowbarAction && p.Id == 0) Lockers.Cheat(p);
                        else if (cmd.Key == RailAction && p.Id == 0) Rail.Break();
                        else if (cmd.Key == HomeAction && p.Id == 0) Shifts.GoHome();
                        else if (cmd.Key == FinishAction && p.Id == 0) Shifts.Finish();   // 방장(1번 자리)만
                        State.Events.Add(new SimEvent { Type = SimEventType.PlayerAction, PlayerId = p.Id, Key = cmd.Key });
                        break;
                }
            }
            Slaps.Step();
            Chases.StepCigars();
            Vendors.Step();
            Bosses.Step();
            Cafe.Step();
            Ladies.Step();
            Shifts.Step();
            Forklifts.Step();
            Buses.Step();
            Lockers.Step();
            Printer.Step();
            Upgrades.Step();
            Labels.Step();
            Workers.Step();
            Rail.Step();
            Pack.Step();
            Things.Step();
            Trucks.Step();
            State.Tick++;
        }

        // 꾸민 모습을 입힌다. 조끼는 사람을 구분하는 색이라, 남이 입고 있으면 다음 색으로 넘어간다(P-107).
        private void Dress(SimPlayer p, HamsterStyle style)
        {
            for (int i = 0; i < HamsterStyle.Vests && VestTaken(p, style.Vest); i++) style.Vest = (style.Vest + 1) % HamsterStyle.Vests;
            p.Style = style;
        }

        private bool VestTaken(SimPlayer me, int vest)
        {
            foreach (var p in State.Players) if (p != me && (p.Present || p.ReserveTimer > 0f) && p.Style.Vest == vest) return true;
            return false;
        }

        // ---------- 참가·나가기(DP PlayerLifeSystem) ----------

        // 진행 중인 판에 들어온다. 같은 토큰으로 맡아 둔 자리가 있으면 그 자리로 돌아온다(PlayerReturned).
        // 아니면 비어 있는 자리(나간 플레이어의 번호, 맡아 둔 자리는 빼고)를 먼저 쓰고, 없으면 새 번호를 연다. 자리가 없으면(최대 인원) -1.
        // token: 들어온 사람을 알아보는 값(참가 토큰). PlayerJoined 사건의 Key로 돌려준다.
        private int Join(string token)
        {
            var already = token == null ? null : State.Players.Find(x => x.Present && x.Token == token);
            if (already != null)
            {
                State.Events.Add(new SimEvent { Type = SimEventType.PlayerReturned, PlayerId = already.Id, Key = token, To = already.Position, Amount = already.YawDeg });
                return already.Id;   // 이미 판에 있다(같은 토큰이 두 번 들어오지 않게)
            }
            var held = token == null ? null : State.Players.Find(x => !x.Present && (x.ReserveTimer > 0f || x.Saved) && x.Token == token);
            if (held != null)
            {
                held.Present = true;
                held.Saved = false;
                held.ReserveTimer = 0f;
                State.Events.Add(new SimEvent { Type = SimEventType.PlayerReturned, PlayerId = held.Id, Key = token, To = held.Position, Amount = held.YawDeg });
                return held.Id;
            }
            SimPlayer p = State.Players.Find(x => !x.Present && x.ReserveTimer <= 0f && !x.Saved);
            if (p == null && State.Players.Count >= MaxPlayers)
            {
                p = State.Players.Find(x => !x.Present && x.ReserveTimer <= 0f);   // 저장한 게임에 있던 사람의 자리라도 쓴다
                if (p == null) return -1;
                Hands.EmptyPocket(p);
            }
            if (p == null)
            {
                p = NewPlayer(State.Players.Count);
                State.Players.Add(p);
            }
            else
            {
                int id = p.Id;
                p = NewPlayer(id);
                State.Players[id] = p;
            }
            p.Token = token;
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerJoined, PlayerId = p.Id, Key = token, To = p.Position, Amount = p.YawDeg });
            return p.Id;
        }

        // 연결이 끊겼다. 자리를 seconds 동안 맡아 둔다. 판에서는 나간 것처럼 보인다.
        private void Disconnect(SimPlayer p, float seconds)
        {
            if (!p.Present) return;
            Hands.DropAll(p);
            p.Present = false;
            p.Attack = false;
            p.InteractHeld = false;
            p.ReserveTimer = Mathf.Max(seconds, TickDt);
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerDisconnected, PlayerId = p.Id, Amount = p.ReserveTimer });
        }

        // 맡아 둔 자리의 시간을 센다. 다 되면 자리를 비운다.
        private void UpdateReserve(SimPlayer p)
        {
            if (p.Present || p.ReserveTimer <= 0f) return;
            p.ReserveTimer -= TickDt;
            if (p.ReserveTimer > 0f) return;
            p.ReserveTimer = 0f;
            p.Token = null;
            Hands.EmptyPocket(p);
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerLeft, PlayerId = p.Id, To = p.Position });
        }

        // 판에서 나간다. 자리는 다음에 들어오는 사람이 쓴다.
        private void Leave(SimPlayer p)
        {
            if (!p.Present) return;
            Hands.DropAll(p);
            Hands.EmptyPocket(p);
            p.InteractHeld = false;
            p.Token = null;
            p.ReserveTimer = 0f;
            p.Present = false;
            p.Attack = false;
            State.Events.Add(new SimEvent { Type = SimEventType.PlayerLeft, PlayerId = p.Id, To = p.Position });
        }

        // 저장한 게임을 이어서 한다(P-181, SYS-16 8번). 방장은 1번 자리이고 출근 카드 기계 앞에 선다. 나머지 자리는 돌아올 때까지 비워 둔다.
        // 판을 만든 바로 뒤, 첫 Step 전에 방장만 부른다. 참가자는 스냅샷으로 받는다.
        public void Resume(GameState state, string token)
        {
            RestoreState(state);
            // 강화가 나뉘기 전의 저장: 인쇄기와 함께 오르던 입, 네 칸이던 테이블, 보낸 상자를 맞춘다(P-253, P-258, P-266).
            if (State.Levels.Length < (int)UpgradeKind.Count) System.Array.Resize(ref State.Levels, (int)UpgradeKind.Count);
            if (State.Table.Count > Upgrades.TableSlots)
            {
                State.Levels[(int)UpgradeKind.Table] = Mathf.Clamp(State.Table.Count - Tuning.TableStart, 0, UpgradeTable.MaxLevel(UpgradeKind.Table));
                State.Levels[(int)UpgradeKind.Mouth] = State.PrinterLevel;
                State.BoxesSent = State.Shift.DaySent * Tuning.Orders(1);
            }
            Pack.Fit();
            Staff.Adopt(WorkTuning.FullStaff);   // 이름이 없던 때의 직원은 늘 10마리였다
            while (State.Lockers.Count < WorkMap.AllLockers) State.Lockers.Add(new SimLocker());   // 도우미의 사물함이 없던 때의 저장
            if (State.Shift.Lunch && !State.Workers.Exists(CafeSystem.Diner)) Cafe.Seat();         // 자리가 번호로 정해지던 때의 저장
            if (State.Purchases == 0) State.Purchases = CountPurchases();                          // 산 수를 세지 않던 때의 저장
            // 예전 저장에서 인쇄기에 걸려 있던 송장도 새 배출구에 맞춘다.
            foreach (var paper in State.Things)
                if (paper.Place == ThingPlace.Printer || paper.Place == ThingPlace.Printing) paper.Position = WorkMap.PrinterSlot;
            foreach (var p in State.Players)
            {
                bool host = p.Id == 0;
                if (!host && !p.Present && p.ReserveTimer <= 0f && !p.Saved) continue;   // 비어 있던 자리
                if (!host) Hands.DropAll(p);   // 손에 든 것은 그 자리에 두고, 주머니에 든 것은 남는다
                LabelSystem.Stop(p);
                p.Saved = !host;
                p.Present = host;
                p.ReserveTimer = 0f;
                if (host) p.Token = token;
                p.Position = p.LastPosition = SpawnPoint(p.Id);
                p.YawDeg = CardYaw(p.Position);
                p.PitchDeg = 0f;
                p.Velocity = Vector3.zero;
                p.Attack = p.AttackWas = p.InteractHeld = p.Carded = p.Typing = p.Seated = p.Driving = p.Out = false;
                p.Stun = p.Down = p.Cough = p.CardHold = p.PryHold = p.Drinking = p.Eating = 0f;
                p.BusSeat = p.Cargo = p.PryLocker = -1;
                p.Drive = 0;
            }
            UpdatePlayerCount();   // 다음 근무부터 지금 인원에 맞춘다(P-136)
        }

        // 산 수를 저장하지 않던 때의 판에서 지금까지 산 것을 어림한다. 그때는 직원이 10마리로 시작했다.
        private int CountPurchases()
        {
            int count = Mathf.Max(0, Staff.Count - 10);
            for (int i = 0; i < (int)UpgradeKind.Count; i++) count += Upgrades.Level((UpgradeKind)i);
            foreach (var w in State.Workers) foreach (int level in w.Skills) count += level;
            return count;
        }

        // 판 상태를 통째로 바꾼다(중간 참가 스냅샷, 어긋나서 다시 받은 판, 끊겼다 다시 붙은 판).
        public void RestoreState(GameState state)
        {
            State = state;
        }

        private void UpdatePlayerCount()
        {
            int count = 0;
            foreach (var p in State.Players) if (p.Present) count++;
            State.PlayerCount = Mathf.Clamp(count, 1, MaxPlayers);
        }
    }
}
