using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 근무의 물건, 트럭, 벽의 트럭 그림, 종을 그린다. 판(GameSim)을 읽기만 한다. GameSession이 붙인다.
    // 맵의 물건은 이름으로 찾는다(HamsterMapLayout이 만든 "Layout (LV-01)" 아래).
    public sealed class WorkView : MonoBehaviour
    {
        public GameSession Session;

        private Transform _layout, _things, _bell;
        private TruckModel[] _trucks = new TruckModel[WorkMap.Lanes];
        private int[] _serials = new int[WorkMap.Lanes];
        private const float _rideMost = 26f;                    // 짐칸에 탄 내 몸이 트럭을 따라가는 거리. 트럭이 사라지는 거리와 같다
        private bool _riding;                                   // 짐칸에 탄 채 실려 가는 중
        private Vector3 _rideSpot;
        private float _rideYaw, _rideFar;
        private float[] _drive = new float[WorkMap.Lanes];      // 트럭이 자리에서 떨어진 거리(m)
        private float[] _speed = new float[WorkMap.Lanes];
        private List<Transform> _pictures = new List<Transform>();
        private int _picturesLit = -1, _picturesGoal = -1;
        private GoodsModel _models;
        private CartonModel _cartons;
        private WorkersView _workers;
        private StackGhost _ghost;
        private PawView _paw;
        private int _pawFur = -1;
        private RestView _rest;
        private RailView _rail;
        private LockerView _lockers;
        private BarnView _barn;
        private BossView _boss;
        private CafeView _cafe;
        private readonly Dictionary<int, float> _swings = new Dictionary<int, float>();   // 빠루를 휘두른 사람과 그 시각
        private Material _unlit, _outline;
        private Quaternion _bellRest;
        private float _bellTime;
        private Dictionary<int, ThingView> _views = new Dictionary<int, ThingView>();
        private List<int> _gone = new List<int>();
        private StockView _stock;
        private TerminalModel _terminal;
        private UpgradeParts _parts;
        private ScoreBoard _score;
        private InvoiceModel _invoices;
        private SawdustView _sawdust;
        private BreakView _breaks;
        private MachineView _machines;
        private MirrorView _mirror;
        private ForkliftView _forklift;
        private BusView _bus;

        private void Start()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects()) if (root.name.StartsWith("Layout")) _layout = root.transform;
            var sample = _layout != null ? _layout.GetComponentInChildren<MeshRenderer>() : null;
            if (_layout == null || sample == null)
            {
                Debug.LogError("맵의 물건(Layout)을 찾지 못했습니다. 메뉴 Hamster > 씬 만들기로 씬을 다시 만드세요.", this);
                enabled = false;
                return;
            }
            _models = new GoodsModel(sample.sharedMaterial);
            var stations = new StationModel(_layout, _models);   // 새 배치(P-228). 씬에 남은 예전 것은 지운다
            _stock = new StockView(stations, _models, Session.Tuning);
            _terminal = new TerminalModel(stations, _models);
            _parts = new UpgradeParts(stations, _terminal, _models);
            _score = new ScoreBoard(transform, _models);
            _invoices = new InvoiceModel(_models);
            _sawdust = new SawdustView(_layout, sample.sharedMaterial);
            _breaks = new BreakView(transform, _models);
            _machines = new MachineView(stations, _layout);
            var look = FindFirstObjectByType<GameLook>();
            _outline = OutlineShell.Paint(look != null ? look.ScreenMaterial : null, sample.sharedMaterial);
            _cartons = new CartonModel(_models);
            _things = new GameObject("Things").transform;
            _things.SetParent(transform, false);
            _workers = new WorkersView(transform, _models);
            _ghost = new StackGhost(transform, _models);
            _rest = new RestView(transform, _layout, _models);
            _lockers = new LockerView(_layout, _models);
            _barn = new BarnView(_layout, _models);
            _rail = new RailView(transform, stations.Scanner, _models);
            _boss = new BossView(transform, _models);
            _cafe = new CafeView(transform, _layout, _models);
            new LockerRoomModel(_layout, _models);
            _mirror = new MirrorView(_layout, _models);
            _forklift = new ForkliftView(transform, gameObject.scene, _models);
            _bus = new BusView(gameObject.scene);
            for (int lane = 0; lane < WorkMap.Lanes; lane++)
            {
                _serials[lane] = -1;
                var root = _layout.Find("Truck " + (lane + 1));
                if (root == null) continue;
                _trucks[lane] = new TruckModel(root, _models, lane);
            }
            var pictures = _layout.Find("Truck goal pictures (Temp)");
            if (pictures != null) foreach (Transform picture in pictures) _pictures.Add(picture);
            _unlit = _models.Paint(new Color32(74, 80, 86, 255));
            _bell = _layout.Find("Bell (Temp)");
            if (_bell != null) _bellRest = _bell.localRotation;
        }

        public ForkliftView Forklift => _forklift;
        public BusView Bus => _bus;
        public UpgradeParts Parts => _parts;
        public WorkersView Helpers => _workers;
        public PawView Paw => _paw;
        public GoodsModel Models => _models;   // PlayersView가 같은 재질로 햄스터를 그린다

        private void OnDestroy()
        {
            if (_outline != null) Destroy(_outline);
            if (_mirror != null) _mirror.Dispose();
            _rest?.Dispose();
            _cafe?.Dispose();
            _forklift?.Dispose();
            foreach (var truck in _trucks) truck?.Dispose();
            _sawdust?.Dispose();
            _terminal?.Dispose();
            _invoices?.Dispose();
            foreach (var view in _views.Values) view.Feed?.Release();
            if (_models != null) _models.Dispose();
        }

        // 카메라가 움직인 뒤에 그린다(손에 든 것이 카메라를 따라간다).
        private void LateUpdate()
        {
            var sim = Session != null ? Session.Shown : null;   // 시작 화면에서는 AI만 일하는 배경 판이다
            if (sim == null) return;
            _forklift.Draw(Session, sim);   // 타고 있으면 카메라를 옮기므로 맨 먼저 그린다
            _bus.Draw(Session, sim);
            if (Session.Player != null && Session.Player.CameraPivot != null) HamsterModel.Eye = Session.Player.CameraPivot.position;
            var me = Session.Local;
            if (me != null && _pawFur != me.Style.Fur)   // 내 앞발은 내 털색이다
            {
                if (_paw != null) _paw.Remove();
                _pawFur = me.Style.Fur;
                _paw = new PawView(transform, _models, me.Style);
            }
            foreach (var e in Session.FrameEvents)
            {
                if (e.Type == SimEventType.ShiftEnded) _bellTime = 3f;   // 못 채웠으면 느리고 작게 흔들린다
                else if (e.Type == SimEventType.CrowbarSwung) _swings[e.PlayerId] = Time.time;
                else if (e.Type == SimEventType.Slapped && e.PlayerId == Session.LocalPlayerId && _paw != null) _paw.Swing(e.Amount);
            }
            DrawTrucks(sim);
            DrawPictures(sim);
            DrawBell();
            _workers.Draw(Session, sim);
            _rest.Draw(Session, sim);
            _lockers.Draw(sim);
            _barn.Draw(Session, sim);
            _rail.Draw(Session, sim);
            _stock.Draw(sim, Session.Player != null ? Session.Player.transform.position : Vector3.zero);
            _breaks.Draw(Session);
            _machines.Draw(Session);
            _terminal.Draw(sim);
            _parts.Draw(sim);
            _score.Draw(sim);
            _boss.Draw(Session, sim);
            _cafe.Draw(Session, sim);
            _sawdust.Draw(sim);
            DrawThings(sim);
            _ghost.Draw(Session, sim);
            _mirror.Draw(Session);
            if (_paw != null) _paw.Draw(Session.Player != null && !Session.Player.Riding && !Session.Player.Driving ? Session.Player.CameraPivot : null, me);
        }

        // ---------- 트럭 ----------

        private void DrawTrucks(GameSim sim)
        {
            for (int lane = 0; lane < WorkMap.Lanes; lane++)
            {
                var model = _trucks[lane];
                if (model == null) continue;
                var body = model.Root;
                var truck = sim.Trucks.At(lane);
                bool show = truck != null;
                bool replaced = show && truck.Serial != _serials[lane];
                if (truck != null)
                {
                    if (replaced)
                    {
                        // 앞 트럭이 떠난 자리면 멀리서 들어오고, 근무를 준비할 때는 이미 서 있다.
                        _drive[lane] = _serials[lane] >= 0 && sim.State.Shift.Phase == ShiftPhase.Working ? 16f : 0f;
                        _speed[lane] = 0f;
                        _serials[lane] = truck.Serial;
                        model.Pile.Build(truck.Serial, _cartons);   // 트럭마다 다르게 쌓여 온다
                    }
                    if (truck.Stage == TruckStage.Left)
                    {
                        _speed[lane] = Mathf.Min(14f, _speed[lane] + Time.deltaTime * 6f);
                        _drive[lane] += _speed[lane] * Time.deltaTime;
                        show = _drive[lane] < _rideMost;   // 주차장에 닿기 전에 사라진다
                    }
                    else _drive[lane] = Mathf.Max(0f, _drive[lane] - Time.deltaTime * Mathf.Clamp(_drive[lane] * 3f, 0.8f, 14f));
                }
                else _serials[lane] = -1;
                if (body.gameObject.activeSelf != show) body.gameObject.SetActive(show);
                bool soon = Soon(sim, truck);
                model.Move(_drive[lane], soon ? Shiver(lane) : Vector3.zero, replaced);
                model.Blink(soon);
                Ride(lane);
                if (!show) continue;
                bool parked = _drive[lane] < 0.05f, open = sim.Trucks.CanTouch(truck.Serial);
                model.AnimateDock(sim, truck, Session.Alpha, replaced);
                if (!parked || !open) ClearWay(lane, parked);
            }
        }

        private static bool Soon(GameSim sim, SimTruck truck) => truck != null && sim.State.Shift.Phase == ShiftPhase.Working && sim.Trucks.Soon(truck);

        // 곧 떠나는 트럭의 떨림(P-262). 짐칸의 상자도 같은 값만큼 움직인다.
        private static Vector3 Shiver(int lane) => new Vector3(Mathf.Sin(Time.time * 67f + lane * 2f) * 0.012f, 0f, Mathf.Sin(Time.time * 53f + lane) * 0.008f);

        // 내가 짐칸에 탄 채 트럭이 떠났다(P-262). 트럭과 함께 달리다 트럭이 사라지면 그 자리에 머문다. 화면은 WorkHud가 어둡게 한다.
        private void Ride(int lane)
        {
            var me = Session.Local;
            var player = Session.Player;
            if (player == null || me == null || me.Cargo < 0)
            {
                _riding = false;
                return;
            }
            if (me.Cargo != lane) return;
            if (!_riding)
            {
                var p = player.transform.position;
                float x = WorkMap.LaneX(lane), half = WorkMap.BedHalf - WorkMap.BodyRadius;
                _rideSpot = new Vector3(Mathf.Clamp(p.x, x - half, x + half), WorkMap.BedFloor, Mathf.Clamp(p.z, WorkMap.TruckBack + 0.45f, WorkMap.BedEnd));
                _rideYaw = player.YawDeg;
                _rideFar = 0f;
            }
            _rideFar = Mathf.Max(_rideFar, Mathf.Min(_drive[lane], _rideMost));   // 다음 트럭이 들어와도 되돌아가지 않는다
            player.Sit(_rideSpot + Vector3.forward * _rideFar, _rideYaw, !_riding);
            _riding = true;
            if (me.CargoTime > 0.3f && Mathf.Repeat(me.CargoTime, 0.9f) < 0.1f) player.Shake(0.12f);   // 덜컹거린다
        }

        // 트럭이 들어올 자리에 있으면 센터 안쪽으로 밀려난다(SYS-09 §7). 문이 닫히는 짐칸 안에 있으면 그대로 두어 실려 가게 하고, 문 밑에 있으면 밀어낸다(P-262).
        private void ClearWay(int lane, bool parked)
        {
            var player = Session.Player;
            if (player == null || Session.Mode != SessionMode.Playing) return;
            var p = player.transform.position;
            if (p.z < 14.9f || p.z > 26f || Mathf.Abs(p.x - WorkMap.LaneX(lane)) > 1.4f || (Session.Local != null && Session.Local.Cargo >= 0)) return;
            var truck = Session.Sim.Trucks.At(lane);
            if (parked && truck != null && truck.Stage != TruckStage.Left && WorkMap.Inside(lane, p)) return;
            player.Teleport(WorkMap.TruckStand(lane), player.YawDeg);
        }

        // ---------- 벽의 그림과 종 ----------

        private void DrawPictures(GameSim sim)
        {
            int goal = sim.State.Shift.Goal, lit = Mathf.Min(goal, sim.State.Shift.Sent);
            if (goal == _picturesGoal && lit == _picturesLit) return;
            _picturesGoal = goal;
            MorePictures(goal);
            _picturesLit = lit;
            var on = _models.Paint(new Color32(255, 206, 74, 255));
            for (int i = 0; i < _pictures.Count; i++)
            {
                _pictures[i].gameObject.SetActive(i < goal);
                foreach (var part in _pictures[i].GetComponentsInChildren<MeshRenderer>(true))
                    if (part.name != "Frame") part.sharedMaterial = i < lit ? on : _unlit;
            }
        }

        // 맵에는 그림이 7칸 있다. 보낼 트럭이 더 많으면 그 위로 줄을 늘린다(P-227).
        private void MorePictures(int goal)
        {
            const int row = 7, most = 21;
            if (_pictures.Count < row || goal > most) return;   // 시작 화면의 판은 목표가 아주 커서 7칸만 쓴다
            while (_pictures.Count < goal)
            {
                var below = _pictures[_pictures.Count - row];
                var next = Instantiate(below.gameObject, below.parent).transform;
                next.name = "Picture " + (_pictures.Count + 1);
                next.localPosition = below.localPosition + Vector3.up * 0.8f;
                _pictures.Add(next);
            }
        }

        private bool Met => Session.Shown == null || Session.Shown.State.Shift.Met;

        private void DrawBell()
        {
            if (_bell == null || _bellTime <= 0f) return;
            _bellTime -= Time.deltaTime;
            float swing = _bellTime > 0f ? Mathf.Sin(_bellTime * (Met ? 38f : 7f)) * (Met ? 14f : 6f) * Mathf.Clamp01(_bellTime) : 0f;
            _bell.localRotation = _bellRest * Quaternion.Euler(0f, 0f, swing);
        }

        // ---------- 물건 ----------

        private void DrawThings(GameSim sim)
        {
            foreach (var view in _views.Values) view.Seen = false;
            _mirror.Clear();
            foreach (var thing in sim.State.Things)
            {
                if (thing.Place == ThingPlace.Pocket) continue;   // 주머니에 든 것은 WorkHud가 그린다
                if (thing.Place == ThingPlace.Locker && !sim.Lockers.IsOpen(thing.Slot) && !sim.Workers.Checking(thing.Slot)) continue;   // 닫힌 사물함 안
                if (thing.Place == ThingPlace.Barn && !sim.State.BarnOpen) continue;   // 닫힌 창고 안
                int number = thing.Type == ThingType.Carton ? thing.Count : thing.Type == ThingType.Invoice ? thing.Number : thing.Order >= 0 ? thing.Number : 0;
                int flags = (thing.Foreign ? 1 : 0) + (thing.Wrapped ? 2 : 0) + (thing.NoPicture ? 4 : 0) + (thing.Order >= 0 ? 8 : 0) + (thing.Checked ? 16 : 0) + (thing.Loose ? 32 : 0) + (int)thing.Meal * 64;
                int signature = (int)thing.Type * 1000000 + (thing.Type == ThingType.Loot ? (int)thing.Loot : (int)thing.Kind) * 10000 + number * 100 + flags;
                if (thing.IsSojuBottle) signature += 10000;
                else if (thing.IsCoffeeCan) signature += 20000;
                if (!_views.TryGetValue(thing.Id, out var view))
                {
                    view = new ThingView();
                    _views[thing.Id] = view;
                }
                view.Seen = true;
                if (view.Root == null || view.Signature != signature) Rebuild(view, thing, number, signature);
                Place(sim, view, thing);
            }
            _gone.Clear();
            foreach (var pair in _views) if (!pair.Value.Seen) _gone.Add(pair.Key);
            foreach (int id in _gone)
            {
                _views[id].Feed?.Release();
                if (_views[id].Root != null) Destroy(_views[id].Root.gameObject);
                _views.Remove(id);
            }
        }

        private void Rebuild(ThingView view, SimThing thing, int number, int signature)
        {
            var root = new GameObject(thing.Type + " " + thing.Id).transform;
            root.SetParent(_things, false);
            if (view.Root != null)
            {
                view.Feed?.Release();
                view.Feed = null;
                root.SetPositionAndRotation(view.Root.position, view.Root.rotation);
                Destroy(view.Root.gameObject);
            }
            view.Root = root;
            view.Signature = signature;
            if (thing.Type == ThingType.Goods)
            {
                root.localScale = Vector3.one * GoodsModel.WorkScale;
                _models.Build(thing.Kind, root);
                if (thing.Checked) Tag(root, thing.Kind);
            }
            else if (thing.Type == ThingType.Carton && thing.Loose) StockView.Loose(root, _models, thing.Count);
            else if (thing.Type == ThingType.Carton) StockView.Bundle(root, _models, 1f, thing.Count);
            else if (thing.Type == ThingType.PaperPack) StockView.Pack(root, _models, 1f);
            else if (thing.Type == ThingType.Wrap) StationModel.WrapRoll(root, _models, 0.5f, 0.24f);
            else if (thing.Type == ThingType.Tray) TrayModel.Build(root, _models, thing.Meal);
            else if (thing.IsSojuBottle) view.SetBottleCap(_models.Soju(root), thing.EmptyDrink);
            else if (thing.IsCoffeeCan) _models.CoffeeCan(root);
            else if (thing.Type == ThingType.Can) _models.BeerCan(root);
            else if (thing.Type == ThingType.Crowbar)
            {
                LootModel.Crowbar(root, _models);
                view.Outline = new OutlineShell(root, _outline);
            }
            else if (thing.Type == ThingType.Sack)
            {
                SackModel.Build(root, _models, thing.Size);
                view.Outline = new OutlineShell(root, _outline);
            }
            else if (thing.Type == ThingType.Loot) LootModel.Build(thing.Loot, root, _models);
            else if (thing.Type == ThingType.Invoice) _invoices.Attach(root, thing.Kind, number, !thing.NoPicture);
            else BoxModel(root, thing, number);
        }

        // 검수를 마친 표시: 초록 동그라미 딱지. 포장할 수 있는 물건인지 보인다.
        private void Tag(Transform root, GoodsKind kind)
        {
            // 각 모델의 가운데 단면에 딱지를 맞춘다. 납작한 치즈는 윗면에도 붙인다.
            var (front, back, scale) = kind switch
            {
                GoodsKind.Carrot => (0.061f, 0.044f, 0.46f),
                GoodsKind.Cheese => (0.062f, 0.053f, 0.38f),
                GoodsKind.Acorn => (0.078f, 0.078f, 0.52f),
                GoodsKind.Grape => (0.059f, 0.067f, 0.52f),
                GoodsKind.Milk => (0.081f, 0.081f, 0.65f),
                GoodsKind.WaterBottle => (0.07f, 0.07f, 0.58f),
                _ => (0.083f, 0.086f, 0.8f)
            };
            var green = _models.Paint(new Color32(64, 176, 92, 255));
            var white = _models.Paint(new Color32(250, 250, 244, 255));
            for (int i = 0; i < 2; i++)
            {
                var tag = new GameObject("Checked").transform;
                tag.SetParent(root, false);
                tag.localScale = Vector3.one * scale;
                tag.localRotation = kind == GoodsKind.Cheese && i == 1
                    ? Quaternion.Euler(90f, 0f, 0f)
                    : Quaternion.Euler(0f, i * 180f, 0f);
                tag.localPosition = tag.localRotation * Vector3.back * ((i == 0 ? front : back) + 0.006f * scale);
                if (kind == GoodsKind.Cheese && i == 1) tag.localPosition += Vector3.back * 0.025f;
                GoodsModel.Part(tag, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.17f, 0.012f, 0.17f), new Vector3(90f, 0f, 0f), green);
                GoodsModel.Part(tag, PrimitiveType.Cube, new Vector3(-0.03f, -0.01f, -0.016f), new Vector3(0.022f, 0.05f, 0.01f), new Vector3(0f, 0f, 45f), white);
                GoodsModel.Part(tag, PrimitiveType.Cube, new Vector3(0.018f, 0.008f, -0.016f), new Vector3(0.022f, 0.1f, 0.01f), new Vector3(0f, 0f, -40f), white);
            }
        }

        // 송장을 붙이기 전에는 열려 있어 든 것이 보이고, 붙이면 닫힌다.
        private void BoxModel(Transform root, SimThing thing, int number)
        {
            var kind = thing.Kind;
            bool foreign = thing.Foreign;
            if (!foreign && thing.Order < 0)
            {
                StockView.OpenBox(root, _models);
                StockView.FillBox(root, _models, kind);
                if (thing.Wrapped) StockView.Stuffing(root, _models, 0.14f);
            }
            else _cartons.Build(root, Vector3.zero, Vector3.one * WorkMap.BoxSize, 0f, foreign ? CartonModel.Foreign : 0);
            if (foreign) _cartons.Straps(root, WorkMap.BoxSize);
            // 짐칸에 놓인 상자만 플레이어를 막는다. 바닥의 상자는 밀린다.
            var solid = root.gameObject.AddComponent<BoxCollider>();
            solid.size = Vector3.one * (WorkMap.BoxSize - 0.02f);
            solid.enabled = false;
            if (number <= 0) return;
            // 송장: 위와 네 옆면에 트럭 번호를 크게 보인다(SYS-09 23번).
            const float skin = WorkMap.BoxHalf + .004f;
            _invoices.Sticker(root, kind, number, Vector3.up * skin, Quaternion.Euler(90, 0, 180));
            for (int i = 0; i < 4; i++)
            {
                var rotation = Quaternion.Euler(0, i * 90, 0);
                _invoices.Sticker(root, kind, number, rotation * Vector3.back * skin, rotation);
            }
        }

        private void PlaceInvoice(GameSim sim, ThingView view, SimThing paper)
        {
            var root = _terminal.Root;
            var lip = root.TransformPoint(InvoiceMouth.Origin);
            view.Root.SetPositionAndRotation(lip, root.rotation);
            view.Fresh = false;
            view.Feed ??= new InvoiceFeed(view.Root.GetComponent<MeshFilter>());
            int layer = 0;
            foreach (var other in sim.State.Things)
            {
                if (other == paper) break;
                if (other.Place == ThingPlace.Printer) layer++;
            }
            bool feeding = paper.Place == ThingPlace.Printing;
            // 다음 장이 밀려 나올 때 앞에 있던 종이를 천천히 옆으로 밀어낸다.
            int behind = feeding ? 0 : sim.Printer.HangingCount - 1 - layer;
            float push = feeding ? 0f : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.04f, .68f, sim.Printer.Progress));
            float fan = (layer % 2 == 0 ? -1 : 1) * .39f * Mathf.Lerp((behind + 1) / 2, (behind + 2) / 2, push);
            view.Feed.Draw(feeding ? sim.Printer.Progress : 1f, fan, behind + push);
        }

        private float DriveOf(GameSim sim, int serial)
        {
            var truck = sim.Trucks.Get(serial);
            return truck != null ? _drive[truck.Lane] : 0f;
        }

        // 내 몸과 겹친 상자는 비켜날 때까지 막지 않는다. 몸이 튕겨 나가지 않게 한다.
        private bool ClearOfMe(SimThing box) => Session.Player == null || ThingSystem.Flat(box.Position, Session.Player.transform.position) > 0.66f || Mathf.Abs(box.Position.y - Session.Player.transform.position.y - 0.5f) > 0.9f;

        private void Place(GameSim sim, ThingView view, SimThing thing)
        {
            if (thing.Place == ThingPlace.Printer || thing.Place == ThingPlace.Printing)
            {
                PlaceInvoice(sim, view, thing);
                return;
            }
            if (view.Feed != null)
            {
                view.Feed.Release();
                view.Feed = null;
            }
            if (thing.IsSojuBottle)
            {
                float progress = 0f;
                if (thing.Place == ThingPlace.Held && thing.Holder >= 0 && thing.Holder < sim.State.Players.Count)
                {
                    float left = sim.State.Players[thing.Holder].Drinking;
                    if (left > 0f) progress = 1f - left / sim.Tuning.DrinkSeconds;
                }
                view.AnimateCap(progress, thing.EmptyDrink);
            }
            Vector3 to;
            Quaternion turn;
            bool paper = thing.Type == ThingType.Invoice;
            float rim = view.Outline != null ? view.Outline.Fit(HamsterModel.Eye) : 0f;
            if (thing.Type == ThingType.Box && view.Root.TryGetComponent<BoxCollider>(out var solid)) solid.enabled = thing.Place == ThingPlace.Truck && ClearOfMe(thing);
            var lying = Quaternion.Euler(90f, thing.YawDeg, 0f);
            if (thing.Place == ThingPlace.Held)
            {
                InHand(sim, thing, out to, out turn);
                if (thing.Holder == Session.LocalPlayerId)
                {
                    view.Root.SetPositionAndRotation(to, turn);
                    view.Fresh = false;
                    if (Session.Local != null && Session.Player != null)
                    {
                        BodyHand(Session.Local, thing, Session.Player.transform.position, Session.Player.YawDeg, out to, out turn);
                        _mirror.Hold(view.Root, to, turn);
                    }
                    return;
                }
            }
            else if (thing.Place == ThingPlace.Rail)
            {
                float progress = thing.Checked ? 1f - Mathf.Clamp01(thing.Timer / sim.Upgrades.InspectSeconds) : 0.07f * (1f - Mathf.Clamp01(thing.Timer / sim.Tuning.RejectSeconds));
                to = WorkMap.RailPoint(progress) + Vector3.down * (paper ? 0.33f : thing.Type == ThingType.Box ? 0f : 0.14f);
                turn = paper ? lying : Quaternion.Euler(0f, thing.YawDeg, 0f);
                if (thing.Type == ThingType.Goods) turn = GoodsModel.Rest(thing.Kind, thing.YawDeg, ref to, GoodsModel.WorkScale);
            }
            else
            {
                to = ThingSystem.Where(thing);
                float drive = TruckSystem.InBed(thing) ? DriveOf(sim, thing.Truck) : 0f;
                to.z += drive;   // 들어오는 트럭에 실린 것은 트럭과 함께 움직인다
                if (drive > 0f) view.Fresh = true;
                if (thing.Place == ThingPlace.Truck)
                {
                    var truck = sim.Trucks.Get(thing.Truck);
                    if (Soon(sim, truck))
                    {
                        to += Shiver(truck.Lane);
                        view.Fresh = true;
                    }
                }
                bool moving = thing.Place == ThingPlace.Toss || thing.Place == ThingPlace.Fly;
                if (moving) view.Spin += Time.deltaTime * (thing.Place == ThingPlace.Fly ? Mathf.Min(720f, thing.Velocity.magnitude * 110f) : 330f);
                else view.Spin = 0f;
                if (paper) turn = lying;
                else if (moving && (thing.Duration < 0.3f || thing.Type == ThingType.Sack) && thing.Place == ThingPlace.Toss) turn = Quaternion.Euler(0f, thing.YawDeg, 0f);   // 내려놓기
                else if (moving) turn = Quaternion.Euler(view.Spin, thing.YawDeg, view.Spin * 0.35f);
                else if (thing.Type == ThingType.Loot && thing.Place == ThingPlace.Floor)
                {
                    turn = LootModel.Lie(thing.Loot, thing.YawDeg, out float height);
                    to.y += height - ThingSystem.LootHalf;
                }
                else if (thing.Type == ThingType.Goods)
                {
                    turn = thing.Place == ThingPlace.Pile
                        ? _sawdust.Rest(thing, ref to)
                        : GoodsModel.Rest(thing.Kind, thing.YawDeg, ref to, GoodsModel.WorkScale);
                }
                else turn = Quaternion.Euler(0f, thing.YawDeg, 0f);
                // 맥주 캔은 판의 공통 높이보다 짧다. 빈 캔도 멈추면 바닥에 맞춘다.
                if (!moving && thing.Type == ThingType.Can && (thing.Drink == DrinkKind.Beer || thing.Drink == DrinkKind.Empty))
                    to.y += GoodsModel.BeerHalf - WorkMap.CanHalf;
                if (thing.Type == ThingType.Crowbar) to.y += rim;   // 테두리가 바닥에 묻히지 않게 그만큼 띄운다
            }
            if (view.Fresh || (view.Root.position - to).sqrMagnitude > 25f) view.Root.SetPositionAndRotation(to, turn);
            else
            {
                float pull = 1f - Mathf.Exp(-Time.deltaTime * 22f);
                view.Root.SetPositionAndRotation(Vector3.Lerp(view.Root.position, to, pull), Quaternion.Slerp(view.Root.rotation, turn, pull));
            }
            view.Fresh = false;
        }

        // 빠루를 휘두르는 정도. 0에서 1로 갔다 돌아온다.
        private float SwingOf(int player)
        {
            if (!_swings.TryGetValue(player, out float at)) return 0f;
            float k = (Time.time - at) / 0.42f;
            if (k < 0f || k >= 1f) return 0f;
            return k < 0.35f ? Mathf.SmoothStep(0f, 1f, k / 0.35f) : 1f - Mathf.SmoothStep(0f, 1f, (k - 0.35f) / 0.65f);
        }

        // 빠루: 오른쪽에 세워 들고, 휘두르면 왼쪽 아래로 내려친다. 사물함을 딸 때는 앞으로 찔러 비튼다.
        private void CrowbarInHand(GameSim sim, Transform eye, out Vector3 to, out Quaternion turn)
        {
            float swing = SwingOf(Session.LocalPlayerId);
            var me = Session.Local;
            float pry = me != null && me.PryHold > 0f ? Mathf.Clamp01(me.PryHold / 0.2f) : 0f;
            var offset = Vector3.Lerp(new Vector3(0.3f, -0.22f, 0.56f), new Vector3(-0.2f, -0.16f, 0.72f), swing);
            var hold = Quaternion.Slerp(Quaternion.Euler(-62f, -8f, 0f), Quaternion.Euler(18f, -48f, 40f), swing);
            if (pry > 0f)
            {
                float jerk = Mathf.Sin(Time.time * 19f);
                offset = Vector3.Lerp(offset, new Vector3(0.12f + jerk * 0.02f, -0.12f, 0.62f), pry);
                hold = Quaternion.Slerp(hold, Quaternion.Euler(-4f, -18f + jerk * 9f, 70f), pry);
            }
            to = eye.position + eye.rotation * offset;
            turn = eye.rotation * hold;
        }

        // 여러 장 든 송장은 부채처럼 겹쳐 보인다(P-231).
        private static int Behind(SimPlayer p, SimThing thing) => thing.Id == p.Held ? 0 : Mathf.Max(0, p.Papers.Count - p.Papers.IndexOf(thing.Id));

        // 함께 든 물건과 상자는 앞을 가리지 않게 옆과 아래에 보인다(P-269).
        private static readonly Vector3[] _goodsPile = { new Vector3(-0.32f, 0f, 0f), new Vector3(-0.16f, -0.06f, 0.22f), new Vector3(-0.16f, -0.16f, -0.06f) };
        private static readonly Vector3[] _boxPile = { new Vector3(-0.85f, -0.12f, 0.1f), new Vector3(0.85f, -0.12f, 0.1f), new Vector3(0f, -0.2f, 0.75f) };

        private static void Fan(SimPlayer p, SimThing paper, ref Vector3 offset, ref Quaternion turn)
        {
            int behind = paper.Id == p.Held ? 0 : p.Papers.Count - p.Papers.IndexOf(paper.Id);
            if (behind <= 0 || behind > p.Papers.Count) return;
            offset += new Vector3(0.045f, 0.022f, 0.006f) * behind;
            turn *= Quaternion.Euler(0f, 0f, -7f * behind);
        }

        // 자루는 클수록 화면을 많이 가린다. 아래에서부터 10%에서 80%까지다(SYS-16 §6).
        private static void SackInHand(SimThing sack, Transform eye, out Vector3 to, out Quaternion turn)
        {
            var lens = eye.GetComponent<Camera>();
            float fov = lens != null ? lens.fieldOfView : 60f, far = 0.45f + SackModel.Width(sack.Size) * 0.5f;
            float top = far * Mathf.Tan(((0.1f + 0.7f * HomeSystem.Fullness(sack.Size)) * fov - fov * 0.5f) * Mathf.Deg2Rad);
            turn = eye.rotation;
            to = eye.position + turn * new Vector3(0f, top - sack.Size * 0.5f, far);
        }

        private void InHand(GameSim sim, SimThing thing, out Vector3 to, out Quaternion turn)
        {
            if (thing.Holder == Session.LocalPlayerId && Session.Player != null && Session.Player.CameraPivot != null)
            {
                var eye = Session.Player.CameraPivot;
                if (thing.Type == ThingType.Crowbar)
                {
                    CrowbarInHand(sim, eye, out to, out turn);
                    return;
                }
                if (thing.Type == ThingType.Sack)
                {
                    SackInHand(thing, eye, out to, out turn);
                    return;
                }
                // 상자와 박스 묶음은 화면 아래쪽을 가린다(DATA-04).
                var offset = thing.Type == ThingType.Box ? new Vector3(0f, -0.62f, 0.85f) : thing.Type == ThingType.Carton ? new Vector3(0f, -0.42f, 0.8f) : thing.Type == ThingType.Invoice ? new Vector3(0.128f, -0.138f, 0.525f) : thing.Type == ThingType.Can ? new Vector3(0.2f, -0.24f, 0.5f) : thing.Type == ThingType.Tray ? new Vector3(0f, -0.3f, 0.58f) : new Vector3(0.16f, -0.32f, 0.72f);
                // 음료 라벨이 시야 안에 들어오도록 조금 높이 든다.
                if (thing.Type == ThingType.Can) offset.y += 0.06f;
                if (thing.Type == ThingType.Goods)
                {
                    // 비탈 바로 앞에서 집었을 때 물건을 톱밥 안으로 밀어 넣지 않도록 몸 쪽으로 당긴다.
                    var at = eye.TransformPoint(offset);
                    float surface = SawdustLayout.Height(at.x, at.z);
                    if (surface > 0f)
                    {
                        float lift = surface + GoodsModel.HalfHeight(thing.Kind) * GoodsModel.WorkScale - at.y;
                        offset = Vector3.Lerp(offset, new Vector3(0.19f, -0.205f, 0.43f), Mathf.SmoothStep(0f, 1f, lift / 0.28f));
                    }
                }
                if (HandSystem.Stacks(thing) && Session.Local != null)
                {
                    int behind = Behind(Session.Local, thing);
                    if (behind > 0) offset += (thing.Type == ThingType.Box ? _boxPile : _goodsPile)[Mathf.Min(behind, 3) - 1];
                }
                turn = thing.Type == ThingType.Loot ? eye.rotation * Quaternion.Euler(-12f, 180f, 0f) : eye.rotation;   // 앞면이 나를 본다
                if (thing.Type == ThingType.Invoice && Session.Local != null)
                {
                    turn *= Quaternion.Euler(8f, 9f, -4f);
                    Fan(Session.Local, thing, ref offset, ref turn);
                }
                float pull = Mathf.Max(0f, Session.ThrowCharge);
                if (pull > 0f)
                {
                    // 힘을 모으면 뒤로 당기고, 다 모이면 떨린다.
                    offset += new Vector3(0.06f, 0.05f, -0.22f) * pull;
                    if (pull >= 1f) offset += new Vector3(Mathf.Sin(Time.time * 67f), Mathf.Sin(Time.time * 53f), 0f) * 0.006f;
                    turn *= Quaternion.Euler(-14f * pull, 0f, 0f);
                }
                var me = Session.Local;
                if (me != null && me.Drinking > 0f)
                {
                    float progress = 1f - me.Drinking / sim.Tuning.DrinkSeconds;
                    float up = Mathf.SmoothStep(0f, 1f, thing.IsSojuBottle ? (progress - 0.25f) * 3.5f : progress * 3f);
                    if (thing.IsSojuBottle)
                        turn *= Quaternion.Euler(0f, -16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress / 0.22f)), 0f);
                    float reach = thing.IsSojuBottle ? 0.40f : 0.30f;
                    offset = Vector3.Lerp(offset, new Vector3(0.02f, -0.13f, reach), up);
                    turn *= Quaternion.Euler(-75f * up, 0f, 0f);
                }
                if (me != null && me.Eating > 0f)   // 얼굴을 묻고 우걱우걱 먹는다
                {
                    float bite = Mathf.Abs(Mathf.Sin(Time.time * 7f));
                    offset += new Vector3(0f, 0.05f + bite * 0.05f, -0.1f - bite * 0.03f);
                    turn *= Quaternion.Euler(-10f - bite * 8f, 0f, 0f);
                }
                // 오른손에 든 음료의 앞면을 시야 쪽으로 돌린다.
                if (thing.Type == ThingType.Can)
                    turn *= Quaternion.Euler(0f, Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg, 0f);
                to = eye.position + eye.rotation * offset;
                return;
            }
            int worker = thing.Holder - WorkerSystem.HolderBase;
            if (_workers.Has(worker))
            {
                _workers.Hand(worker, thing.Type, out to, out turn);
                if (thing.Type == ThingType.Invoice) turn *= Quaternion.Euler(0f, 180f, 0f);   // 앞에서 보이게 든다
                return;
            }
            if (thing.Holder < 0 || thing.Holder >= sim.State.Players.Count)
            {
                to = thing.Position;
                turn = Quaternion.identity;
                return;
            }
            var p = sim.State.Players[thing.Holder];
            BodyHand(p, thing, p.Position, p.YawDeg, out to, out turn);
        }

        // 몸이 앞발로 든 자리. 다른 사람과, 거울에 비친 나에게 쓴다. feet, yaw: 몸의 자리와 바라보는 각도
        private void BodyHand(SimPlayer p, SimThing thing, Vector3 feet, float yaw, out Vector3 to, out Quaternion turn)
        {
            turn = Quaternion.Euler(0f, yaw, 0f);
            if (HandSystem.Stacks(thing)) feet += Vector3.up * (Behind(p, thing) * (thing.Type == ThingType.Box ? 0.55f : 0.34f));   // 함께 든 것은 위로 쌓인다
            if (thing.Type == ThingType.Crowbar)
            {
                float swing = p.PryHold > 0f ? 0.7f : SwingOf(p.Id);
                to = feet + turn * Vector3.Lerp(new Vector3(0.3f, 0.6f, 0.3f), new Vector3(-0.05f, 0.5f, 0.62f), swing);
                turn *= Quaternion.Slerp(Quaternion.Euler(-72f, 0f, 0f), Quaternion.Euler(12f, -40f, 0f), swing);
                return;
            }
            if (thing.Type == ThingType.Sack)
            {
                to = feet + turn * new Vector3(0f, 0.22f + thing.Size * 0.5f, 0.32f + SackModel.Width(thing.Size) * 0.5f);
                return;
            }
            var hand = new Vector3(0f, 0.5f, thing.Type == ThingType.Box ? 0.7f : 0.5f);
            if (thing.Type == ThingType.Invoice) Fan(p, thing, ref hand, ref turn);
            to = feet + Quaternion.Euler(0f, yaw, 0f) * hand;
            if (p.Drinking <= 0f) return;
            float lift = thing.IsSojuBottle ? Mathf.SmoothStep(0f, 1f, (0.75f - p.Drinking / Session.Tuning.DrinkSeconds) * 3.5f) : 1f;
            to = Vector3.Lerp(to, feet + turn * new Vector3(0f, 0.68f, thing.IsSojuBottle ? 0.52f : 0.42f), lift);
            turn *= Quaternion.Euler(-80f * lift, 0f, 0f);
        }
    }
}
