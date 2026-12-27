namespace Assets.Scripts
{
    // 중계 서버로 여는 방(NetOnlineRoom)의 진행.
    public enum NetOnlineStatus
    {
        None,      // 쓰지 않는다
        Working,   // 방을 여는 중이거나 호스트로 가는 길을 찾는 중
        Ready,     // 길을 구했다(TakeRoute)
        Failed,    // 못 했다(FailKey)
    }
}
