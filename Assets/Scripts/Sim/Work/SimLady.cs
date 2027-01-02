using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 식당 아주머니(SYS-13 15~43번)
    public sealed class SimLady
    {
        public LadyStage Stage;
        public Vector3 Position;
        public float YawDeg;
        public int Anger;                 // 건드린 식판의 수. 5개가 되면 싸운다. 화면에 띄우지 않는다
        public int Hp, MaxHp;             // 남은, 처음의 싸대기 수
        public int Crew = 1;              // 싸움을 시작할 때의 인원
        public bool Won;                  // 플레이어가 이겼다. 엔딩까지 도우미로 일하고 다시 싸우지 않는다
        public LadyAttack Attack, Follow; // 지금 하는 공격, 둘째 사람에게 이어서 할 공격
        public int TargetA = -1, TargetB = -1;
        public Vector3 Aim;               // 동작을 시작할 때 보던 쪽. 식판, 밥주걱, 반찬이 이쪽으로 나간다
        public Vector3 From, To;          // Leap, Return: 뛰어넘는 두 자리
        public float Clock, Gap;          // 앞 공격의 동작을 시작한 뒤 지난 초, 다음 동작까지의 초
        public float Timer;               // 지금 상태가 된 뒤 지난 초
        public float Back;                // Windup: 뒤로 물러날 남은 거리
        public float GuardWait;           // 다음에 막을 때까지 남은 초
        public float Empty;               // 식당 안에 깨어 있는 사람이 없는 초
        public float Clap;                // 이긴 뒤 AI가 박수를 치는 남은 초
        public List<LadyShot> Shots = new List<LadyShot>();
        public int NextShot;

        public bool Fighting => Stage == LadyStage.Leap || Stage == LadyStage.Walk || Stage == LadyStage.Windup || Stage == LadyStage.Guard;
        public bool Here => Stage != LadyStage.Away;
    }
}
