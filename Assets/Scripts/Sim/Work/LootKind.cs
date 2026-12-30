namespace Assets.Scripts
{
    // 사물함에서 나오는 것(SYS-11). 운동화 말고는 모두 쓸모없는 잡동사니다.
    public enum LootKind
    {
        Sneakers,      // 꺼내면 바로 신는다. 다음 근무가 끝날 때까지 빨리 달린다
        Sock,
        Photo,
        Resignation,
        Shampoo,
        DryCarrot,     // 사물함에서 고르는 것은 여기까지다(LockerSystem.BeginBreak)
        Seed,          // 곡식창고의 커다란 해바라기씨. 근무 중에 AI에게 먹인다(SYS-14)
    }
}
