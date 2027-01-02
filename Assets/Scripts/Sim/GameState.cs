using System.Collections.Generic;

namespace Assets.Scripts
{
    // 한 판의 상태(DP D-36). 직렬화할 수 있는 일반 값만 담는다. 바꾸는 곳은 GameSim.Step뿐이다.
    // SimStateCodec이 필드를 리플렉션으로 따라가므로 필드를 더해도 스냅샷·해시 코드는 고치지 않는다(프로토콜 버전은 올린다).
    // 같은 객체를 두 곳에서 가리키지 않는다. 클래스는 sealed로 둔다.
    public sealed class GameState
    {
        public int Seed;
        public int Tick;
        public int PlayerCount;   // 지금 판에 있는 플레이어 수(Present)
        public SimRandom Random;
        public List<SimPlayer> Players = new List<SimPlayer>();
        public SimShift Shift = new SimShift();
        public List<SimTruck> Trucks = new List<SimTruck>();
        public List<SimOrder> Orders = new List<SimOrder>();   // 서 있는 트럭의 주문. 트럭이 떠나면 지운다
        public List<SimThing> Things = new List<SimThing>();   // 물건·상자·송장
        public List<SimWorker> Workers = new List<SimWorker>();   // 일을 돕는 AI 햄스터
        public List<SimApplicant> Applicants = new List<SimApplicant>();   // 이번 쉬는 시간의 지원자(P-270)
        public List<SimVendor> Vendors = new List<SimVendor>();   // 자판기
        public List<SimLocker> Lockers = new List<SimLocker>();   // 사물함
        public List<SimTableSlot> Table = new List<SimTableSlot>();   // 포장 테이블의 네 자리
        public int TeamSeeds;     // 근무로 번 해바라기씨. 팀이 함께 쓰고 엔딩까지 이어진다(P-266). 곡식창고의 씨앗(LootKind.Seed)과는 다르다
        public int SeedCents;     // TeamSeeds의 소수 부분(0~99, 100이 씨앗 하나). 화면에는 정수만 보인다
        public int Purchases;     // 지금까지 산 수: 강화와 능력의 한 단계, 고용 한 마리가 모두 하나다. 버는 씨앗이 이 수만큼 늘어난다
        public int TypewriterLevel, PrinterLevel, CabinetLevel;   // 팀 공용 설비. 근무가 바뀌어도 유지한다
        public int[] Levels = new int[(int)UpgradeKind.Count];   // 나머지 강화의 단계(UpgradeKind). 위의 세 가지는 자기 필드를 쓴다(UpgradeSystem.Level)
        public int BoxesSent;     // 지금까지 실어 보낸 상자. 덜 찬 트럭의 것도 센다. 뒤쪽 근무의 트럭 수가 이 수를 따른다(WorkTuning.Goal)
        public int Sheets;        // 인쇄기에 남은 종이
        public int CartonStock, PaperStock;            // 박스 더미와 인쇄 종이 더미에 남은 묶음
        public float CartonRestock, PaperRestock;      // 다 쓴 더미가 다시 찰 때까지 남은 초
        public int CrowbarRoom = -1, CrowbarYard = -1;   // 이번에 센터 안과 밖에서 빠루가 놓인 자리(WorkMap.CrowbarSpots)
        public bool BarnOpen;     // 곡식창고의 문을 땄다. 다음 쉬는 시간에 닫힌다
        public bool SneakersNext; // 개발자 모드: 다음에 따는 사물함에 운동화가 있다
        public SimBoss Boss = new SimBoss();   // 흡연장 아저씨
        public SimLady Lady = new SimLady();   // 식당 아주머니
        public SimForklift Forklift = new SimForklift();     // 쉬는 시간의 지게차
        public List<SimCar> Cars = new List<SimCar>();       // 주차장의 승용차
        public SimBus Bus = new SimBus();                    // 쉬는 시간에 모는 통근 버스
        public bool SojuNext;     // 개발자 모드: 다음 캔은 소주다(SYS-10 25번)
        public int NextThingId, NextOrderId, NextTruckSerial;
        public List<SimEvent> Events = new List<SimEvent>();   // 이번 틱의 사건. 스냅샷·해시에 넣지 않는다(SimStateCodec)
    }
}
