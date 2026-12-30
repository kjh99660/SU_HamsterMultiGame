namespace Assets.Scripts
{
    public enum ThingType
    {
        Goods,     // 포장하기 전의 물건. 던질 수 있다
        Box,       // 물건이 든 상자
        Invoice,   // 송장
        Can,       // 자판기의 캔. 속은 SimThing.Drink
        Crowbar,   // 빠루. 쉬는 시간마다 센터 안과 밖에 하나씩 놓인다(SYS-11)
        Sack,      // 퇴근할 때 버스에 싣는 해바라기씨 자루. 높이는 SimThing.Size
        Loot,      // 사물함에서 나온 것. 무엇인지는 SimThing.Loot
        Carton,    // 접힌 박스. 끈으로 묶인 한 묶음이거나 풀린 낱장(SimThing.Loose)이다. 장수는 SimThing.Count(P-234, P-244)
        PaperPack, // 인쇄 종이 한 덩이(P-230)
        Wrap,      // 뽁뽁이(P-235)
        Tray,      // 점심 식판. 담긴 것은 SimThing.Meal(SYS-13)
    }
}
