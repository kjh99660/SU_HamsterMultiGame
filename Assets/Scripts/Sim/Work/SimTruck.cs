namespace Assets.Scripts
{
    public sealed class SimTruck
    {
        public int Serial;        // 이번 근무에 온 순서. 작을수록 먼저 왔다
        public int Lane;          // 자리 0~2. 송장에 적히는 번호는 Lane + 1
        public TruckStage Stage;
        public float Timer;       // 지금 단계의 남은 초
        public bool Counted;      // 종이 울릴 때 이미 보낸 것으로 셌다. 문을 마저 닫고 떠난다
        public int Printed;       // 이 트럭의 주문 수. 들어올 때 모두 정해진다(P-227)
    }
}
