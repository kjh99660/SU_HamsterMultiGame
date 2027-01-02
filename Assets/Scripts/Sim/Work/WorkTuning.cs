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
        [Tooltip("근무마다 트럭 한 대의 주문 수(P-227)")]
        public int[] OrdersPerTruck = { 3, 3, 3, 3, 3, 3, 3, 3 };
        [Tooltip("근무마다 올 트럭. 단골 트럭은 따로 더한다. x는 혼자, y는 2명, z는 3명, w는 4명. 마지막 줄이 그 뒤로 이어진다")]
        public Vector4[] ShiftTrucks =
        {
            new Vector4(2f, 2f, 5f, 5f), new Vector4(4f, 3f, 5f, 5f), new Vector4(4f, 5f, 5f, 5f), new Vector4(4f, 5f, 5f, 5f),
            new Vector4(5f, 5f, 6f, 8f), new Vector4(5f, 5f, 6f, 8f), new Vector4(5f, 5f, 6f, 8f), new Vector4(5f, 5f, 6f, 8f), new Vector4(5f, 5f, 7f, 8f),
        };
        [Tooltip("이 근무부터, 지금까지 보낸 상자가 MoreTrucksOver를 넘으면 MoreTrucks만큼 온다")]
        public int MoreTrucksFrom = 9;
        public Vector4[] MoreTrucksOver = { new Vector4(550f, 450f, 450f, 750f), new Vector4(750f, 800f, 900f, 1000f), new Vector4(850f, 850f, 1050f, 1150f) };
        public Vector4[] MoreTrucks = { new Vector4(6f, 6f, 8f, 9f), new Vector4(8f, 9f, 10f, 12f), new Vector4(10f, 14f, 16f, 18f) };
        [Tooltip("파랑 AI가 대신 치기까지의 초: 아무도 송장을 뽑지 않고 이만큼 지나면 간다(P-225). x는 혼자, y는 2명, z는 3명, w는 4명")]
        public Vector4[] PrintSeconds =
        {
            new Vector4(15.5f, 11.2f, 9.5f, 7.7f), new Vector4(13.5f, 9.9f, 8.1f, 7.2f), new Vector4(10.5f, 8.5f, 7f, 5.8f), new Vector4(10f, 8f, 6.8f, 5.6f),
            new Vector4(9.7f, 7.7f, 6.5f, 5.3f), new Vector4(10f, 8.2f, 6.8f, 5.9f), new Vector4(8.6f, 7f, 5.7f, 4.9f), new Vector4(8.3f, 6.6f, 5.4f, 4.6f),
        };
        public float FirstPrintSeconds = 3f;
        [Tooltip("끄면 송장은 사람만 뽑는다. 시작 화면의 배경에서는 늘 AI가 친다")]
        public bool ClerksType = true;
        [Tooltip("파랑 AI가 송장 한 장을 치는 초(P-237)")]
        public float ClerkPrintSeconds = 20f;
        [Tooltip("파랑 AI가 먼저 온 트럭의 송장을 고를 확률")]
        [Range(0f, 1f)] public float FirstTruckChance = 0.85f;
        [Tooltip("맞아서 밀려난 파랑 AI가 인쇄기로 돌아오지 않는 초")]
        public float ClerkAwaySeconds = 10f;
        [Tooltip("켜면 종이가 떨어지면 저절로 찬다. 시작 화면의 배경에서만 켠다")]
        public bool EndlessPaper = false;
        [Tooltip("인쇄기에 들어가는 종이, 손에 드는 송장, 바닥에 남는 송장(P-230~P-232)")]
        public int PrinterSheets = 5, HandPapers = 5, FloorPapers = 50;
        public float PaperThrowSpeed = 3.4f, PaperStepReach = 0.3f, PaperStepSpeed = 0.8f;

        [Header("더미")]
        public float RefillSeconds = 3f;
        public int FloorGoods = 15;

        [Header("검수 레일")]
        public float InspectSeconds = 5f, InspectGapSeconds = 1.5f, RejectSeconds = 1f;
        [Tooltip("레일 위에 선 사람이 실려 가는 속도(m/s, SYS-09 91번)")]
        public float BeltSpeed = 3f;
        [Tooltip("검수기가 고장 날 확률: 처음 값, 물건이 나갈 때마다 오르는 값(P-233)")]
        [Range(0f, 1f)] public float JamChance = 0.05f, JamStep = 0.03f;
        [Tooltip("한 번에 고칠 확률. x는 주먹, y는 물건 던지기, z는 빠루")]
        public Vector3 FixChance = new Vector3(0.2f, 0.3f, 0.4f);
        [Tooltip("못 고칠 때마다 오르는 확률")]
        public Vector3 FixStep = new Vector3(0.03f, 0.05f, 0.05f);

        [Header("포장(P-234~P-236)")]
        [Tooltip("취급 주의 물건과 뽁뽁이 없는 그 상자를 던졌을 때 깨질 확률. 한 번 던질 때 한 번만 정한다(2026-12-29 사용자)")]
        [Range(0f, 1f)] public float SmashChance = 0.2f;
        [Tooltip("켜면 검수 레일을 지나온 물건만 박스에 들어간다")]
        public bool MustInspect = true;
        [Tooltip("박스 묶음 하나의 장수, 더미의 묶음 수, 다 쓴 더미가 다시 차는 초")]
        public int BundleSheets = 5, PileBundles = 4;
        [Tooltip("처음에 있는 테이블의 칸(P-253)")]
        public int TableStart = 2;
        [Tooltip("바닥에 남는 접힌 박스 낱장(P-244)")]
        public int FloorCartons = 20;
        public float RestockSeconds = 3f;
        [Tooltip("테이블에 박스가 없는 채로 이만큼 지나면 파랑 AI가 가져온다")]
        public float NoCartonSeconds = 14f;
        [Tooltip("타이밍 바(%): 처음 게이지, 1초에 줄어드는 양, 맞힐 때 오르는 양(P-236, P-241)")]
        public float GaugeStart = 50f, GaugeDrain = 2f, GaugeGain = 25f;
        [Tooltip("성공 구역의 폭(바 전체가 1), 바늘이 한 번 지나가는 초")]
        public float ZoneMin = 0.08f, ZoneMax = 0.15f, NeedleSeconds = 1f;

        [Header("트럭")]
        public float HornSeconds = 1f, DoorSeconds = 2f, JamSeconds = 3f, NextTruckSeconds = 5f, LoadedSeconds = 0.5f;
        [Tooltip("트럭의 제한 시간(초). 다 되면 덜 차도 떠난다(P-261). x는 혼자, y는 2명, z는 3명, w는 4명. 0이면 제한이 없다")]
        public Vector4 TruckLimitSeconds = new Vector4(450f, 450f, 450f, 450f);
        [Tooltip("근무를 시작할 때 서 있는 트럭은 2번, 3번 자리로 갈수록 이만큼씩 더 기다린다. 한꺼번에 떠나지 않게 한다")]
        public float TruckStaggerSeconds = 30f;
        [Tooltip("떠나기 이만큼 전부터 트럭이 떨리고 비상등이 깜빡인다(P-262)")]
        public float TruckSoonSeconds = 30f;
        public float SnapDeg = 35f;
        [Tooltip("짐칸에 탄 채 실려 간 사람이 돌아오기까지(P-262)")]
        public float CargoSeconds = 10f;
        [Tooltip("이 근무부터 문쪽에 다른 센터 상자가 1개에서 MaxFreight개까지 실려 온다(P-216)")]
        public int FreightFrom = 2;
        public int MaxFreight = 2;

        [Header("해바라기씨(P-264)")]
        [Tooltip("실은 상자 하나에 받는 씨앗, 다 채운 트럭 한 대에 더 받는 씨앗")]
        public int SeedsPerBox = 1;
        public int SeedsPerFullTruck = 2;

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

        [Header("곡식창고와 해바라기씨(SYS-14)")]
        [Tooltip("문을 따는 초, AI가 볼에 넣느라 멈추는 초, 빨라져 있는 초")]
        public float BarnPrySeconds = 3f, ChewSeconds = 1f, BoostSeconds = 180f;
        [Tooltip("빨라진 AI: 걷기와 집고 놓기의 배수, 다음 일까지 기다리는 시간의 배수")]
        public float BoostRate = 1.5f, BoostWait = 0.1f;
        [Tooltip("쉬는 시간에 돌아다니는 AI가 자리를 옮길 때, 이 가운데 한 번은 창고 앞에 선다")]
        public int BarnVisit = 20;

        [Header("흡연장 보스(DATA-05). 네 칸은 혼자, 2명, 3명, 4명")]
        [Tooltip("때려야 하는 싸대기")]
        public int[] BossHits = { 125, 940, 1160, 2050 };
        [Tooltip("빠루 한 대가 싸대기 몇 대인지. 식당 아주머니에게도 같다")]
        public int CrowbarHits = 3;
        [Tooltip("몇 대를 맞으면 기절하는지. 체력 강화가 여기에 곱해진다")]
        public int[] FaintHits = { 2, 2, 1, 1 };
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
        [Tooltip("이긴 아저씨와 아주머니가 일할 때: 일 하나, 다음 일까지 아저씨, 아주머니")]
        public float HelperSeconds = 14f, UncleWait = 18f, LadyWait = 8f;

        [Header("지게차. 쉬는 시간에만 있다. 수치는 AI가 정한 임시값이다")]
        [Tooltip("앞으로, 뒤로 가는 가장 빠른 속도(m/s), 도는 속도(도/초)")]
        public float ForkliftSpeed = 6f, ForkliftBack = 3f, ForkliftTurnDeg = 80f;
        [Tooltip("한꺼번에 박히는 차의 수. 다 차면 다음 차는 벽처럼 막는다")]
        public int ForkliftCars = 3;
        [Tooltip("포크를 가장 높이 올린 높이(m), 바닥에서 거기까지 걸리는 초(SYS-15)")]
        public float ForkHeight = 1.5f, ForkSeconds = 2f;
        [Tooltip("털기: 차 한 대를 떨어뜨리려고 흔드는 초, 튀어 나가는 속도(m/s)")]
        public float ForkliftShakeSeconds = 0.6f, ForkliftTossSpeed = 6.5f;
        [Tooltip("쉬는 시간의 버스: 앞으로, 뒤로 가는 가장 빠른 속도(m/s), 도는 속도(도/초)")]
        public float BusSpeed = 10f, BusBack = 4f, BusTurnDeg = 48f;

        [Header("점심시간(SYS-13)")]
        [Tooltip("근무 이만큼마다 쉬는 시간이 점심시간이다(P-260)")]
        public int LunchShift = 3;
        [Tooltip("점심시간에만 밖에 보이는 AI의 수(P-176)")]
        public int LunchGuests = 3;
        public float EatSeconds = 4f, SpiltTraySeconds = 10f, EmptyTraySeconds = 5f, LateDinerSeconds = 12f;
        public int FloorTrays = 12;

        [Header("식당 아주머니(DATA-05). 네 칸은 혼자, 2명, 3명, 4명")]
        [Tooltip("식판을 이만큼 건드리면 싸운다")]
        public int LadyPatience = 5;
        public int[] LadyHits = { 95, 530, 740, 1500 };
        [Tooltip("공격 간격: 처음, 체력 2/3 아래, 1/3 아래")]
        public Vector4[] LadyGaps = { new Vector4(3.8f, 2.6f, 3.5f, 2.8f), new Vector4(3.3f, 2.2f, 3f, 2.4f), new Vector4(2.8f, 1.9f, 2.5f, 2f) };
        public float PaddleReach = 2f, DishReach = 4f, TraySpeed = 8f, LadleSpeed = 10f, ShotSeconds = 5f, RiceSeconds = 3f;
        public int TrayBounces = 2;
        [Tooltip("던질 때 노린 사람이 LadyBackReach보다 가까우면 LadyBackStep만큼 물러난다")]
        public float LadyBackReach = 4f, LadyBackStep = 2.5f;
        public float LadyLeapSeconds = 0.8f, LadyGuardSeconds = 2.5f, LadyGuardTurn = 90f, LadyClapSeconds = 5f;

        [Header("AI 햄스터")]
        [Tooltip("처음부터 있는 직원: 찾기, 포장, 싣기가 1순위인 수. 혼자 하기와 방 만들기")]
        public Vector3Int SoloStaff = new Vector3Int(1, 1, 1), RoomStaff = new Vector3Int(0, 0, 0);
        public float WorkerWalk = 2.6f, WorkerRun = 4.2f, StrollSpeed = 0.9f;
        [Tooltip("일 하나를 하는 초(걷는 시간 포함)")]
        public float FindSeconds = 18f, PackingSeconds = 20f, LabelSeconds = 11f, LoadSeconds = 17f;
        [Tooltip("다음 일을 시작하기까지 기다리는 초")]
        public float FinderWait = 62f, ClerkWait = 19f, LoaderWait = 44f;
        [Range(0f, 1f)] public float CrookedChance = 0.15f;
        [Tooltip("일 하나를 끝낼 때마다 놀기 시작할 확률")]
        [Range(0f, 1f)] public float LoafChance = 0.15f;
        [Tooltip("한꺼번에 노는 AI의 수. x는 혼자, y는 여럿일 때")]
        public Vector2Int MaxLoafers = new Vector2Int(2, 3);
        [Tooltip("아무도 때리지 않으면 이만큼 놀다 스스로 일한다. 맞으면 HurrySeconds 동안 쉬지 않고 일한다")]
        public float LoafSeconds = 50f, HurrySeconds = 30f;
        [Tooltip("쉬는 시간에 자기 사물함을 보러 가는 때(초). 처음, 다음부터, 그리고 앞에서 뒤적이는 시간. x~y 사이에서 고른다")]
        public Vector2 LockerFirst = new Vector2(3f, 45f), LockerAgain = new Vector2(70f, 110f), LockerLook = new Vector2(4f, 6.5f);

        [Header("제자리로 돌아오기")]
        public float OutsideSeconds = 10f;

        // 직원이 늘 10마리이던 때의 몫. 시작 화면의 배경과 이름이 없던 옛 저장이 쓴다.
        public static Vector3Int FullStaff => new Vector3Int(4, 3, 3);

        // 시작 화면의 배경에서 AI만 일하는 판. 쉬는 시간 없이 바쁘게 돈다. 규칙의 수치와는 상관없다.
        public static WorkTuning Demo()
        {
            var demo = new WorkTuning { ShiftSeconds = 1000000f, FinderWait = 7f, ClerkWait = 1.5f, LoaderWait = 5f, FindSeconds = 12f, PackingSeconds = 9f, LabelSeconds = 8f, LoadSeconds = 12f, CrookedChance = 0f, ClerkPrintSeconds = 4f, JamChance = 0f, JamStep = 0f, EndlessPaper = true, NoCartonSeconds = 2f, TableStart = 4, TruckLimitSeconds = Vector4.zero, SoloStaff = FullStaff };
            demo.ShiftTrucks = new[] { Vector4.one * 100000f };
            for (int i = 0; i < demo.PrintSeconds.Length; i++) demo.PrintSeconds[i] = Vector4.one * 5f;
            return demo;
        }

        private static int Row(int shift, int length) => Mathf.Clamp(shift - 1, 0, length - 1);
        public int Orders(int shift) => OrdersPerTruck[Row(shift, OrdersPerTruck.Length)];
        public int Loafers(int crew) => crew > 1 ? MaxLoafers.y : MaxLoafers.x;
        // 이 근무에 올 트럭. sent: 지금까지 보낸 상자
        public int Goal(int shift, int crew, int sent)
        {
            int column = Mathf.Clamp(crew, 1, 4) - 1;
            float goal = ShiftTrucks[Row(shift, ShiftTrucks.Length)][column];
            if (shift >= MoreTrucksFrom)
                for (int i = 0; i < MoreTrucks.Length && i < MoreTrucksOver.Length; i++) if (sent > MoreTrucksOver[i][column]) goal = MoreTrucks[i][column];
            return Mathf.RoundToInt(goal);
        }
        public float TruckLimit(int crew) => TruckLimitSeconds[Mathf.Clamp(crew, 1, 4) - 1];
        public float PrintGap(int shift, int crew) => PrintSeconds[Row(shift, PrintSeconds.Length)][Mathf.Clamp(crew, 1, 4) - 1];
    }
}
