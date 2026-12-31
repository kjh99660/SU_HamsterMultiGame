namespace Assets.Scripts
{
    // 플레이어가 열어 둔 창(SimPlayer.Typing일 때).
    public enum SimPanel
    {
        Invoice,    // 송장 입력(P-225)
        Printer, Scanner, Table,   // 설비마다 부품 가격표를 보여 주는 업그레이드 창(P-251)
        Computer,   // 강화 컴퓨터(SYS-17)
    }
}
