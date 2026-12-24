namespace Assets.Scripts
{
    // AI 한 마리의 진행(SYS-09 §5).
    public enum WorkerStage
    {
        Idle,       // 기다리며 근처를 느릿느릿 걷는다
        ToSource,   // 집을 것이 있는 곳으로 간다
        AtSource,   // 집는 중
        ToGoal,     // 들고 간다
        AtGoal,     // 놓는 중
    }
}
