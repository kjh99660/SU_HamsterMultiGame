using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 일을 돕는 AI 햄스터 한 마리.
    public sealed class SimWorker
    {
        public int Id;
        public WorkerRole Role;
        public int Name = -1;       // 직원의 이름(StaffSystem.Names). 도우미는 StaffSystem.HelperName부터다. 둘 다 아니면 -1. 컴퓨터와 사물함에서만 보인다(P-270)
        public int Locker = -1;     // 자기 사물함. 없으면 -1
        public int[] Ranks = new int[(int)StaffTask.Count];     // 업무마다의 순위 1~4. 0은 하지 않는다(P-271)
        public int[] Skills = new int[(int)StaffSkill.Count];   // 능력마다의 단계 0~3(P-272)
        public WorkerJob Job;
        public WorkerStage Stage;
        public Vector3 Position;
        public float YawDeg;
        public int Held = -1;       // 든 것(SimThing.Id)
        public int Order = -1;      // 맡은 주문
        public int Target = -1;     // 집을 것(SimThing.Id)
        public int Box = -1;        // Label: 송장을 붙일 상자
        public int Lane = -1;       // Load: 트럭 자리. Pack: 테이블 자리
        public float TypeRest;      // 인쇄기에서 밀려나 다시 치러 가지 않는 남은 초(P-237)
        public float Timer;         // Idle: 다음 일까지. AtSource, AtGoal: 남은 초
        public float Stroll;        // Idle: 다음에 자리를 옮길 때까지
        public float Loaf;          // 놀고 있는(졸거나 춤추는) 남은 초. 맞으면 바로 0이 된다(P-113)
        public float Hurry;         // 맞고 정신을 차려 쉬지 않고 일하는 남은 초
        public float Busy;          // Idle: 둘러보는 자리에서 뒤적일 남은 초
        public Vector3 Look;        // Idle: 둘러보는 곳
        public float LockerWait;    // 쉬는 시간: 다음에 자기 사물함을 보러 갈 때까지
        public float LockerTime;    // 쉬는 시간: 사물함 앞에서 뒤적일 남은 초. 가는 동안에도 0보다 크다
        public float HandTime;      // 집고 놓는 데 쓸 초(한쪽)
        public float Travel;        // 이번 길을 걸은 초. 너무 길면 일을 놓는다
        public float Stun, Down, Safe;       // 휘청이는, 넘어져 있는, 다시 넘어지지 않는 남은 초
        public float Panic, PanicRest;       // 놀라 달리는, 다시 놀라지 않는 남은 초
        public Vector3 Fling;                // 빠루에 맞아 날아가는 속도(m/s)
        public float FlingTime;              // 떠 있을 남은 초
        public int Seeing = -1;              // 도둑질을 보고 있는 플레이어(LockerSystem)
        public float SeenFor, TurnWait, TurnTo;   // 본 초. 쉴 때 다음에 고개를 돌릴 때까지, 돌리는 방향
        public Vector3 Moved;                // 지난 틱에 걸은 속도(m/s)
        public bool Smoking;                 // 담배를 물고 있다
        public float Relight;                // 제자리에서 새 담배를 물 때까지
        public WorkerMood Mood;              // 쫓기(ChaseSystem)
        public int Chasing = -1;             // 쫓는 플레이어
        public int Spared = -1;              // 방금 쫓은 플레이어. SparedTime 동안 다시 쫓지 않는다
        public float SparedTime, MoodTimer, Unseen, Stuck, Repath;   // Unseen: 안 보인 초, Stuck: 보이는데 못 간 초
        public Vector3 Spot;                 // 쫓을 때: 마지막으로 본 자리. 자판기 앞의 AI: 걸어갈 곳
        public bool Fed;            // 이번 근무에 해바라기씨를 먹었다. 근무마다 한 번이다(SYS-14)
        public float Chew, Boost;   // 해바라기씨를 볼에 넣느라 멈춘, 빨라져 있는 남은 초
        public DinerState Meal;     // 점심시간의 상태
        public int Seat = -1;       // 점심시간에 앉는 식당 자리. 없으면 -1
        public HelperKind Helper;   // 싸움에서 지고 엔딩까지 일하는 아저씨나 아주머니(P-155)
        public bool Away;           // 도우미가 지금 판에 없다: 이긴 쉬는 시간의 남은 동안, 점심에 배식하는 아주머니. 순위와 능력은 바꿀 수 있다
        public bool Run;            // 트럭의 마지막 상자를 나른다(P-110)
        public List<Vector3> Path = new List<Vector3>();
    }
}
