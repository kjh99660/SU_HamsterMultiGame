using System.Collections.Generic;

namespace Assets.Scripts
{
    public sealed class SimShift
    {
        public ShiftPhase Phase;
        public int Number = 1;             // 몇 번째 근무. 엔딩 목표의 씨앗을 모을 때까지 이어진다(P-258). 0: 여럿이 할 때 첫 근무를 기다리는 시간(P-224)
        public float TimeLeft;             // Working의 남은 초
        public float Timer;                // Ready, Clearing의 남은 초. Ride: 지난 초
        public int Goal, Sent;             // 근무 동안 올 트럭, 다 채워 보낸 트럭
        public List<int> Loads = new List<int>();   // 온 트럭마다 실은 상자 수. 서 있는 트럭은 실을 때마다 바뀌고, 떠나거나 종이 울리면 굳는다(P-264, P-265)
        public int Boxes
        {
            get
            {
                int sum = 0;
                foreach (int load in Loads) sum += load;
                return sum;
            }
        }
        public int Earned;                 // 이 근무에서 받은 해바라기씨(정수로 늘어난 만큼). 종이 울릴 때 정해진다
        public bool Met => Sent * 4 >= Arrived * 3;   // 온 트럭의 4분의 3 이상을 다 채워 보냈다(P-263). 종이 울린 뒤에는 바뀌지 않는다(P-220)
        public bool Called;                // 카드를 다 찍었다. 보스와 싸우는 중이면 끝날 때까지 기다린다(P-162)
        public int Crew;                   // 이 근무를 시작할 때의 인원. 송장 간격과 목표가 이 수를 따른다(P-136)
        public int Arrived;                // 이번 근무에 온 트럭 수
        public float PrintTimer;           // 파랑 AI가 송장을 치러 가기까지 남은 초. 누가 송장을 뽑으면 다시 센다(P-225)
        public float RailCooldown;         // 다음 물건이 나올 수 있을 때까지
        public bool RailBroken;            // 검수기가 고장 났다. 플레이어가 때리거나 물건을 던지면 고쳐진다(P-233)
        public int RailPassed, RailHits;   // 마지막으로 고친 뒤 나간 물건과 못 고친 횟수. 고장 날 확률과 고칠 확률이 이 수로 오른다
        public float NoCarton;             // 테이블에 박스가 없는 채로 지난 초
        public List<float> Refills = new List<float>();   // 천장에서 떨어질 물건들의 남은 초
        public bool Lunch;                 // 점심시간. Phase는 Break다(SYS-13 1번)
        public float LunchTime;            // 점심시간이 된 뒤 지난 초
        public bool Leaving;               // 퇴근 시간. Phase는 Break이고, 카드 대신 자루를 싣고 버스에 탄다(SYS-16 17번)
        public bool Loaded;                // 해바라기씨 자루가 버스에 실렸다
        public float Bell;                 // 방장이 버스에 앉아 E를 누르고 있던 초
        public int DaySent;                // 지금까지 다 채워 보낸 트럭
        public List<int> GoldenTrucks = new List<int>();   // 금색 주문이 나올 트럭의 차례(SimTruck.Index, P-267)
        public int Golden;                 // 실어 보낸 황금 상자
        public int Woken;                  // 때려 깨우고 수당을 받은 햄스터
        public int EarlySeeds;             // 빠른 퇴근 수당으로 받은 씨앗. 종이 울릴 때 정해진다
    }
}
