namespace Assets.Scripts
{
    // 근무와 쉬는 시간의 흐름(SYS-09 §5). 점심시간과 버스 퇴근은 아직 없어 4번째 뒤는 쉬는 시간, 8번째 뒤는 시작 화면으로 대신한다(SYS-09 59번).
    public enum ShiftPhase
    {
        Ready,      // 3초 뒤에 시작한다
        Working,
        Clearing,   // 종이 울리고 치우는 중
        Break,      // 쉬는 시간. 모두 출근 카드를 찍으면 Ready
        DayOver,    // 8번째 근무 뒤에 카드를 찍었다. 화면이 시작 화면으로 돌아간다
    }
}
