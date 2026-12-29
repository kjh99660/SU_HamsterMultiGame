namespace Assets.Scripts
{
    // 주문 하나의 진행(SYS-09 §5). '송장 있음'은 맞는 송장이 어디엔가 있는지로 그때그때 센다(OrderSystem.Papered).
    public enum OrderStage
    {
        Waiting,   // 트럭이 기다린다. 송장을 뽑고 물건을 찾아 포장한다
        Labeled,   // 상자에 송장을 붙였다
        Loaded,    // 번호가 맞는 짐칸에 실렸다
    }
}
