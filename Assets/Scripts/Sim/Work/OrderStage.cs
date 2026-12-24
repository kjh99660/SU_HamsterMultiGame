namespace Assets.Scripts
{
    // 주문 하나의 진행(SYS-09 §5).
    public enum OrderStage
    {
        Printed,   // 송장이 나왔다. 화면 주문 목록은 빈 칸
        Posted,    // 게시판에 공지했다. 물건을 찾는다
        Packed,    // 상자가 되어 송장을 기다린다
        Labeled,   // 상자에 송장을 붙였다
        Loaded,    // 번호가 맞는 짐칸에 실렸다
    }
}
