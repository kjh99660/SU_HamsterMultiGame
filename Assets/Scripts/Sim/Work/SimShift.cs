using System.Collections.Generic;

namespace Assets.Scripts
{
    public sealed class SimShift
    {
        public ShiftPhase Phase;
        public int Number = 1;             // 몇 번째 근무(1~8)
        public float TimeLeft;             // Working의 남은 초
        public float Timer;                // Ready, Clearing의 남은 초
        public int Goal, Sent;             // 보낼 트럭, 보낸 트럭
        public bool Called;                // 카드를 다 찍었다. 보스와 싸우는 중이면 끝날 때까지 기다린다(P-162)
        public int Crew;                   // 이 근무를 시작할 때의 인원. 송장 간격과 목표가 이 수를 따른다(P-136)
        public int Arrived;                // 이번 근무에 온 트럭 수
        public float PrintTimer;           // 다음 송장까지
        public float RailCooldown;         // 다음 상자가 나올 수 있을 때까지
        public List<float> Refills = new List<float>();   // 천장에서 떨어질 물건들의 남은 초
        public int DaySent, DayGoal;       // 하루 동안 더한 수
    }
}
