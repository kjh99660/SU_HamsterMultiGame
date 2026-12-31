namespace Assets.Scripts
{
    // 직원에게 순위를 매기는 업무(P-271). 순서는 SimWorker.Ranks의 자리다.
    public enum StaffTask
    {
        Find,    // 찾기와 검수기
        Pack,    // 포장하기: 송장 붙이기, 박스 가져오기, 담기
        Print,   // 인쇄하기
        Load,    // 택배 싣기
        Count
    }
}
