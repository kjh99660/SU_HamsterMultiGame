namespace Assets.Scripts
{
    public enum WorkerJob
    {
        None,
        Find,      // 더미의 물건 → 검수 레일
        Type,      // 인쇄기에서 송장을 쳐서 뽑는다. 들고 나르는 것이 없다(P-237)
        Pack,      // 받는 자리의 물건 → 포장 테이블의 빈 박스
        Label,     // 인쇄기나 바닥의 송장 → 테이블의 상자
        Fetch,     // 박스 더미 → 포장 테이블(86번)
        Load,      // 상자 → 트럭
    }
}
