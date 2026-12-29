namespace Assets.Scripts
{
    // 포장 테이블의 한 자리(P-234). 물건이 들어가면 박스는 상자(SimThing)가 되어 이 자리에 놓인다.
    public sealed class SimTableSlot
    {
        public bool Open;    // 빈 박스가 펴져 있다
        public bool Wrap;    // 빈 박스에 뽁뽁이를 미리 넣었다
    }
}
