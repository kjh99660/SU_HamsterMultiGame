namespace Assets.Scripts
{
    // 일을 돕는 AI 햄스터의 담당. 보호모 색으로 알린다(P-108).
    public enum WorkerRole
    {
        Finder,    // 노랑: 물건을 찾아 레일에 올린다
        Clerk,     // 파랑: 포장하고, 송장을 붙이고, 아무도 안 뽑으면 송장을 뽑는다(P-237)
        Loader,    // 빨강: 송장이 붙은 상자를 트럭에 싣는다
        Smoker,    // 흡연장에서 담배를 피운다. 일하지 않는다(P-169)
        Buyer,     // 자판기 앞에서 캔을 마신다. 일하지 않는다(P-169)
    }
}
