namespace Assets.Scripts
{
    // 주문 하나의 진행(SYS-09 §5).
    public enum OrderStage
    {
        Requested, // 트럭이 기다린다. 송장 기계의 목록에 있고, 글을 치면 송장이 나온다(P-225)
        Printed,   // 송장이 나왔다
        Posted,    // 게시판에 공지했다. 물건을 찾는다
        Packed,    // 상자가 되어 송장을 기다린다
        Labeled,   // 상자에 송장을 붙였다
        Loaded,    // 번호가 맞는 짐칸에 실렸다
    }
}
