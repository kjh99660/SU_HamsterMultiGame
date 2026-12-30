namespace Assets.Scripts
{
    // 근무와 쉬는 시간의 흐름(SYS-09 §5). 4번째 뒤는 점심시간이다(Break이면서 SimShift.Lunch). 8번째 뒤는 퇴근 시간이다(Break이면서 SimShift.Leaving).
    public enum ShiftPhase
    {
        Ready,      // 3초 뒤에 시작한다
        Working,
        Clearing,   // 종이 울리고 치우는 중
        Break,      // 쉬는 시간. 모두 출근 카드를 찍으면 Ready
        Ride,       // 퇴근 버스가 떠났다. Timer가 지난 초다. 하루의 기록을 보여 준다(SYS-16 26번)
        DayOver,    // 방장이 기록을 닫았다. 화면이 시작 화면으로 돌아간다
    }
}
