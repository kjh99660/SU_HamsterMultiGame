namespace Assets.Scripts
{
    public sealed class SimTruck
    {
        public int Serial;        // 이번 근무에 온 순서. 작을수록 먼저 왔다
        public int Index;         // 이번 근무에 몇 번째로 온 트럭인지(0부터). SimShift.Loads의 자리
        public int Lane;          // 자리 0~2. 송장에 적히는 번호는 Lane + 1
        public TruckStage Stage;
        public float Timer;       // 지금 단계의 남은 초
        public float Limit;       // 이 트럭의 제한 시간(초). 0이면 없다(P-261)
        public float TimeLeft;    // 제한 시간의 남은 초. 근무 중에만 준다
        public bool Late;         // 제한 시간이 다 돼 덜 찬 채로 떠난다. 문에 걸리지 않는다
        public bool Counted;      // 종이 울릴 때 이미 보낸 것으로 셌다. 문을 마저 닫고 떠난다
        public int Printed;       // 이 트럭의 주문 수. 들어올 때 모두 정해진다(P-227)
    }
}
