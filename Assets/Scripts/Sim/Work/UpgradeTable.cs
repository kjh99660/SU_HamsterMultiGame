using UnityEngine;

namespace Assets.Scripts
{
    // 강화의 가격과 단계마다의 값(DATA-03). 가격은 혼자 할 때의 값이고, 인원 배수는 UpgradeSystem이 곱한다. 탁자 칸 수 말고는 임시 값이다(Q-59, Q-63).
    // GameSession의 Tuning은 씬에 저장되므로, 새 값은 씬에 묶이지 않게 여기에 둔다.
    public static class UpgradeTable
    {
        private static readonly int[] _machine = { 10, 20, 30 };   // 기계 강화(P-266)
        private static readonly int[][] _costs =
        {
            new[] { 20, 36 }, _machine, _machine, _machine,
            _machine, _machine, _machine,
            _machine, _machine,
            new[] { 20, 30, 40 }, new[] { 6, 12, 20 }, new[] { 10, 18, 26 }, new[] { 4, 8, 12 }, new[] { 12, 18, 24 },
            new[] { 8, 14, 22 }, new[] { 10, 16, 24 }, new[] { 8, 14, 22 }, new[] { 16, 26, 40 }, new[] { 12, 20, 30 },
        };

        private static readonly string[] _names =
        {
            "타자기", "빠른 인쇄기", "햄스터 입", "용지함", "검수 속도", "튼튼한 부품", "쉬운 수리", "탁자", "미리 붙은 테이프",
            "두둑한 봉급", "빠른 퇴근 수당", "황금 상자", "깨우기 수당", "단골 트럭", "송장 붙이기", "이동 속도", "체력", "물건 들기", "주머니",
        };

        // 고용한 직원의 능력 가격(P-271)
        private static readonly int[] _skillCosts = { 4, 7, 10 };

        // 인원별 가격 배수 ×10: 1, 1.3, 1.5, 1.8(P-266)
        private static readonly int[] _crowd = { 10, 13, 15, 18 };

        // 엔딩까지 보낼 상자(P-258). 2명과 3명은 정해지지 않아 혼자와 넷의 사이로 두었다(Q-65).
        private static readonly int[] _endings = { 500, 630, 770, 900 };

        private static readonly float[] _jam = { 0f, 0.01f, 0.02f, 0.02f }, _jamStep = { 0f, 0.01f, 0.015f, 0.02f };
        private static readonly float[] _tape = { 0f, 5f, 10f, 30f };
        private static readonly int[] _earlySeconds = { 30, 20, 15, 10 }, _earlyMost = { 6, 8, 12, 18 };
        private static readonly float[] _stick = { 1f, 1.12f, 1.24f, 1.4f };
        private static readonly int[] _health = { 100, 120, 140, 160 };

        public const int GoldenSeeds = 5, MaxStaff = 12, Applicants = 4;

        private static int At(int[] row, int level) => row[Mathf.Clamp(level, 0, row.Length - 1)];
        private static float At(float[] row, int level) => row[Mathf.Clamp(level, 0, row.Length - 1)];

        public static string Name(UpgradeKind kind) => _names[(int)kind];
        public static int MaxLevel(UpgradeKind kind) => _costs[(int)kind].Length;

        // 다음 단계의 가격. 다 올렸으면 0이다.
        public static int Cost(UpgradeKind kind, int level, int crew) => level >= MaxLevel(kind) || level < 0 ? 0 : Scale(_costs[(int)kind][level], crew);
        public static int SkillCost(int level, int crew) => level >= _skillCosts.Length || level < 0 ? 0 : Scale(_skillCosts[level], crew);
        public static int Scale(int cost, int crew) => (cost * At(_crowd, crew - 1) + 9) / 10;   // 끝수는 올린다
        public static int Ending(int crew) => At(_endings, crew - 1);

        public static SimPanel Panel(UpgradeKind kind) =>
            kind <= UpgradeKind.Cabinet ? SimPanel.Printer : kind <= UpgradeKind.Repair ? SimPanel.Scanner : kind <= UpgradeKind.Tape ? SimPanel.Table : SimPanel.Computer;

        // ---------- 단계마다의 값 ----------

        public static float PrintSeconds(int level) => 4f - level;
        public static int MouthPapers(int level) => level >= 3 ? 5 : level + 1;
        public static int CabinetSheets(int level) => level >= 3 ? 7 : level * 2;   // Tuning.PrinterSheets에 더한다
        public static float InspectCut(int level) => level;                         // Tuning.InspectSeconds에서 뺀다
        public static float JamCut(int level) => At(_jam, level);
        public static float JamStepCut(int level) => At(_jamStep, level);
        public static float FixBonus(int level) => level * 0.1f;
        public static float TapeBonus(int level) => At(_tape, level);               // Tuning.GaugeStart에 더한다
        public static int EarlySeconds(int level) => At(_earlySeconds, level);
        public static int EarlyMost(int level) => At(_earlyMost, level);
        public static int WakeMost(int level) => level * 2;
        public static int RegularTrucks(int level) => level;
        public static float RegularSeconds(int level) => level * 15f;
        public static float StickWidth(int level) => At(_stick, level);
        public static float SpeedScale(int level) => 1f + level * 0.05f;
        public static int Health(int level) => At(_health, level);
        public static float SkillScale(int level) => 1f + level * 0.1f;

