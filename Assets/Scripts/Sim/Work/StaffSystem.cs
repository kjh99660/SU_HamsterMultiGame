using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 직원의 이름, 고용, 순위 배치, 능력(SYS-17 §4, P-270~P-272). 강화 컴퓨터 앞에서만 바꾼다.
    public sealed class StaffSystem
    {
        public static readonly string[] Names =
        {
            "콩떡", "보리", "두부", "감자", "밤톨", "호두", "찹쌀", "단추", "모카", "인절미", "도토리", "땅콩",
            "치즈", "망고", "쿠키", "자두", "구름", "솜이", "라떼", "초코", "율무", "토란", "깨비", "버터",
        };
        public static readonly string[] Tasks = { "찾기와 검수기", "포장하기", "인쇄하기", "택배 싣기" };
        public static readonly string[] Skills = { "이동 속도", "물건 찾기", "송장 뽑기", "포장하기", "트럭에 싣기", "집중력" };
        public const int MaxSkill = 3, HelperName = 100;   // 도우미의 이름 번호: 100은 아저씨, 101은 아주머니

        private readonly GameSim _sim;

        public StaffSystem(GameSim sim)
        {
            _sim = sim;
        }

        private GameState State => _sim.State;

        // 이름이 있는 AI가 직원이다. 흡연자, 구매자, 손님, 빈자리를 채우는 햄스터, 도우미는 아니다.
        public static bool Hired(SimWorker w) => w.Name >= 0 && !Helps(w);
        public static bool Helps(SimWorker w) => w.Helper != HelperKind.None;
        // 컴퓨터에서 순위를 바꾸고 능력을 올릴 수 있는지: 직원과 도우미
        public static bool Managed(SimWorker w) => Hired(w) || Helps(w);
        public static string NameOf(SimWorker w) => w.Helper == HelperKind.Uncle ? "아저씨" : w.Helper == HelperKind.Lady ? "아주머니" : w.Name >= 0 && w.Name < Names.Length ? Names[w.Name] : "";

        public int Count
        {
            get
            {
                int count = 0;
                foreach (var w in State.Workers) if (Hired(w)) count++;
                return count;
            }
        }

        // 처음부터 있던 햄스터에게 이름, 사물함, 순위를 준다. 이름이 없던 때의 저장을 이어서 할 때도 부른다.
        // crew: 찾기, 포장, 싣기가 1순위인 수
        public void Adopt(Vector3Int crew)
        {
            foreach (var w in State.Workers)
            {
                if (Managed(w) || w.Id >= crew.x + crew.y + crew.z || WorkerSystem.Rests(w)) continue;
                w.Name = w.Id % Names.Length;
                w.Locker = w.Id < WorkMap.LockerCount ? w.Id : -1;
                SetBest(w.Ranks, w.Id < crew.x ? StaffTask.Find : w.Id < crew.x + crew.y ? StaffTask.Pack : StaffTask.Load);
                w.Role = RoleOf(w);
            }
        }

        // 처음 순위: 잘하는 업무가 1순위다. 포장하는 햄스터는 송장도 뽑는다.
        public static void SetBest(int[] ranks, StaffTask best)
        {
            for (int i = 0; i < ranks.Length; i++) ranks[i] = 0;
            ranks[(int)best] = 1;
            if (best == StaffTask.Pack) ranks[(int)StaffTask.Print] = 2;
            if (best == StaffTask.Print) ranks[(int)StaffTask.Pack] = 2;
        }

        // 1순위 업무. 모두 X이면 Count다.
        public static StaffTask First(SimWorker w)
        {
            for (int rank = 1; rank <= w.Ranks.Length; rank++)
                for (int i = 0; i < w.Ranks.Length; i++) if (w.Ranks[i] == rank) return (StaffTask)i;
            return StaffTask.Count;
        }

        // 보호모의 색과 서성이는 일터는 1순위 업무를 따른다.
        public static WorkerRole RoleOf(SimWorker w)
        {
            switch (First(w))
            {
                case StaffTask.Find: return WorkerRole.Finder;
                case StaffTask.Pack:
                case StaffTask.Print: return WorkerRole.Clerk;
                default: return WorkerRole.Loader;
            }
        }

        // ---------- 고용(P-270) ----------

        // 쉬는 시간마다 네 마리가 새로 지원한다. 자리가 다 찼으면 오지 않는다.
        public void BeginBreak()
        {
            State.Applicants.Clear();
            if (Count >= UpgradeTable.MaxStaff) return;
            var free = new List<int>();
            for (int i = 0; i < Names.Length; i++)
            {
                bool used = false;
                foreach (var w in State.Workers) if (w.Name == i) used = true;
                if (!used) free.Add(i);
            }
            for (int i = 0; i < UpgradeTable.Applicants && free.Count > 0; i++)
            {
                int pick = _sim.Things.Range(free.Count);
                var one = new SimApplicant { Name = free[pick], Best = (StaffTask)_sim.Things.Range((int)StaffTask.Count) };   // 처음 능력은 모두 0단계다
                free.RemoveAt(pick);
                State.Applicants.Add(one);
            }
        }

        public static StaffSkill SkillOf(StaffTask task)
        {
            switch (task)
            {
                case StaffTask.Find: return StaffSkill.Find;
                case StaffTask.Pack: return StaffSkill.Pack;
                case StaffTask.Print: return StaffSkill.Print;
                default: return StaffSkill.Load;
            }
        }

        public int HirePrice => UpgradeTable.Scale(UpgradeTable.HireCost, _sim.Upgrades.Crew);

        // 비어 있는 직원 사물함. 그 뒤의 두 칸은 도우미의 것이다.
        public int FreeLocker()
        {
            for (int i = 0; i < WorkMap.LockerCount; i++) if (Owner(i) == null) return i;
            return -1;
        }

        public SimWorker Owner(int locker)
        {
            foreach (var w in State.Workers) if (w.Locker == locker) return w;
            return null;
        }

        // name: 고른 지원자의 이름 번호. 친구가 먼저 고용했으면 목록에 없다.
        public void Hire(SimPlayer p, int name)
        {
            if (!_sim.Upgrades.Using(p, SimPanel.Computer) || Count >= UpgradeTable.MaxStaff) return;
            int index = State.Applicants.FindIndex(x => x.Name == name), locker = FreeLocker();
            if (index < 0 || locker < 0) return;
            var one = State.Applicants[index];
            int cost = HirePrice;
            if (State.TeamSeeds < cost) return;
            _sim.Upgrades.Pay(cost);
            State.Applicants.RemoveAt(index);
            // 빈자리를 채우던 햄스터가 직원이 된다. 선 자리와 식당 자리를 그대로 쓴다. 빈자리가 없으면 새로 들어온다.
            var w = State.Workers.Find(x => x.Role == WorkerRole.Filler);
            if (w == null)
            {
                w = new SimWorker { Id = State.Workers.Count, Position = new Vector3(8.6f, 0f, 12.4f), YawDeg = 200f };
                State.Workers.Add(w);
            }
            w.Name = one.Name;
            w.Locker = locker;
            w.LockerWait = 2f;
            w.Stroll = 8f;
            System.Array.Copy(one.Skills, w.Skills, w.Skills.Length);
            SetBest(w.Ranks, one.Best);
            w.Role = RoleOf(w);
            State.Lockers[locker].Open = false;   // 빈 사물함의 문이 닫히고 이름표가 붙는다
            State.Events.Add(new SimEvent { Type = SimEventType.StaffHired, PlayerId = p.Id, Id = w.Id, To = WorkMap.LockerInside(locker) });
        }

        // ---------- 배치(P-271) ----------

        // rank: 1~4, 0은 X. 같은 순위가 둘이 되지 않게, 그 순위였던 업무는 이 업무의 옛 순위를 받는다.
        public void Place(SimPlayer p, int worker, int task, int rank)
        {
            if (!_sim.Upgrades.Using(p, SimPanel.Computer) || worker < 0 || worker >= State.Workers.Count) return;
            var w = State.Workers[worker];
            if (!Managed(w) || task < 0 || task >= w.Ranks.Length || rank < 0 || rank > w.Ranks.Length || w.Ranks[task] == rank) return;
            if (rank > 0)
                for (int i = 0; i < w.Ranks.Length; i++) if (w.Ranks[i] == rank) w.Ranks[i] = w.Ranks[task];
            w.Ranks[task] = rank;
            w.Role = RoleOf(w);
            State.Events.Add(new SimEvent { Type = SimEventType.StaffPlaced, PlayerId = p.Id, Id = w.Id, To = p.Position });
        }

        // ---------- 능력(P-272) ----------

        // 도우미는 놀지 않아서 집중력을 올릴 것이 없다.
        public static bool Trainable(SimWorker w, StaffSkill skill) => !Helps(w) || skill != StaffSkill.Focus;

        // 다음 단계의 가격. 올릴 것이 없으면 0이다.
        public int SkillPrice(SimWorker w, StaffSkill skill) => Trainable(w, skill) ? UpgradeTable.SkillCost(skill, w.Skills[(int)skill], _sim.Upgrades.Crew) : 0;

        public void Train(SimPlayer p, int worker, int skill, int expected)
        {
            if (!_sim.Upgrades.Using(p, SimPanel.Computer) || worker < 0 || worker >= State.Workers.Count) return;
            var w = State.Workers[worker];
            if (!Managed(w) || skill < 0 || skill >= w.Skills.Length || w.Skills[skill] != expected) return;
            int cost = SkillPrice(w, (StaffSkill)skill);
            if (cost <= 0 || State.TeamSeeds < cost) return;
            _sim.Upgrades.Pay(cost);
            w.Skills[skill]++;
            State.Events.Add(new SimEvent { Type = SimEventType.StaffTrained, PlayerId = p.Id, Id = w.Id, Amount = w.Skills[skill], To = WorkMap.Computer.center });
        }

        public static float Scale(SimWorker w, StaffSkill skill) => UpgradeTable.SkillScale(w.Skills[(int)skill]);

        // 표에 쓰는 효과
        public string Effect(StaffSkill skill, int level) => skill == StaffSkill.Focus ? $"{LoafChance(level) * 100f:0}%" : level == 0 ? "기본" : $"+{level * 20}%";
        public float LoafChance(int level) => _sim.Tuning.LoafChance * (1f - level * 0.2f);   // 15, 12, 9, 6%
    }
}
