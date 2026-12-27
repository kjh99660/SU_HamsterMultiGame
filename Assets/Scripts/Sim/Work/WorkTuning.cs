using System;
using UnityEngine;

namespace Assets.Scripts
{
    // 근무 수치를 모아 둔 곳. 원본은 노션 DATA-03, DATA-04다. 1_Game의 Game 오브젝트(GameSession > Tuning)에서 바꿀 수 있다.
    // 모두의 값이 같아야 판이 맞는다. 바꾼 뒤에는 같은 빌드로 접속한다.
    [Serializable]
    public sealed class WorkTuning
    {
        [Header("근무")]
        public float ShiftSeconds = 480f;
        public float ReadySeconds = 3f, ClearSeconds = 5f, CardSeconds = 1f;
        public int LastShift = 8;
        [Tooltip("근무마다 트럭 한 대의 주문 수(P-227)")]
        public int[] OrdersPerTruck = { 3, 3, 3, 3, 3, 3, 3, 3 };
        [Tooltip("근무마다 보낼 트럭 = 인원 × TrucksPerPlayer + 이 값(P-227)")]
        public int[] ExtraTrucks = { 4, 5, 5, 5, 6, 6, 6, 6 };
        public int TrucksPerPlayer = 2;
        [Tooltip("파랑 AI가 대신 치기까지의 초: 아무도 송장을 뽑지 않고 이만큼 지나면 간다(P-225). x는 혼자, y는 2명, z는 3명, w는 4명")]
        public Vector4[] PrintSeconds =
        {
            new Vector4(15.5f, 11.2f, 9.5f, 7.7f), new Vector4(13.5f, 9.9f, 8.1f, 7.2f), new Vector4(10.5f, 8.5f, 7f, 5.8f), new Vector4(10f, 8f, 6.8f, 5.6f),
            new Vector4(9.7f, 7.7f, 6.5f, 5.3f), new Vector4(10f, 8.2f, 6.8f, 5.9f), new Vector4(8.6f, 7f, 5.7f, 4.9f), new Vector4(8.3f, 6.6f, 5.4f, 4.6f),
        };
        public float FirstPrintSeconds = 3f;
        public int PrinterHolds = 10;
        [Tooltip("끄면 송장은 사람만 뽑는다. 시작 화면의 배경에서는 늘 AI가 친다")]
        public bool ClerksType = true;
        [Tooltip("파랑 AI가 송장 한 장을 치는 초")]
        public float ClerkTypeSeconds = 6f;

        [Header("더미")]
        public float RefillSeconds = 3f;
        public int FloorGoods = 15;

        [Header("레일")]
        public float PackSeconds = 5f, PackGapSeconds = 1.5f, RejectSeconds = 1f;
        public int SpillHolds = 10;
        [Tooltip("물건 하나를 포장할 때마다 포장 기계가 고장 날 확률. 때리면 고쳐진다(P-226)")]
        [Range(0f, 1f)] public float RailBreakChance = 0.12f;
        [Tooltip("고친 뒤, 그리고 근무가 시작된 뒤 이만큼은 고장 나지 않는다")]
        public float RailRestSeconds = 20f;

        [Header("트럭")]
        public float HornSeconds = 1f, DoorSeconds = 2f, JamSeconds = 3f, NextTruckSeconds = 5f, LoadedSeconds = 0.5f;
        public float SnapDeg = 35f;
        [Tooltip("이 근무부터 문쪽에 다른 센터 상자가 1개에서 MaxFreight개까지 실려 온다(P-216)")]
        public int FreightFrom = 2;
        public int MaxFreight = 2;

        [Header("손")]
        public float Reach = 1.8f, NameReach = 3f, ThrowSpeed = 8f, ThrowUpDeg = 20f, BoxThrowSpeed = 7f;
        [Tooltip("끝까지 모았을 때의 던지는 속도와, 끝까지 모으는 데 걸리는 초(P-207)")]
        public float FullThrowSpeed = 15f, FullBoxThrowSpeed = 12f, ChargeSeconds = 1f;
        public float CarryWalk = 0.9f, CarryRun = 0.84f;   // 들고 걷기 2.7, 들고 달리기 4.2m/s

        [Header("싸대기와 넘어짐")]
        public float SlapReach = 1.4f, SlapPush = 0.5f, SlapGapSeconds = 0.25f, SlapRestSeconds = 0.7f, SlapWindowSeconds = 0.8f;
        public float StunSeconds = 0.8f, MaxStunSeconds = 1.5f, DownSeconds = 1.5f, SafeSeconds = 2f;
        [Tooltip("이보다 빠르면 달리는 것으로 본다")]
        public float RunningSpeed = 3.6f;
        public float CrashSpeed = 2.5f, CrashPush = 0.7f;
        public float StartleReach = 2f, StartleSeconds = 3f, StartleRestSeconds = 20f;

        [Header("자판기와 음료")]
        public float VendorSeconds = 60f, VendorOutSeconds = 1f, DrinkSeconds = 1.5f, EmptyCanSeconds = 5f;
        [Range(0f, 1f)] public float CoffeeChance = 0.8f, BeerChance = 0.1f;   // 나머지는 소주
        public float CoffeeSeconds = 30f, CoffeeSpeed = 1.3f, BeerSeconds = 30f, SojuSeconds = 60f;
        public float DizzyRollDeg = 10f, DizzyWalkDeg = 25f;
        public int FloorCans = 8;

        [Header("담배 장난과 쫓기")]
        public float CigarSeconds = 40f, RelightSeconds = 10f, AngrySeconds = 0.5f;
        public float SightReach = 6f, ChaseSlapReach = 1.4f, WindupSeconds = 0.3f, ForgetSeconds = 8f, SpareSeconds = 5f;
        public int MaxChasers = 3;

