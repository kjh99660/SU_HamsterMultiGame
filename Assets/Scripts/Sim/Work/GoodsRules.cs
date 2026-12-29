namespace Assets.Scripts
{
    // 물건의 이름과 취급 주의. 송장의 오타를 판이 가리므로 이름도 여기에 있다.
    public static class GoodsRules
    {
        public static string Name(GoodsKind kind)
        {
            switch (kind)
            {
                case GoodsKind.Carrot: return "당근";
                case GoodsKind.Cheese: return "치즈";
                case GoodsKind.Acorn: return "도토리";
                case GoodsKind.Grape: return "포도";
                case GoodsKind.Milk: return "우유";
                case GoodsKind.WaterBottle: return "물통";
                default: return "톱밥";   // P-240
            }
        }

        // 던지면 깨지는 물건(P-235)
        public static bool Fragile(GoodsKind kind) => kind == GoodsKind.Milk || kind == GoodsKind.Grape || kind == GoodsKind.WaterBottle;

        // 던졌을 때 깨지는 것: 취급 주의 물건, 뽁뽁이가 없는 취급 주의 상자
        public static bool Breaks(SimThing thing) => Fragile(thing.Kind) && (thing.Type == ThingType.Goods || (thing.Type == ThingType.Box && !thing.Wrapped && !thing.Foreign));
    }
}
