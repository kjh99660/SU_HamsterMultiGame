namespace Assets.Scripts
{
    // 사물함 한 칸(SYS-11). 든 것은 SimThing(Place = Locker, Slot = 사물함 번호)이다.
    public sealed class SimLocker
    {
        public bool Open;     // 빠루로 땄다. 다음 쉬는 시간까지 열려 있다
        public bool Had;      // 이번 쉬는 시간에 물건이 들어 있었다. 다음에는 고르지 않는다
    }
}
