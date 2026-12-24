namespace Assets.Scripts
{
    // 흡연장 아저씨의 상태(SYS-12 §5)
    public enum BossStage
    {
        Away,      // 근무 중이라 없다
        Idle,      // 혼자 담배를 피운다
        Walk,      // 싸움: 노린 사람 쪽으로 걷는다
        Windup,    // 싸움: 공격을 알리는 동작
        Attack,    // 싸움: 공격하는 중
        Beaten,    // 졌다. 주저앉아 손수건을 흔든다
    }
}
