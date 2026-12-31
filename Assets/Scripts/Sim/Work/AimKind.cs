namespace Assets.Scripts
{
    // 조준점이 닿은 것.
    public enum AimKind
    {
        None,
        Thing,     // 집을 수 있는 것
        Printer,   // 송장을 뗀다
        RailIn,    // 레일에 올린다
        Label,     // 상자에 송장을 붙인다(타이밍 바)
        Table,     // 포장 테이블의 자리(Lane)
        CartonPile, PaperPile, WrapPile,   // 박스 더미, 인쇄 종이 더미, 뽁뽁이. 한 묶음을 집거나 도로 놓는다
        Trash,     // 든 송장을 모두 버린다
        Truck,     // 짐칸에 싣는다
        Card,      // 출근 카드를 찍는다(누르고 있기)
        Vendor,    // 자판기에서 캔을 뽑는다
        Cigar,     // AI가 문 담배를 뺏는다
        Locker,    // 사물함을 빠루로 딴다(누르고 있기)
        Boss,      // 흡연장 아저씨의 담배를 뺏으려고 한다
        Bus,       // 퇴근 버스의 문. 자루를 싣거나 탄다
        Loot,      // 열린 사물함에서 꺼낸다
        Counter,   // 식당 배식대. 식판을 받는다
        Meal,      // 먹고 있는 AI의 식판을 뺏는다(Lane이 AI 번호)
        Forklift,  // 마당의 지게차에 탄다
        BusCab,    // 쉬는 시간에 버스를 몰거나 승객으로 탄다. 퇴근 버스는 Bus다
        Terminal,  // 송장 기계의 자판. 글을 쳐서 송장을 뽑는다(P-225)
        Barn,      // 곡식창고의 문을 빠루로 딴다(누르고 있기)
        Feed,      // 든 해바라기씨를 AI에게 먹인다(Lane이 AI 번호)
        Magazine,  // 남은 용지 안내
        Upgrade,   // 쉬는 시간의 검수기, 포장 테이블, 강화 컴퓨터. Lane이 SimPanel이다(P-251, P-267)
    }
}
