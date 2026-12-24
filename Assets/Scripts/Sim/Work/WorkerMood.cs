namespace Assets.Scripts
{
    // AI가 사람을 쫓을 때의 상태(SYS-12 §5). 돌아가는 것은 Calm이고, 제자리로 걷는 것은 WorkerSystem.StepRest가 한다.
    public enum WorkerMood
    {
        Calm,
        Angry,     // 화가 나서 바라본다
        Chase,     // 쫓아간다
        Swing,     // 팔을 들었다. 곧 때린다
    }
}
