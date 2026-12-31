namespace Assets.Scripts
{
    // 송장 한 장 = 물건 하나 = 상자 하나(P-103).
    public sealed class SimOrder
    {
        public int Id;            // 나온 순서
        public GoodsKind Kind;
        public int Truck;         // SimTruck.Serial
        public OrderStage Stage;
        public bool Golden;       // 황금 상자. 실어 보내면 씨앗을 더 받는다(P-267)
    }
}
