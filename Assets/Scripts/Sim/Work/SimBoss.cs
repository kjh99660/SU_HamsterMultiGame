using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 흡연장의 담배 피는 아저씨(SYS-12 16~45번)
    public sealed class SimBoss
    {
        public BossStage Stage;
        public Vector3 Position;
        public float YawDeg;
        public int Hp, MaxHp;             // 남은, 처음의 싸대기 수. 화면에 보이지 않는다
        public int Crew = 1;              // 싸움을 시작할 때의 인원. 체력, 간격, 기절하는 횟수가 이 수를 따른다
        public bool Won;                  // 플레이어가 이겼다. 다음 점심시간이 지날 때까지 다시 싸우지 않는다(Q-66)
        public bool Lost;                 // 이번 쉬는 시간에 플레이어가 졌다
        public bool Helps;                // 다음 근무에 트럭 싣기를 돕는다
        public BossAttack Attack;
        public int TargetA = -1, TargetB = -1;   // 노린 플레이어
        public Vector3 AimA, AimB;        // Smoke: 연기의 가운데
        public float Clock, Gap;          // 앞 공격의 동작을 시작한 뒤 지난 초, 다음 동작까지의 초
        public float Timer;               // Windup, Attack: 지난 초
        public int Shots;                 // Attack: 때리거나 분 횟수
        public float Empty, Alone;        // 흡연장 안에 깨어 있는 사람이 없는 초, 모두 기절한 초
        public float Calm;                // 싸움이 끝난 뒤 AI가 돌아올 때까지 남은 초
        public float Flinch;              // 다시 싸우지 않을 때 맞았다. 움츠리거나 콧방귀를 뀌는 남은 초
        public List<BossHazard> Hazards = new List<BossHazard>();
        public int NextHazard;

        public bool Fighting => Stage == BossStage.Walk || Stage == BossStage.Windup || Stage == BossStage.Attack;
        public bool Here => Stage != BossStage.Away;
    }
}
