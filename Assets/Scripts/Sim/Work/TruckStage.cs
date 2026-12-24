namespace Assets.Scripts
{
    // 트럭 한 대의 진행(SYS-09 §5).
    public enum TruckStage
    {
        Loading,   // 문이 열려 있다
        Horn,      // 다 실려 경적을 울린다
        Closing,   // 문이 닫히는 중
        Jammed,    // 상자가 걸려 문이 다시 열렸다
        Left,      // 떠났다. 시간이 지나면 이 자리에 다음 트럭이 선다
    }
}