        [Header("빠루와 사물함")]
        public float CrowbarSeconds = 0.8f, CrowbarReach = 1.8f, CrowbarPush = 6f, CrowbarDownSeconds = 2.5f, LostSeconds = 5f;
        public float PrySeconds = 1.5f, NoticeDeg = 50f, NoticeSeconds = 0.5f, SneakersSpeed = 1.2f;
        [Range(0f, 1f)] public float SneakersChance = 0.25f;

        [Header("흡연장 보스(DATA-05). 네 칸은 혼자, 2명, 3명, 4명")]
        [Tooltip("때려야 하는 싸대기")]
        public int[] BossHits = { 28, 60, 90, 120 };
        [Tooltip("몇 대를 맞으면 기절하는지")]
        public int[] FaintHits = { 6, 4, 3, 3 };
        [Tooltip("공격 간격: 처음, 체력 2/3 아래, 1/3 아래")]
        public Vector4[] BossGaps = { new Vector4(4f, 3f, 4.2f, 3.6f), new Vector4(3.5f, 2.6f, 3.6f, 3.2f), new Vector4(3f, 2.2f, 3.1f, 2.8f) };
        [Tooltip("이 인원부터 한 번에 두 명을 노린다")]
        public int BossTwoTargets = 3;
        public float BossFirstSeconds = 2.5f, BossWindupSeconds = 0.6f, BossWalk = 2.5f, BossStopReach = 1.5f, BossReach = 8f, BossSlapReach = 1.8f;
        public float SmokeRadius = 2.5f, SmokeSeconds = 6f, PounceSeconds = 1.5f, PounceGapSeconds = 0.5f;
        public int SmokeMax = 2;
        public float DonutRadius = 0.5f, DonutSpeed = 5f, DonutGapSeconds = 0.3f, CoughSeconds = 1.5f;
        public float ButtSpread = 2f, ButtSeconds = 8f, ButtFlySeconds = 0.5f, ButtReach = 0.38f;
        public float HitFadeSeconds = 6f, WakeShieldSeconds = 1.5f, BossLoseSeconds = 2f, BossEmptySeconds = 10f, SmokersBackSeconds = 10f;
        public int WakeSlaps = 2;
        [Tooltip("진 아저씨가 다음 근무를 도울 때: 일 하나, 다음 일까지")]
        public float HelperLoadSeconds = 14f, HelperWait = 6f;

        [Header("AI 햄스터")]
        public int Workers = 10;
        [Tooltip("근무마다 노랑, 파랑, 빨강의 수")]
        public Vector3Int[] Crews =
        {
            new Vector3Int(4, 3, 3), new Vector3Int(4, 3, 3), new Vector3Int(3, 3, 4), new Vector3Int(4, 2, 4),
            new Vector3Int(4, 3, 3), new Vector3Int(4, 3, 3), new Vector3Int(4, 3, 3), new Vector3Int(3, 3, 4),
        };
        public float WorkerWalk = 2.6f, WorkerRun = 4.2f, StrollSpeed = 0.9f;
        [Tooltip("일 하나를 하는 초(걷는 시간 포함)")]
        public float FindSeconds = 18f, PostSeconds = 7f, LabelSeconds = 11f, LoadSeconds = 17f;
        [Tooltip("다음 일을 시작하기까지 기다리는 초")]
        public float FinderWait = 62f, ClerkWait = 19f, LoaderWait = 44f;
        [Range(0f, 1f)] public float CrookedChance = 0.15f;
        [Tooltip("일 하나를 끝낼 때마다 놀기 시작할 확률")]
        [Range(0f, 1f)] public float LoafChance = 0.15f;
        [Tooltip("한꺼번에 노는 AI의 수. x는 혼자, y는 여럿일 때")]
        public Vector2Int MaxLoafers = new Vector2Int(2, 3);
        [Tooltip("아무도 때리지 않으면 이만큼 놀다 스스로 일한다. 맞으면 HurrySeconds 동안 쉬지 않고 일한다")]
        public float LoafSeconds = 50f, HurrySeconds = 30f;

        [Header("제자리로 돌아오기")]
        public float OutsideSeconds = 10f;

        // 시작 화면의 배경에서 AI만 일하는 판. 쉬는 시간 없이 바쁘게 돈다. 규칙의 수치와는 상관없다.
        public static WorkTuning Demo()
        {
            var demo = new WorkTuning { ShiftSeconds = 1000000f, FinderWait = 7f, ClerkWait = 1.5f, LoaderWait = 5f, FindSeconds = 12f, PostSeconds = 5f, LabelSeconds = 8f, LoadSeconds = 12f, CrookedChance = 0f, ClerkTypeSeconds = 2.5f, RailBreakChance = 0f };
            for (int i = 0; i < demo.ExtraTrucks.Length; i++) demo.ExtraTrucks[i] = 100000;
            for (int i = 0; i < demo.PrintSeconds.Length; i++) demo.PrintSeconds[i] = Vector4.one * 5f;
            return demo;
        }

        private static int Row(int shift, int length) => Mathf.Clamp(shift - 1, 0, length - 1);
        public int Orders(int shift) => OrdersPerTruck[Row(shift, OrdersPerTruck.Length)];
        public int Loafers(int crew) => crew > 1 ? MaxLoafers.y : MaxLoafers.x;
        public int Goal(int shift, int crew) => crew * TrucksPerPlayer + ExtraTrucks[Row(shift, ExtraTrucks.Length)];
        public Vector3Int Crew(int shift) => Crews[Row(shift, Crews.Length)];
        public float PrintGap(int shift, int crew) => PrintSeconds[Row(shift, PrintSeconds.Length)][Mathf.Clamp(crew, 1, 4) - 1];
    }
}
