namespace Assets.Scripts
{
    public enum WorkerJob
    {
        None,
        Find,      // 더미의 물건 → 레일
        Type,      // 송장 기계의 자판을 쳐서 송장을 뽑는다. 들고 나르는 것이 없다(P-225)
        Post,      // 인쇄기나 바닥의 송장 → 게시판
        Label,     // 게시판의 송장 → 상자
        Load,      // 상자 → 트럭
    }
}