        // 표에 쓰는 짧은 효과
        public static string Effect(UpgradeKind kind, int level, WorkTuning tuning)
        {
            switch (kind)
            {
                case UpgradeKind.Typewriter: return level == 0 ? "직접 입력" : level == 1 ? "이름 자동" : "주문 클릭";
                case UpgradeKind.Printer: return $"{PrintSeconds(level):0.#}초";
                case UpgradeKind.Mouth: return $"{MouthPapers(level)}장";
                case UpgradeKind.Cabinet: return $"{tuning.PrinterSheets + CabinetSheets(level)}장";
                case UpgradeKind.Inspect: return $"{Mathf.Max(1f, tuning.InspectSeconds - InspectCut(level)):0.#}초";
                case UpgradeKind.Sturdy: return $"{Mathf.Max(0f, tuning.JamChance - JamCut(level)) * 100f:0.#}% +{Mathf.Max(0f, tuning.JamStep - JamStepCut(level)) * 100f:0.#}%";
                case UpgradeKind.Repair: return $"주먹 {(tuning.FixChance.x + FixBonus(level)) * 100f:0}%";
                case UpgradeKind.Table: return $"{Mathf.Min(WorkMap.TableSlots, tuning.TableStart + level)}칸";
                case UpgradeKind.Tape: return $"{tuning.GaugeStart + TapeBonus(level):0}%";
                case UpgradeKind.Pay: return $"다 채운 트럭 +{tuning.SeedsPerFullTruck + level}";
                case UpgradeKind.Early: return $"{EarlySeconds(level)}초마다 2, 최대 {EarlyMost(level)}";
                case UpgradeKind.Golden: return level == 0 ? "없음" : $"근무마다 {level}개, 하나에 +{GoldenSeeds}";
                case UpgradeKind.Wake: return level == 0 ? "없음" : $"근무마다 최대 {WakeMost(level)}";
                case UpgradeKind.Regular: return level == 0 ? "없음" : $"{RegularTrucks(level)}대 더, 트럭 +{RegularSeconds(level):0}초";
                case UpgradeKind.Stick: return $"성공 구역 {tuning.ZoneMin * StickWidth(level) * 100f:0}~{tuning.ZoneMax * StickWidth(level) * 100f:0}%";
                case UpgradeKind.Speed: return level == 0 ? "기본" : $"+{level * 5}%";
                case UpgradeKind.Health: return $"{Health(level)}";
                case UpgradeKind.Carry: return $"{level + 1}개";
                case UpgradeKind.Pocket: return $"{level + 1}칸";
                default: return "";
            }
        }

        // 창에 쓰는 설명 한 줄
        public static string About(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Typewriter: return "송장에 적을 것을 대신 채운다";
                case UpgradeKind.Printer: return "송장 한 장을 뽑는 시간";
                case UpgradeKind.Mouth: return "입에 물고 있는 송장";
                case UpgradeKind.Cabinet: return "한 번에 넣는 종이";
                case UpgradeKind.Inspect: return "물건 하나를 검사하는 시간";
                case UpgradeKind.Sturdy: return "고장 날 확률과 하나마다 오르는 값";
                case UpgradeKind.Repair: return "한 번 때려서 고칠 확률";
                case UpgradeKind.Table: return "박스를 놓는 칸";
                case UpgradeKind.Tape: return "포장을 시작할 때의 게이지";
                case UpgradeKind.Pay: return "다 채워 보낸 트럭 한 대의 씨앗";
                case UpgradeKind.Early: return "일찍 끝내면 남은 시간만큼 씨앗";
                case UpgradeKind.Golden: return "금색 주문을 실어 보내면 씨앗";
                case UpgradeKind.Wake: return "노는 햄스터를 때려 깨우면 씨앗";
                case UpgradeKind.Regular: return "트럭이 더 오고 더 오래 기다린다";
                case UpgradeKind.Stick: return "송장을 붙일 때의 성공 구역";
                case UpgradeKind.Speed: return "걷기와 달리기";
                case UpgradeKind.Health: return "보스에게 맞고 버티는 힘";
                case UpgradeKind.Carry: return "한 번에 드는 물건과 상자";
                case UpgradeKind.Pocket: return "캔과 전리품을 넣는 칸";
                default: return "";
            }
        }
    }
}
