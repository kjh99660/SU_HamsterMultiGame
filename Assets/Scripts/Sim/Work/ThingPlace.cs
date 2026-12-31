namespace Assets.Scripts
{
    // 물건·상자·송장이 지금 어디에 있는지.
    public enum ThingPlace
    {
        Floor,     // 바닥(다른 상자 위도 포함)에 멈춰 있다
        Pile,      // 더미의 자리(Slot)에 있다
        Held,      // 플레이어(Holder)가 들고 있다
        Toss,      // 정해진 자리(Position)로 움직이는 중. 끝나면 Next가 된다
        Fly,       // 던져서 날거나 구르는 중(Velocity)
        Printer,   // 인쇄기에 매달린 송장
        Tray,      // 받는 자리(Slot)에 놓인 검수한 물건
        Table,     // 포장 테이블의 자리(Slot)에 놓인 상자
        Rail,      // 레일 위. Timer가 남은 초
        Truck,     // 짐칸 안. Truck이 트럭 번호(Serial)
        Pocket,    // 플레이어(Holder)의 조끼 주머니에 있다
        Locker,    // 사물함(Slot) 안에 있다
        Barn,      // 곡식창고 안의 자루 위에 놓인 해바라기씨
        Printing,  // 입에서 나오는 중인 송장. 끝나야 Printer로 바뀐다
    }
}
