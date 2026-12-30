namespace Assets.Scripts
{
    // 식당 아주머니의 상태(SYS-13 §5)
    public enum LadyStage
    {
        Away,      // 점심시간이 아니라 없다
        Serving,   // 배식대 안쪽에서 국을 젓는다
        Leap,      // 싸움: 배식대를 뛰어넘어 나온다
        Walk,      // 싸움: 노린 사람 쪽으로 걷는다
        Windup,    // 싸움: 공격을 알리는 동작
        Guard,     // 싸움: 솥뚜껑을 들고 막는다
        Return,    // 싸움이 끝나 배식대로 뛰어 돌아간다
    }
}
