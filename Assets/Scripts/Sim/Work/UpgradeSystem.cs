using UnityEngine;

namespace Assets.Scripts
{
    // 씨앗으로 사는 강화(SYS-17, P-250~P-254, P-266~P-269). 쉬는 시간에 설비나 컴퓨터 앞에서 창을 열고 산다.
    public sealed class UpgradeSystem
    {
        private const float _near = 3f;

        private readonly GameSim _sim;

        public UpgradeSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;
        private WorkTuning Tuning => _sim.Tuning;

        public int Level(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Typewriter: return State.TypewriterLevel;
                case UpgradeKind.Printer: return State.PrinterLevel;
                case UpgradeKind.Cabinet: return State.CabinetLevel;
                default: return State.Levels[(int)kind];
            }
        }

        public int Crew => Mathf.Clamp(State.PlayerCount, 1, 4);
        public int Price(UpgradeKind kind) => UpgradeTable.Cost(kind, Level(kind), Crew);

        // ---------- 창 ----------

        public bool CanOpen(SimPlayer p, SimPanel panel)
        {
            if (panel == SimPanel.Invoice || State.Shift.Phase != ShiftPhase.Break || State.Shift.Leaving) return false;
            if (p == null || !p.Present || p.Seated || p.Driving || SlapSystem.Helpless(p) || p.Drinking > 0f) return false;
            var area = Area(panel);
            var at = area.ClosestPoint(p.Position);
            return ThingSystem.Flat(p.Position, at) < _near;
        }

        private static Bounds Area(SimPanel panel)
        {
            switch (panel)
            {
                case SimPanel.Scanner: return WorkMap.Scanner;
                case SimPanel.Table: return WorkMap.TableBody;
                case SimPanel.Computer: return WorkMap.Computer;
                default:
                    var all = WorkMap.Printer;
                    all.Encapsulate(WorkMap.Typewriter);
                    all.Encapsulate(WorkMap.Magazine);
                    return all;
            }
        }

        public void Open(SimPlayer p, SimPanel panel)
        {
            if (!CanOpen(p, panel)) return;
            p.Typing = true;
            p.Panel = panel;
        }

        // 멀어지거나 맞거나 근무가 시작되면 창을 닫는다.
        public void Step()
        {
            foreach (var p in State.Players)
                if (p.Typing && p.Panel != SimPanel.Invoice && !CanOpen(p, p.Panel)) p.Typing = false;
        }

        // ---------- 사기 ----------

        // expected: 누른 사람이 보고 있던 단계. 친구가 먼저 샀으면 두 번 내지 않는다.
        public void Buy(SimPlayer p, UpgradeKind kind, int expected)
        {
            if (kind < 0 || kind >= UpgradeKind.Count || !Using(p, UpgradeTable.Panel(kind)) || Level(kind) != expected) return;
            int cost = Price(kind);
            if (cost <= 0 || State.TeamSeeds < cost) return;
            Pay(cost);
            switch (kind)
            {
                case UpgradeKind.Typewriter: State.TypewriterLevel++; break;
                case UpgradeKind.Printer: State.PrinterLevel++; break;
                case UpgradeKind.Cabinet:
                    State.CabinetLevel++;
                    State.Sheets = _sim.Printer.SheetCapacity;
                    break;
                default: State.Levels[(int)kind]++; break;
            }
            if (kind == UpgradeKind.Table) _sim.Pack.Fit();
            State.Events.Add(new SimEvent
            {
                Type = SimEventType.PrinterUpgraded, PlayerId = p.Id, Id = (int)kind,
                Amount = Level(kind), To = Area(p.Panel).center
            });
        }

        // 씨앗을 내고 산 수를 하나 센다. 강화, 고용, 직원과 도우미의 능력이 모두 여기를 지난다.
        public void Pay(int cost)
        {
            State.TeamSeeds -= cost;
            State.Purchases++;
        }

        public bool Using(SimPlayer p, SimPanel panel) => p.Typing && p.Panel == panel && CanOpen(p, panel);

        // ---------- 값 ----------

        public float InspectSeconds => Mathf.Max(1f, Tuning.InspectSeconds - UpgradeTable.InspectCut(Level(UpgradeKind.Inspect)));
        public float JamChance => Mathf.Max(0f, Tuning.JamChance - UpgradeTable.JamCut(Level(UpgradeKind.Sturdy)));
        public float JamStep => Mathf.Max(0f, Tuning.JamStep - UpgradeTable.JamStepCut(Level(UpgradeKind.Sturdy)));
        public float FixChance(int how) => Tuning.FixChance[how] + UpgradeTable.FixBonus(Level(UpgradeKind.Repair));
        public int TableSlots => Mathf.Min(WorkMap.TableSlots, Tuning.TableStart + Level(UpgradeKind.Table));
        public float GaugeStart => Mathf.Min(95f, Tuning.GaugeStart + UpgradeTable.TapeBonus(Level(UpgradeKind.Tape)));
        public float ZoneScale => UpgradeTable.StickWidth(Level(UpgradeKind.Stick));
        public float Speed => UpgradeTable.SpeedScale(Level(UpgradeKind.Speed));
        public int Hits(int hits) => Mathf.CeilToInt(hits * UpgradeTable.Health(Level(UpgradeKind.Health)) / 100f - 0.001f);   // 몇 대에서 기절하는지
        public int CarryLimit => Level(UpgradeKind.Carry) + 1;
        public int PocketLimit => Level(UpgradeKind.Pocket) + 1;
        public int GoldenOrders => Level(UpgradeKind.Golden);
        public int ExtraTrucks => UpgradeTable.RegularTrucks(Level(UpgradeKind.Regular));
        public float ExtraSeconds => UpgradeTable.RegularSeconds(Level(UpgradeKind.Regular));

        // 근무가 끝날 때의 씨앗(P-263, P-264): 상자, 다 채운 트럭, 남은 시간, 황금 상자. 깨우기 수당은 Shift.WakeSeeds에 따로 모은다.
        public int EarlySeeds(float left)
        {
            int level = Level(UpgradeKind.Early);
            return Mathf.Min(UpgradeTable.EarlyMost(level), Mathf.FloorToInt(left / UpgradeTable.EarlySeconds(level)) * 2);
        }

        // 산 수만큼 늘어난 크기(만분율). 더하기로 늘어난다: 혼자서 10개를 샀으면 4200이다.
        public int Bonus(int crew) => State.Purchases * UpgradeTable.PurchaseBonus(crew);

        // 번 씨앗에 산 수만큼 더해 소수 둘째 자리까지 쌓는다. 정수로 늘어난 만큼을 돌려준다.
        public int Earn(int seeds, int crew)
        {
            int before = State.TeamSeeds;
            long cents = State.SeedCents + ((long)seeds * (10000 + Bonus(crew)) + 50) / 100;
            State.TeamSeeds += (int)(cents / 100);
            State.SeedCents = (int)(cents % 100);
            return State.TeamSeeds - before;
        }

        public int TruckSeeds(int full) => full * (Tuning.SeedsPerFullTruck + Level(UpgradeKind.Pay));
    }
}
