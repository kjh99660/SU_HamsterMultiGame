namespace Assets.Scripts
{
    // 송장 한 장 = 물건 하나 = 상자 하나(P-103).
    public sealed class SimOrder
    {
        public int Id;            // 나온 순서
        public GoodsKind Kind;
        public int Truck;         // SimTruck.Serial
        public OrderStage Stage;
        public bool Boxed;        // 게시판에 공지하기 전인데 물건이 먼저 상자가 됐다(P-227). 공지하면 바로 Packed가 된다
    }
}
