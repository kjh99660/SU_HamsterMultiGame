namespace Assets.Scripts
{
    public enum ThingType
    {
        Goods,     // 포장하기 전의 물건. 던질 수 있다
        Box,       // 레일에서 나온 상자
        Invoice,   // 송장
        Can,       // 자판기의 캔. 속은 SimThing.Drink
        Crowbar,   // 빠루. 맵에 하나다(SYS-11)
        Loot,      // 사물함에서 나온 것. 무엇인지는 SimThing.Loot
    }
}
