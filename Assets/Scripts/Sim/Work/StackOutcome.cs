namespace Assets.Scripts
{
    // 든 것을 짐칸에 놓으면 어떻게 되는지.
    public enum StackOutcome
    {
        Fits,       // 그 자리에 놓인다
        Falls,      // 받쳐 주는 것이 모자라 앞으로 굴러떨어진다
        Rejected,   // 번호가 다르거나 송장이 없거나 상자가 아니다. 튀어나온다
        NoRoom,     // 놓을 자리가 없다. 손에 남는다
    }
}
