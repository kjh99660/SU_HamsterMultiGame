using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    public enum PrinterPart { Typewriter, Printer, Cabinet }

    // 송장 인쇄기, 종이, 쓰레기통(SYS-09 8~10번, 69~75번, 85번. P-229~P-232, P-237).
    public sealed class PrinterSystem
    {
        public const int NameLimit = 12;     // 송장에 적는 이름의 글자 수

        private readonly GameSim _sim;

        public PrinterSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        public void Begin()
        {
            State.Sheets = SheetCapacity;
        }

        // ---------- 쉬는 시간의 설비 업그레이드 ----------

        public int Level(PrinterPart part) => part switch
        {
            PrinterPart.Typewriter => State.TypewriterLevel,
            PrinterPart.Printer => State.PrinterLevel,
            PrinterPart.Cabinet => State.CabinetLevel,
            _ => 0
        };

        public static int MaxLevel(PrinterPart part) => part switch
        {
            PrinterPart.Typewriter => 2,
            PrinterPart.Printer or PrinterPart.Cabinet => 3,
            _ => 0
        };

        public int Price(PrinterPart part)
        {
            int level = Level(part);
            if (level >= MaxLevel(part)) return 0;
            if (part == PrinterPart.Typewriter) return level == 0 ? 10 : 18;
            return (level + 1) * 5;
        }

        public int CapacityAt(int level) => Tuning.PrinterSheets + (level == 3 ? 7 : level * 2);
        public static float SecondsAt(int level) => 4f - level;
        public static int MouthAt(int level) => level == 3 ? 5 : level + 1;
        public int SheetCapacity => CapacityAt(State.CabinetLevel);
        public float PrintSeconds => SecondsAt(State.PrinterLevel);
        public int MouthCapacity => MouthAt(State.PrinterLevel);

        public bool CanUpgrade(SimPlayer p) =>
            State.Shift.Phase == ShiftPhase.Break && !State.Shift.Leaving && AtStation(p);

        public void Upgrade(SimPlayer p, PrinterPart part, int expectedLevel)
        {
            if (!CanUpgrade(p) || !p.Typing || Level(part) != expectedLevel) return;
            int cost = Price(part);
            if (cost <= 0 || State.TeamSeeds < cost) return;
            switch (part)
            {
                case PrinterPart.Typewriter: State.TypewriterLevel++; break;
                case PrinterPart.Printer: State.PrinterLevel++; break;
                case PrinterPart.Cabinet:
                    State.CabinetLevel++;
                    State.Sheets = SheetCapacity;
                    break;
                default: return;
            }
            State.TeamSeeds -= cost;
            State.Events.Add(new SimEvent
            {
                Type = SimEventType.PrinterUpgraded, PlayerId = p.Id, Id = (int)part,
                Amount = Level(part), To = WorkMap.PrinterFoot
            });
        }

        // ---------- 쓰는 사람 ----------

        public bool PlayerTyping
        {
            get
            {
                foreach (var p in State.Players) if (p.Typing) return true;
                return false;
            }
        }

        // 자판을 치고 있는 파랑 AI. 플레이어가 와도 비키지 않는다(P-237).
        public SimWorker Clerk
        {
            get
            {
                foreach (var w in State.Workers) if (w.Job == WorkerJob.Type && w.Stage == WorkerStage.AtSource) return w;
                return null;
            }
        }

        public void Open(SimPlayer p)
        {
            if (CanUpgrade(p))
            {
                p.Typing = true;
                return;
            }
            if (!CanType(p)) return;
            if (PlayerTyping || Clerk != null)
            {
                _sim.Fail(p.Id, Clerk != null ? FailReason.PrinterClerk : FailReason.PrinterFriend);
                return;
            }
            p.Typing = true;
        }

        private static bool AtStation(SimPlayer p)
        {
            if (p == null || !p.Present || SlapSystem.Helpless(p) || p.Drinking > 0f) return false;
            var front = WorkMap.PrinterStand;
            front.z = Mathf.Clamp(p.Position.z, WorkMap.Typewriter.center.z, WorkMap.Magazine.center.z);
            return ThingSystem.Flat(p.Position, front) < 3f;
        }

        // 빈손이거나 송장을 들고 입력할 수 있다(72번).
        private bool CanType(SimPlayer p)
        {
            if (State.Shift.Phase != ShiftPhase.Working || !AtStation(p)) return false;
            var held = _sim.Hands.Held(p);
            return held == null || held.Type == ThingType.Invoice;
        }

        public void Step()
        {
            var shift = State.Shift;
            foreach (var p in State.Players)
                if (p.Typing && !CanType(p) && !CanUpgrade(p)) p.Typing = false;
            if (shift.Phase == ShiftPhase.Working) shift.PrintTimer = Mathf.Max(0f, shift.PrintTimer - _sim.TickDt);
            if (Tuning.EndlessPaper && State.Sheets <= 0) State.Sheets = SheetCapacity;

            // 종을 쳐도 이미 뽑기 시작한 한 장은 마저 내보낸다(P-232).
            var paper = Printing;
            if (paper == null) return;
            paper.Time += _sim.TickDt;
            if (paper.Time + 0.00001f < paper.Duration) return;
            paper.Time = paper.Duration;
            if (HangingCount >= MouthCapacity) Fall(Hanging);
            paper.Place = ThingPlace.Printer;
        }

        // ---------- 뽑기 ----------

        // 친 그대로 인쇄한다. 오타나 빈칸이 있어도 나오고, 그런 송장은 상자에 붙지 않는다(69번).
        // number: 친 번호(0이면 빈칸), picture: 붙인 그림(-1이면 없음), name: 친 이름
        public void Print(SimPlayer p, int number, int picture, string name)
        {
            if (!p.Typing || !CanType(p) || Printing != null) return;
            if (State.Sheets <= 0)
            {
                Tell(SimEventType.PrinterEmpty, p.Id);
                _sim.Fail(p.Id, FailReason.PrinterEmpty);
                return;
            }
            if (picture < 0 || picture >= ThingSystem.GoodsKinds) picture = -1;
            name = (name ?? "").Trim();
            if (name.Length > NameLimit) name = name.Substring(0, NameLimit);
            var kind = (GoodsKind)Mathf.Max(0, picture);
            bool good = number >= 1 && number <= WorkMap.Lanes && picture >= 0 && name.Replace(" ", "") == GoodsRules.Name(kind);
            Issue(Mathf.Clamp(number, 0, 99), kind, picture < 0, name, good, p.Id);
        }

        private void Issue(int number, GoodsKind kind, bool blank, string name, bool good, int playerId)
        {
            State.Sheets--;
            State.Shift.PrintTimer = Tuning.PrintGap(State.Shift.Number, State.Shift.Crew);
            var paper = _sim.Things.Create(ThingType.Invoice, kind, ThingPlace.Printing, WorkMap.PrinterSlot);
            paper.Duration = PrintSeconds;
            paper.Number = number;
            paper.Text = name;
            paper.NoPicture = blank;
            paper.Good = good;
            paper.YawDeg = 90f;
            _sim.Emit(SimEventType.InvoicePrinted, playerId, paper);
        }

        // Things는 만든 순서다. 아직 나오는 한 장은 집거나 밀려나지 않는다.
        private SimThing FirstAt(ThingPlace place)
        {
            foreach (var thing in State.Things) if (thing.Place == place) return thing;
            return null;
        }

        public SimThing Printing => FirstAt(ThingPlace.Printing);
        public SimThing Hanging => FirstAt(ThingPlace.Printer);
        public float Progress
        {
            get
            {
                var paper = Printing;
                return paper == null ? 0f : Mathf.Clamp01(paper.Time / paper.Duration);
            }
        }

        public int HangingCount
        {
            get
            {
                int count = 0;
                foreach (var thing in State.Things) if (thing.Place == ThingPlace.Printer) count++;
                return count;
            }
        }

        // 인쇄기 앞바닥으로 떨어진다. 센터 밖에 버렸거나 벽에 낀 송장도 여기로 돌아온다(74번).
        public void Fall(SimThing paper)
        {
            var at = WorkMap.PaperFloor + new Vector3(_sim.Things.Range(-0.4f, 0.4f), 0f, _sim.Things.Range(-0.4f, 0.3f));
            paper.Place = ThingPlace.Floor;
            paper.YawDeg = _sim.Things.Range(360);
            _sim.Things.Toss(paper, at, 0.6f, 0.15f, ThingPlace.Floor);
        }

        // ---------- 파랑 AI ----------

        // 대신 뽑으러 가도 되는지: 한동안 아무도 뽑지 않았고, 종이가 있고, 아무도 쓰지 않고, 송장이 없는 주문이 있다(46번).
        public bool ClerkMayType => Tuning.ClerksType && State.Shift.PrintTimer <= 0f && State.Sheets > 0 && !PlayerTyping && Printing == null && Unpapered().Count > 0;

        private List<SimOrder> Unpapered()
        {
            var list = new List<SimOrder>();
            foreach (var order in State.Orders)
                if (order.Stage == OrderStage.Waiting && _sim.Orders.TruckNumber(order.Id) > 0 && !_sim.Orders.Papered(order)) list.Add(order);
            return list;
        }

        // 오타 없이 한 장 뽑는다. 85%는 먼저 온 트럭, 나머지는 다른 트럭의 것이다.
        public bool PrintByClerk()
        {
            var list = Unpapered();
            if (list.Count == 0 || State.Sheets <= 0 || Printing != null) return false;
            int first = int.MaxValue;
            foreach (var order in list) first = Mathf.Min(first, order.Truck);
            var others = new List<SimOrder>();
            foreach (var order in list) if (order.Truck != first) others.Add(order);
            var pick = others.Count > 0 && _sim.Things.Range(0f, 1f) >= Tuning.FirstTruckChance ? others[_sim.Things.Range(others.Count)] : null;
            if (pick == null)
                foreach (var order in list) if (order.Truck == first && (pick == null || order.Id < pick.Id)) pick = order;
            Issue(_sim.Orders.TruckNumber(pick.Id), pick.Kind, false, GoodsRules.Name(pick.Kind), true, -1);
            return true;
        }

        // ---------- 종이와 쓰레기통 ----------

        // 종이 한 덩이를 넣는다. 다 써야 들어간다(70번).
        public bool Fill(SimPlayer p, SimThing pack)
        {
            if (State.Sheets > 0) return false;
            State.Sheets = SheetCapacity;
            _sim.Things.Remove(pack);
            Tell(SimEventType.PrinterFilled, p.Id);
            return true;
        }

        public void Trash(SimThing paper, int playerId)
        {
            State.Events.Add(new SimEvent { Type = SimEventType.InvoiceTrashed, PlayerId = playerId, Id = paper.Id, To = WorkMap.Trash.center });
            _sim.Things.Remove(paper);
        }

        private void Tell(SimEventType type, int playerId) => State.Events.Add(new SimEvent { Type = type, PlayerId = playerId, Id = -1, To = WorkMap.PrinterSlot });
    }
}
