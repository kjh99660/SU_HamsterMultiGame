namespace Assets.Scripts
{
    public enum WorkerJob
    {
        None,
        Find,      // 더미의 물건 → 레일
        Post,      // 인쇄기나 바닥의 송장 → 게시판
        Label,     // 게시판의 송장 → 상자
        Load,      // 상자 → 트럭
    }
}
