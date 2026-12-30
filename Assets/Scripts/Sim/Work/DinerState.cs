namespace Assets.Scripts
{
    // 점심시간에 식당에 온 AI의 상태(SYS-13 3번, 14번, 21번)
    public enum DinerState
    {
        None,      // 점심시간이 아니다
        Coming,    // 식당으로 달려가거나 자리로 돌아가는 중. 제 식판은 아직 없다
        Eating,    // 자리에 앉아 먹는다
        Crying,    // 식판을 잃고 운다
        Hiding,    // 싸우는 동안 식탁 밑에 숨었다. 맞지 않는다
    }
}
