namespace Assets.Scripts
{
    public enum SimEventType
    {
        PlayerJoined,       // PlayerId = 들어온 플레이어, Key = 참가 토큰, To = 출발 자리, Amount = 바라보는 각도
        PlayerLeft,         // PlayerId = 나간 플레이어, To = 나간 자리
        PlayerDisconnected, // PlayerId = 연결이 끊긴 플레이어, Amount = 자리를 맡아 두는 초
        PlayerReturned,     // PlayerId = 같은 자리로 돌아온 플레이어, Key = 참가 토큰
        PlayerAction,       // PlayerId = 명령을 보낸 플레이어, Key = 할 일(SimCommandType.Action)
        // 근무(SYS-09). 물건의 일은 Id = SimThing.Id, To = 그 자리. 트럭의 일은 Id = 자리(0~2)
        ActionFailed,       // 하려던 일이 안 됐다. PlayerId = 하려던 사람, Amount = FailReason
        MachineHit,         // 기계를 때렸다. Id = 기계(SlapSystem.ScannerMachine 등), Amount = 고장 난 것을 고치려고 때렸으면 1
        ThingPicked,
        ThingDropped,
        ThingThrown,
        InvoicePrinted,
        PrinterEmpty,       // 종이가 없어 헛돌았다
        PrinterFilled,      // 종이를 넣었다
        InvoiceTrashed,     // 송장을 버렸다
        InvoiceStepped,     // 바닥의 송장을 밟아 미끄러졌다
        BoxLabeled,
        LabelRefused,       // 송장이 붙지 않고 미끄러졌다
        LabelHit,           // 타이밍 바를 맞혔다
        LabelMissed,
        LabelDropped,       // 게이지가 0이 되어 송장이 떨어졌다
        RailAccepted,
        RailRejected,       // 레일이 뱉었다
        GoodsInspected,     // 검수가 끝나 받는 자리로 나왔다
        RailBroke,          // 검수기가 고장 났다
        RailStruck,         // 때렸지만 못 고쳤다
        RailFixed,          // PlayerId = 고친 사람
        CartonUntied,       // PlayerId = 박스 묶음의 끈을 푼 사람(AI면 -1)
        CartonOpened,       // 박스가 펴졌다
        PlayerBounced,      // 펴지는 박스에 튕겼다. To = 밀리는 거리와 방향
        GoodsPacked,        // 물건이 박스에 들어갔다
        WrapAdded,
        GoodsBroke,         // 취급 주의 물건이 깨졌다. Amount = GoodsKind, To = 그 자리
        BoxLoaded,
        TruckRejected,      // 번호가 다른 것을 뱉었다
        StackFell,          // 짐칸에서 무너졌다
        FreightReturned,    // 다른 센터 상자를 트럭 밖으로 빼려다 짐칸으로 돌아갔다. PlayerId = 빼려던 사람(없으면 -1)
        TruckArrived,
        TruckHorn,
        TruckClosing,
        TruckJammed,
        TruckLeft,
        TruckSoon,          // 제한 시간이 얼마 안 남았다(P-262). Id = 자리
        Slapped,            // PlayerId = 때린 사람, Amount = 왼손 -1, 오른손 1
        PlayerHit,          // PlayerId = 휘청인 사람, To = 밀리는 거리와 방향
        PlayerFell,         // PlayerId = 넘어진 사람, To = 밀리는 거리와 방향
        WorkerSlapped,      // 쫓아온 AI가 팔을 휘둘렀다. Id = AI 번호
        CigarStolen,        // PlayerId = 뺏은 사람, Id = AI 번호
        CigarFlew,          // To = 떠난 자리, Amount = 날아가는 방향(도)
        VendorPressed,      // Id = 자판기 번호
        VendorClicked,      // 불이 꺼진 자판기를 눌렀다
        DrinkStarted,
        DrinkFinished,
        PocketUsed,         // 주머니에 넣거나 꺼냈다
        WorkerHit,          // Id = AI 번호, Amount = 넘어졌으면 1
        CrowbarSwung,       // PlayerId = 휘두른 사람, Amount = 맞았으면 1
        PlayerFlung,        // PlayerId = 빠루에 맞아 날아가는 사람, To = 날아가는 거리와 방향
        LockerOpened,       // PlayerId = 딴 사람, Id = 사물함 번호
        LootTaken,          // PlayerId = 꺼낸 사람, Amount = LootKind
        BossStarted,        // 흡연장 아저씨와의 싸움이 시작됐다
        BossSnubbed,        // 다시 싸우지 않는다. Amount = 오늘 이겼으면 1(움츠린다), 졌으면 0(콧방귀)
        BossHurt,           // Amount = 싸대기로 센 수
        BossAttacked,       // Id = BossAttack
        BossSlapped,        // PlayerId = 노린 사람(헛손질이면 -1), Amount = 왼손 -1, 오른손 1
        BossBeaten,         // 이겼다
        BossTriumphed,      // 졌다
        PlayerCoughed,
        PlayerHopped,       // 꽁초를 밟았다. Amount = 뛰어오르는 높이
        PlayerFainted,      // 기절했다. To = 밀리는 거리와 방향
        PlayerWoke,
        PlayerRodeOff,      // 짐칸에 탄 채 트럭이 떠났다(P-262). Id = 트럭 자리
        PlayerRodeBack,     // 실려 갔다가 굴러 나온다. To = 자리, Amount = 바라보는 각도. 바로 뒤에 PlayerFell이 온다
        PlayerMoved,        // 판이 몸을 옮겼다. To = 자리, Amount = 바라보는 각도
        LunchStarted,
        TraySnatched,       // PlayerId = 뺏은 사람, Id = AI 번호
        TraySpilled,        // 식판이 엎어졌다
        EatStarted,
        EatFinished,
        LadyBanged,         // 아주머니가 화나 국자로 배식대를 친다. Amount = 건드린 식판의 수
        LadyStarted,        // 아주머니와의 싸움이 시작됐다
        LadyReady,          // 공격을 알리는 동작. PlayerId = 노린 사람, Id = LadyAttack
        LadyAttacked,       // Id = LadyAttack
        LadyBlocked,        // 솥뚜껑에 막혔다
        LadyHurt,           // Amount = 싸대기로 센 수
        LadyShotGone,       // 날아가던 식판이나 국자가 사라졌다. Id = LadyAttack
        TrayBounced,
        LadyBeaten,         // 이겼다
        LadyTriumphed,      // 졌다
        ForkliftMounted,    // PlayerId = 지게차에 탄 사람
        ForkliftLeft,       // PlayerId = 내린 사람, To = 내려선 자리
        ForkliftBumped,     // 지게차가 벽이나 물건에 부딪혔다. PlayerId = 운전하던 사람, Amount = 빠르기(m/s), To = 부딪힌 자리
        CarSkewered,        // 차가 지게차에 박혔다. PlayerId = 운전하던 사람, Id = 차 번호, Amount = 빠르기(m/s), To = 포크 끝
        CarShaken,          // 박혀 있던 차를 털어 냈다. PlayerId = 운전하던 사람, Id = 차 번호, To = 차가 있던 자리
        CarKnocked,         // 차가 버스나 미끄러지는 차에 밀렸다. Id = 차 번호, Amount = 빠르기(m/s), To = 차의 자리
        BusMounted,         // PlayerId = 쉬는 시간에 버스에 탄 사람, Id = 자리(0이 운전석)
        BusStepped,         // PlayerId = 쉬는 시간에 버스에서 내린 사람, To = 내려선 자리
        BusBumped,          // 버스가 벽에 부딪혔다. PlayerId = 운전하던 사람, Amount = 빠르기(m/s), To = 부딪힌 자리
        ShiftStarted,
        ShiftEnded,         // 종
        BreakStarted,
        CardStamped,
        HomeTime,           // 퇴근 시간이 됐다. 버스가 경적을 울린다
        SackLoaded,         // PlayerId = 자루를 버스에 실은 사람
        BusBoarded,         // PlayerId = 버스에 앉은 사람
        BusLeft,            // 퇴근 버스가 떠난다
        BarnOpened,         // PlayerId = 곡식창고의 문을 딴 사람, To = 문
        WorkerFed,          // PlayerId = 해바라기씨를 먹인 사람, Id = AI 번호
        WorkerRefused,      // 이미 먹은 AI가 고개를 젓는다. PlayerId = 먹이려던 사람, Id = AI 번호
        WorkerSlowed,       // 해바라기씨의 효과가 끝났다. Id = AI 번호
        PrinterUpgraded,    // Id = UpgradeKind, Amount = 구입한 단계
        StaffHired, StaffTrained, StaffPlaced,   // Id = AI 번호. 고용, 능력(Amount = 단계), 순위 배치(P-270~P-272)
    }
}
