namespace Assets.Scripts
{
    // 씨앗으로 사는 강화(DATA-03). 순서는 저장(GameState.Levels)의 자리이므로 새것은 맨 뒤에 더한다.
    public enum UpgradeKind
    {
        Typewriter, Printer, Mouth, Cabinet,   // 인쇄기: 타자 자동 입력, 빠른 인쇄기, 햄스터 입, 용지함(P-266)
        Inspect, Sturdy, Repair,               // 검수기: 검수 속도, 튼튼한 부품, 쉬운 수리(P-252)
        Table, Tape,                           // 포장 테이블: 탁자, 미리 붙은 테이프(P-253)
        Pay, Early, Golden, Wake, Regular,     // 근무 강화: 두둑한 봉급, 빠른 퇴근 수당, 황금 상자, 깨우기 수당, 단골 트럭(P-263, P-267)
        Stick, Speed, Health, Carry, Pocket,   // 내 능력: 송장 붙이기, 이동 속도, 체력, 물건 들기, 주머니(P-269)
        Count
    }
}
