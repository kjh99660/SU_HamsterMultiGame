namespace Assets.Scripts
{
    // 자판기 한 대(SYS-10 §5)
    public sealed class SimVendor
    {
        public float Wait;    // 다시 뽑을 수 있을 때까지. 0보다 크면 불이 꺼져 있다
        public float Out;     // 캔이 굴러 나올 때까지
    }
}
