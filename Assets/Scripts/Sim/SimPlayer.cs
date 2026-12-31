using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    public sealed class SimPlayer
    {
        public int Id;
        public Vector3 Position;          // 발 위치
        public float YawDeg, PitchDeg;    // Unity 기준. pitch는 아래가 +
        public bool Attack;               // 주 행동을 누르고 있다(마지막 입력)
        public bool InteractHeld;         // E를 누르고 있다(마지막 입력)
        public int Held = -1;             // 앞발에 든 것(SimThing.Id). 한 번에 하나다(P-106)
        public List<int> Papers = new List<int>();   // Held와 함께 든 나머지. 송장은 Held까지 모두 5장이고(P-231), 물건과 상자는 물건 들기 단계만큼이다(P-269). 모두 Held와 같은 종류다
        public int LabelBox = -1, LabelPaper = -1;   // 송장을 붙이고 있는 상자와 송장(P-236). 아니면 -1
        public float LabelGauge, LabelTime, LabelZone, LabelWide, LabelWait;   // 게이지(%), 바늘이 움직인 초, 성공 구역의 왼쪽과 폭(0~1), 다음에 누를 수 있을 때까지
        public int LabelRound;            // 성공 구역을 새로 정한 횟수. 화면이 본 구역과 같은지 볼 때 쓴다
        public int Pocket = -1;           // 조끼 주머니에서 다음에 꺼낼 것(SimThing.Id)
        public List<int> Pockets = new List<int>();   // 주머니의 나머지 칸. 맨 뒤가 Pocket 다음이다. 칸은 한 칸에서 시작한다(P-106, P-269)
        public float Drinking;            // 캔을 다 마실 때까지 남은 초
        public float Eating;              // 식판을 다 먹을 때까지 남은 초
        public float Rice;                // 얼굴에 밥풀이 붙어 있는 남은 초(SYS-13 30번)
        public float Coffee, Drunk, DrunkAge;   // 커피와 술의 남은 초, 술이 오른 뒤 지난 초
        public bool Sneakers;             // 운동화를 신었다. 다음 근무가 끝날 때까지다(SYS-11)
        public int PryLocker = -1;        // 빠루로 따고 있는 사물함. 곡식창고의 문은 BarnSystem.Door다
        public float PryHold;             // 따고 있던 초
        public float Cigar;               // 뺏은 담배가 꺼질 때까지 남은 초
        public HamsterStyle Style;        // 꾸민 모습. 조끼는 겹치지 않게 판이 정한다(P-107)
        public bool Carded;               // 이번 쉬는 시간에 출근 카드를 찍었다
        public float CardHold;            // 카드 기계를 누르고 있던 초. 음수면 찍은 뒤 아직 떼지 않았다
        public bool AttackWas;            // 지난 틱에 주 행동을 누르고 있었다
        public int DigThing = -1;         // 지금 앞발로 파내는 물건의 번호. 멈추면 -1
        public float DigTime;             // 같은 물건을 연속으로 파낸 초
        public float SlapWait, SlapWindow; // 다음 싸대기까지, 2타가 이어지는 남은 초
        public int Hits;                  // 보스에게 맞은 횟수(SYS-12 34번)
        public float HitCalm;             // 마지막으로 맞은 뒤 지난 초
        public bool Out;                  // 기절했다. 동료가 깨우거나 싸움이 끝날 때까지 누워 있다
        public int WakeSlaps;             // 기절한 뒤 동료에게 맞은 싸대기
        public float Cough, Shield;       // 콜록거리는, 깨어난 뒤 맞지 않는 남은 초
        public float Stun, Down, Safe;    // 휘청이는, 넘어져 있는, 다시 넘어지지 않는 남은 초
        public bool Typing;               // 창을 열어 두었다: 송장 입력(P-225)이나 쉬는 시간의 강화 창
        public SimPanel Panel;            // 열어 둔 창. Typing이 켜져 있을 때만 뜻이 있다
        public bool Seated;               // 퇴근 버스에 앉아 있다
        public bool Driving;              // 지게차나 버스를 타고 있다. 몸은 판이 옮긴다
        public int BusSeat = -1;          // 쉬는 시간의 버스에서 앉은 자리. 0이 운전석, 안 탔으면 -1(BusSystem)
        public int Cargo = -1;            // 짐칸에 탄 채 실려 간 트럭이 서 있던 자리(0~2). 아니면 -1(P-262). 그동안 Driving도 켜진다
        public float CargoTime;           // 실려 간 뒤 지난 초
        public byte Drive;                // 운전하려고 누르고 있는 키(ForkliftSystem.Forward 등, 마지막 입력)
        public int Falls, Slaps, Thefts;  // 하루 동안 넘어진, 때린, 훔친 횟수(SYS-16 §6)
        public Vector3 LastPosition, Velocity;   // 부딪힌 세기를 볼 때 쓴다. 다른 화면의 걷고 달리는 동작도 이 속도를 따른다
        public List<Vector3> Steps = new List<Vector3>();   // 최근 몇 틱 동안 움직인 거리(SlapSystem.Pace)
        public bool Present = true;       // 판에 있다. 나간 플레이어의 자리는 false다(다음에 들어오는 사람이 쓴다)
        public string Token;              // 이 자리의 참가 토큰(GameNetworkSystem.SessionToken). 다시 접속하면 같은 자리를 돌려준다
        public bool Saved;                // 저장한 게임에 있던 사람의 자리. 같은 토큰으로 들어오면 주머니와 기록을 돌려준다. 다른 빈자리가 없으면 새 사람이 쓴다
        public float ReserveTimer;        // 연결이 끊겨 자리를 맡아 두는 남은 초. 0보다 크면 같은 토큰만 이 자리에 들어온다
    }
}
