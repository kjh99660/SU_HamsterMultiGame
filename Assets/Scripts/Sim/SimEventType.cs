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
        ThingPicked,
        ThingDropped,
        ThingThrown,
        InvoicePrinted,
        InvoicePosted,
        BoxLabeled,
        LabelRefused,       // 물건이 다른 송장이라 붙지 않았다
        RailAccepted,
        RailRejected,       // 레일이 뱉었다
        BoxPacked,          // 상자가 되어 쏟아졌다
        RailBroke,          // 포장 기계가 고장 났다
        RailFixed,          // PlayerId = 때려서 고친 사람
        BoxLoaded,
        TruckRejected,      // 번호가 다른 것을 뱉었다
        StackFell,          // 짐칸에서 무너졌다
        FreightReturned,    // 다른 센터 상자를 트럭 밖으로 빼려다 짐칸으로 돌아갔다. PlayerId = 빼려던 사람(없으면 -1)
        TruckArrived,
        TruckHorn,
        TruckClosing,
        TruckJammed,
        TruckLeft,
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
        PlayerMoved,        // 판이 몸을 옮겼다. To = 자리, Amount = 바라보는 각도
        ShiftStarted,
        ShiftEnded,         // 종
        BreakStarted,
        CardStamped,
        HomeTime,           // 퇴근 시간이 됐다. 버스가 경적을 울린다
        SackLoaded,         // PlayerId = 자루를 버스에 실은 사람
        BusBoarded,         // PlayerId = 버스에 앉은 사람
        BusLeft             // 퇴근 버스가 떠난다
    }
}
