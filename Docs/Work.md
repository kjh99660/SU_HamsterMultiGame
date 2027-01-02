# 근무

기획 원본은 노션 SYS-09(규칙), DATA-03·DATA-04(수치), LV-01(자리)이다. 규칙 번호는 SYS-09의 번호다.

## 구조

판(`GameSim`)이 규칙을 계산하고 화면은 읽기만 한다. 물건이 멈출 자리와 무너지는 것도 판이 계산하고, 구르는 모습만 화면이 만든다(P-199). Unity 물리는 쓰지 않는다.

| 코드 | 맡은 일 |
| --- | --- |
| `Sim/Work/WorkTuning.cs` | 수치. `1_Game`의 Game > GameSession > Tuning에서 바꾼다 |
| `Sim/Work/WorkMap.cs` | 규칙이 쓰는 자리와 막는 것 |
| `Sim/Work/ShiftSystem.cs` | 준비 → 근무 → 치우기 → 쉬는 시간, 출근 카드 |
| `UI/InvoiceTyping.cs`, `UI/GoodsIcon.cs`, `UI/UiCarry.cs`, `UI/Hangul.cs` | 송장 입력 창(P-229): 번호와 이름을 치고 그림을 끌어다 놓는다. 두벌식 한글 엮기. 운영체제의 한글 입력기를 쓰지 않는다 |
| `Sim/Work/OrderSystem.cs` | 주문, 더 필요한 물건의 수(`Need`), 맞는 송장이 있는지(`Papered`, `Match`) |
| `Sim/Work/PrinterSystem.cs` | 인쇄기, 종이, 쓰레기통, 파랑 AI가 뽑는 송장 |
| `Sim/Work/UpgradeSystem.cs`, `UpgradeTable.cs`, `UpgradeKind.cs`, `SimPanel.cs` | 설비, 근무, 내 능력의 강화: 사기와 효과, 가격과 글의 표(SYS-17) |
| `Sim/Work/StaffSystem.cs`, `StaffTask.cs`, `StaffSkill.cs`, `SimApplicant.cs` | 직원의 이름, 고용, 순위 배치, 능력(P-270~P-272) |
| `UI/UpgradePanel.cs`, `Game/UpgradeParts.cs` | 설비를 비추는 강화 창과 가격표, 단계에 따라 바뀌는 부품 |
| `UI/ComputerView.cs` | 강화 컴퓨터의 바탕화면과 창 |
| `Game/ScoreBoard.cs` | 모은 해바라기씨와 목표를 보이는 전광판 |
| `Sim/Work/PackSystem.cs` | 포장 테이블, 박스 묶음, 뽁뽁이, 채울 것의 더미 |
| `Sim/Work/LabelSystem.cs` | 송장 붙이기의 타이밍 바 |
| `Sim/Work/GoodsRules.cs` | 물건의 이름과 취급 주의 |
| `Game/StationModel.cs`, `Game/StockView.cs`, `Game/BreakView.cs` | 새 배치의 기계와 가구, 수가 바뀌는 더미와 박스, 깨지는 모습 |
| `Sim/Work/ThingSystem.cs` | 더미, 던진 물건, 바닥의 상자, 제자리로 돌아오기 |
| `Sim/Work/SawdustLayout.cs`, `Game/SawdustView.cs` | 톱밥 표면과 물건 위치, 파낼 때 걷히는 톱밥과 흩날리는 조각 |
| `Sim/Work/RailSystem.cs`, `Game/RailView.cs` | 검수 레일과 받는 자리, 검수기의 고장과 수리 |
| `Sim/Work/TruckSystem.cs` | 짐칸 쌓기, 문, 출발, 다음 트럭 |
| `Sim/Work/HandSystem.cs`, `AimSystem.cs` | 집기·놓기·던지기, 조준점이 닿은 것 |
| `Sim/Work/SlapSystem.cs` | 싸대기, 휘청임, 넘어짐 |
| `Sim/Work/WorkerSystem.cs`, `WorkGrid.cs` | 직원과 도우미(AI 햄스터)의 일 고르기와 길 찾기 |
| `Sim/Work/ChaseSystem.cs` | 담배 장난, 쫓아와 때리기(SYS-12) |
| `Sim/Work/VendorSystem.cs` | 자판기, 캔, 마시기와 효과(SYS-10). 주머니는 `HandSystem.Pocket` |
| `Sim/Work/LockerSystem.cs` | 빠루의 자리, 사물함 따기와 꺼내기, 들키는 것(SYS-11) |
| `Game/LockerView.cs`, `LootModel.cs` | 사물함의 문과 속, 빠루와 나온 것의 임시 모양 |
| `Sim/Work/BarnSystem.cs`, `Game/BarnView.cs` | 곡식창고의 문과 해바라기씨, AI에게 먹이기, 그 임시 모습(SYS-14) |
| `Sim/Work/BossSystem.cs`, `SimBoss.cs`, `BossHazard.cs` | 흡연장 아저씨와의 싸움, 기절과 깨우기(SYS-12 16~45번) |
| `Game/BossView.cs`, `BossModel.cs` | 아저씨의 임시 모습, 연기와 고리와 꽁초, 연기 속의 시야 |
| `Sim/Work/CafeSystem.cs`, `LadySystem.cs`, `SimLady.cs`, `LadyShot.cs` | 점심시간과 식판, 식당 아주머니가 화나는 것과 싸움(SYS-13) |
| `Game/CafeModel.cs`, `CafeView.cs`, `LadyModel.cs`, `TrayModel.cs` | 식당 방, 점심시간의 모습, 아주머니와 식판의 임시 모양 |
| `Game/MirrorView.cs` | 사물함 방의 큰 거울(P-246) |
| `Game/LockerRoomModel.cs`, `RoomWall.cs` | 사물함 방의 벽, 문, 가구와 장식. 벽을 세우는 것은 식당과 같이 쓴다 |
| `Sim/Work/ForkliftSystem.cs`, `SimForklift.cs`, `SimCar.cs`, `Game/ForkliftView.cs` | 쉬는 시간의 지게차와 포크에 박히는 승용차, 그 임시 모습 |
| `Sim/Work/BusSystem.cs`, `SimBus.cs`, `Slab.cs`, `Game/BusView.cs` | 쉬는 시간의 버스 운전과 승객, 탈것끼리 부딪히는 계산 |
| `Game/RestView.cs` | 자판기의 불, 날아가는 담배, 연기 |
| `Game/WorkView.cs`, `GoodsModel.cs`, `SegmentDigit.cs` | 물건, 트럭, 벽 그림, 종의 모습 |
| `Game/WorkersView.cs`, `HamsterModel.cs` | AI와 다른 플레이어의 임시 모습 |
| `Game/StackGhost.cs` | 짐칸에 놓일 자리 미리보기. `TruckSystem.Plan`을 그대로 그린다 |
| `Game/CartonModel.cs`, `FreightPile.cs` | 골판지 상자의 모습, 짐칸 안쪽의 더미 |
| `Game/TruckModel.cs`, `PawView.cs` | 속이 빈 짐칸과 문·경사판, 내 앞발 |
| `Game/ReceiptHud.cs` | 오른쪽 위의 영수증: 남은 시간, 해바라기씨, 트럭 그림. `WorkHud`가 그린다 |
| `Game/WorkHud.cs` | 주문 목록, 조준점, 이름, 누를 키(임시) |

한 틱의 순서: 참가·입력 → 싸대기·부딪힘 → 담배 → 자판기 → 보스 → 식당 → 아주머니 → 근무 → 지게차 → 버스 → 사물함 → 인쇄기 → 타이밍 바 → AI → 레일 → 포장 테이블 → 물건 → 트럭.

## 던지기

- 마우스 오른쪽을 누르고 있으면 힘이 모이고 떼면 던진다(P-207). 바로 떼면 물건 8m/s, 상자 7m/s이고, 1초를 다 모으면 15m/s, 12m/s다.
- 모으는 것은 내 화면(`GameSession.ThrowCharge`)에만 있다. 던질 때 명령 `Throw:0~100`으로 보낸다. 다른 사람에게는 모으는 모습이 보이지 않는다.

## 쉬는 곳

- 흡연장의 세 마리와 자판기 앞의 한 마리도 `State.Workers`에 있다(`WorkerRole.Smoker`, `Buyer`). 일을 고르지 않고 `StepRest`로 제자리를 지킨다.
- 쫓기는 `WorkerMood`로 센다. 어느 AI나 `ChaseSystem.Anger`를 부르면 쫓아온다. 사물함을 만들 때도 이것을 쓴다.
- 쫓는 AI는 `WorkGrid`의 칸이 있는 곳까지만 간다: 센터 안과 건물 위쪽·오른쪽·왼쪽 마당(z 25까지). 버스 둘레는 어림해 막았다.
- 커피와 술의 남은 초는 판에 있고, 빨라지고 비틀거리는 것은 `GameSession.WorkInput`이 내 몸에 적용한다. 커피로 빨라진 만큼 `NetMoveGuard`의 한도도 늘어난다.
- 개발자 모드: F9를 누르면 다음에 뽑는 캔이 소주다(방장만).

## 빠루와 사물함

- 쉬는 시간이 시작될 때(`LockerSystem.BeginBreak`) 빠루가 센터 안의 다섯 자리 가운데 하나와 밖의 네 자리 가운데 하나에 놓이고(P-218, 지난번과 다른 자리), 사물함 서너 칸에 물건이 생긴다. 물건은 `ThingPlace.Locker`인 `SimThing`이고 `Slot`이 사물함 번호다.
- 맞아서 놓친 빠루는 구르지 않고 보는 쪽의 발 앞, 손이 닿는 바닥에 떨어진다(P-217, `HandSystem.LayCrowbar`).
- 빠루의 흰 테두리는 `Game/OutlineShell.cs`다. 각 부품을 조금 키워 뒷면만 그린다. 멀수록 두껍게 해서 화면에서 늘 두 픽셀쯤이다.
- 따는 것은 `SimPlayer.PryHold`로 센다. 문의 떨림과 게이지가 이 값을 읽는다.
- 문을 따는 중이거나 `SimThing.Stolen`인 것을 손에 들고 있으면 도둑이다. AI가 0.5초 보면 `ChaseSystem.Anger`를 부른다. 주머니에 넣은 것은 보이지 않는다.
- 빠루에 맞은 플레이어는 사건 `PlayerFlung`을 받아 `PlayerController.Fling`이 날린다. AI는 `WorkerSystem.StepFling`이 옮긴다.
- 씬의 사물함은 속이 찬 상자라서 `LockerView`가 실행할 때 속이 빈 칸으로 바꿔 그린다. 씬을 다시 만들지 않아도 된다.

## 곡식창고와 해바라기씨(SYS-14)

- 자리는 `WorkMap.Barn` 둘레의 값이다(LV-01, 건물 왼쪽 마당). 건물은 실행할 때 `BarnView`가 만들므로 씬을 다시 만들지 않아도 된다. 벽은 `WorkMap.BarnWalls`(`Solids`에 들어간다), 닫힌 문은 `GameState.BarnOpen`을 보고 조준과 던진 물건을 따로 막는다.
- 쉬는 시간이 시작될 때(`BarnSystem.BeginBreak`) 문이 닫히고 씨앗이 `State.PlayerCount`개 놓인다. 씨앗은 `LootKind.Seed`이고 창고 안에서는 `ThingPlace.Barn`이다. 닫힐 때 안에 있던 사람은 문 앞으로 옮긴다(기획서에 없어서 AI가 정했다).
- 문 따기, 꺼내기, 들키기는 `LockerSystem`이 사물함과 함께 맡는다. 창고 문을 따는 중이면 `SimPlayer.PryLocker`가 `BarnSystem.Door`다.
- 먹이기는 `AimKind.Feed`와 `BarnSystem.Feed`다. 안 먹는 까닭은 `BarnSystem.Why`가 정하고 화면의 안내도 이것을 읽는다. 쫓아오는 중인 AI도 안 먹는다(AI가 정했다).
- 효과는 `SimWorker.Boost`(남은 초)다. 걷기와 집고 놓기는 `BoostRate`배, 다음 일까지 기다리는 시간은 `BoostWait`배다. 놀던 AI는 바로 일하고, 빠른 동안 놀지 않는다. 근무마다 한 번(`Fed`)이고 근무가 끝나면 지워진다.
- `WorkGrid`를 왼쪽 마당까지 넓혔다. AI는 셔터 앞에서 트럭 앞을 돌아 창고로 간다. 쉬는 시간에 자리를 옮길 때 20번에 한 번(`BarnVisit`) 창고 앞에 선다.
- 소리는 있던 파일의 높낮이를 바꿔 쓴다(`EventSounds`).

## 흡연장 보스

- 아저씨는 `State.Boss`에 있다. 싸우는 아저씨는 AI 목록에 없고, 쉬는 시간에만 `Idle`로 서 있다. 싸우는 자리는 `WorkMap.Den`이다. 누구와 싸우든 싸움이 이어지는 동안에는 모두의 체력이 저절로 차지 않는다. 빠루 한 대는 싸대기 세 대다(`WorkTuning.CrowbarHits`, 아주머니도 같다).
- 맞은 횟수는 `SimPlayer.Hits`, 기절은 `Out`이다. 기절한 동안 `Down`을 1로 붙잡아 두어서 넘어진 사람을 다루는 코드가 그대로 듣는다. 식당 아주머니도 같은 칸과 `BossSystem.Hit`, `Wake`, `Lift`를 쓴다. 식당 안에 있는 사람(`WorkMap.InCafe`)은 흡연장 싸움에서 세지 않는다.
- 공격은 `BossHazard`로 남는다(연기, 고리, 꽁초). 화면은 `Id`로 이어서 그린다.
- 이긴 기록(`SimBoss.Won`, `SimLady.Won`)은 엔딩까지 남고 다시 싸우지 않는다. 진 아저씨와 아주머니는 도우미(`SimWorker.Helper`, `HelperKind`)로 AI 목록에 들어가 엔딩까지 일한다(`WorkerSystem.CallHelpers`). 처음 1순위는 아저씨가 싣기, 아주머니가 포장이고, 강화 컴퓨터에서 직원처럼 순위를 바꾸고 능력을 올린다. 직원 12마리에는 세지 않는다.
- 도우미는 무슨 일이든 하나에 14초이고, 다음 일까지 아저씨는 18초, 아주머니는 8초 쉰다(`HelperSeconds`, `UncleWait`, `LadyWait`). 놀지 않으므로 집중력은 올리지 못한다. 이긴 쉬는 시간의 남은 동안과, 아주머니가 배식하는 점심시간에는 `SimWorker.Away`로 판에서 빠져 있다.
- 지면 판이 사람을 입구로 옮긴다(사건 `PlayerMoved`). 화면이 몸을 순간이동시킨다.
- 연기 속의 시야: `BossView`가 `GameLook.Smother`로 안개를 짙게 하고 `WorkHud`가 화면을 뿌옇게 덮는다.
- 개발자 모드: F7을 누르면 싸움이 시작되고, 누를 때마다 체력이 2/3, 1/3, 0이 된다(방장만).
- 내 체력은 싸우는 동안만 왼쪽 아래에 하트로 뜬다(P-247, `Game/HeartsHud.cs`). 하트의 수는 `BossSystem.Health`(기절할 때까지 맞는 횟수, `WorkTuning.FaintHits`)이고, 싸움이 끝나면 3초 뒤에 사라진다. 아홉 개가 넘으면 줄을 나눈다. 식당에서도 같다. 보스의 체력은 보이지 않는다(P-121).

## 지게차와 버스

- 털기: 왼쪽 Shift를 누르고 있으면 `WorkTuning.ForkliftShakeSeconds`마다 맨 앞에 박힌 차부터 하나씩 앞으로 튕겨 나간다(`ForkliftSystem.ShakeOff`). 튕긴 차는 `SimCar.Slip`으로 미끄러지다 서고, 다시 박을 수 있다.
- 포크: 운전하며 Space를 누르고 있으면 `WorkTuning.ForkHeight`까지 오르고, 떼면 멈춘다(P-174, `ForkliftSystem.MoveForks`). Shift는 박힌 차가 있으면 털기, 없으면 포크 내리기다. 박힌 차는 박힌 높이(`SimCar.Hang`)에서 포크가 더 오른 만큼 들린다. 포크가 1.2m보다 높으면 주차된 차에 박히지 않고 지붕 위로 지나가다가 몸통이 막힌다. 1.1m보다 높으면 사람도 치지 않는다. 기획의 Shift(내리기)와 털기가 겹쳐서 이렇게 나눴다.
- 버스: 쉬는 시간에 E로 탄다. 먼저 탄 사람이 운전석(`SimPlayer.BusSeat` 0), 다음 사람은 승객이다. 안에 서 있던 사람은 버스가 움직이면 앉는다. 승용차는 밀쳐 내고, 벽과 지게차에는 막히고, 치인 사람은 날아간다.
- 퇴근 시간(`SimShift.Leaving`)에는 버스를 몰 수 없다. `CommuteHome`이 정류장의 버스를 쓰기 때문이다. 쉬는 시간이 끝나면 정류장으로 돌아간다(`BusView.Park`). 정류장을 옮기면 `WorkMap.BusSpot`을 고친다.
- 쉬는 시간(`ShiftPhase.Break`)에만 센터 앞마당(`WorkMap.ForkliftSpot`)에 있다. 쉬는 시간이 시작되거나 끝나면 지게차와 차가 모두 제자리로 돌아가고, 타고 있던 사람은 내려진다.
- E로 타고 E로 내린다. 타면 든 것을 놓는다. 걷기와 달리 움직임은 판이 계산한다: 화면은 누른 WASD(`SimPlayer.Drive`)만 보내고, 몸은 `ForkliftView`가 자리에 앉힌다.
- 앞으로 달려 주차된 승용차를 박으면 포크에 박혀(`SimCar.Stuck`) 털어 내거나 쉬는 시간이 끝날 때까지 같이 움직인다. 세 대까지고(`WorkTuning.ForkliftCars`), 그 뒤의 차는 벽처럼 막는다.
- 차는 씬의 `Sedan`을 그대로 옮긴다. 주차 자리를 옮기면 `WorkMap.CarSpots`를, 마당의 벽이나 큰 물건을 옮기면 `WorkMap.YardSolids`를 함께 고친다. 차를 못 찾으면 콘솔에 경고가 나온다.
- 달리는 지게차에 치인 플레이어와 AI는 날아가 넘어진다.
- 수치(속도, 도는 빠르기, 박히는 수)와 치이는 규칙은 기획서에 없어서 AI가 정했다.

## 식당(SYS-13)

- 점심시간은 근무 세 번마다의 쉬는 시간이다(`WorkTuning.LunchShift`). `Phase`는 `Break`이고 `SimShift.Lunch`가 켜진다. 방은 늘 있고, 아주머니와 배식은 점심시간에만 있다.
- 직원이 식당의 자리 10개에 차례로 앉아 먹고(`SimWorker.Seat`, `CafeSystem.Seat`), 남는 자리는 일하지 않는 햄스터(`WorkerRole.Filler`)가 채운다. 자리보다 많은 직원은 앉지 않는다. 12초 안에 못 오면 앉은 채로 나타난다(`SimWorker.Meal`). 밖에는 `WorkerRole.Guest` 3마리가 돌아다니고, 근무가 시작되면 목록에서 빠진다.
- 식판은 `ThingType.Tray`이고 담긴 것은 `SimThing.Meal`이다. 배식대에서 받거나 AI에게서 뺏는다. 마우스 왼쪽으로 4초 동안 먹고, 던지거나 맞으면 엎어진다. 배식대에서 받은 식판을 엎는 것은 세지 않는다.
- AI의 식판을 뺏거나 엎은 것이 합쳐서 5개면 싸운다(`LadySystem.Anger`). 배식대 너머로 때리거나 던져 맞혀도 하나로 센다.
- 싸우는 동안 문은 안에 있는 사람의 화면에서만 막힌다(`CafeModel.Gate`). 밖에서는 들어올 수 있다.
- 솥뚜껑으로 막을 때는 때린 자리가 앞쪽 180도면 튕긴다. 던진 것도 같다.
- 지면 기절한 사람만 문 밖에서 깨어난다. 주머니는 잃지 않고, 다시 싸울 수 있다. 이기면 엔딩까지 다시 싸우지 않는다.
- 개발자 모드: F5는 바로 점심시간으로 간다. 점심시간의 F7은 아주머니에게 쓴다(방장만).

## 올라가기와 거울

- 공중에서 앞으로 갈 때 발보다 0.85m까지 높은 평평한 턱이 있으면 기어오른다(P-245, `PlayerController.TryClimb`). 걸어서는 오르지 않고, 해바라기씨 자루를 안으면 뛰지 못한다. AI는 오르지 않는다.
- 설비의 벽은 보이는 높이와 같다(`StationModel`). 종이와 박스 더미는 남은 만큼만 높고, 위에 사람이 있으면 다시 차도 비킬 때까지 낮은 채로 둔다. 쓰레기통은 못 올라간다.
- 도는 레일 위에 서면 초속 3m로 실려 간다(`WorkMap.BeltAt`, `WorkTuning.BeltSpeed`).
- 접힌 박스는 끈을 풀어(`SimThing.Loose`) 한 장씩 놓는다(P-244). 장수는 `SimThing.Count`다.
- 거울은 거울 뒤로 뒤집은 눈에서 거울 테두리만큼 내다본 그림이다. 내 몸은 레이어 30에 두고 거울 카메라에만 보이고, 1인칭 앞발은 레이어 29라 거울에 안 보인다. 손에 든 것은 거울을 그리는 동안만 앞발의 자리로 옮긴다. 거울 앞 14m 안에서 볼 때만 그린다.
- 거울 유리도 레이어 29다. 유리가 거울 카메라에 보이면 그리고 있는 그림을 스스로 읽게 되어, 그 프레임이 오류 없이 버려지고 거울이 굳는다.
- 거울 카메라는 레트로 효과가 없는 렌더러(0번)로 HDR 그림에 그린다. 효과는 게임 카메라가 거울까지 그릴 때 한 번만 걸린다. 투영 행렬을 바꾸면 `nearClipPlane`, `farClipPlane`도 같은 값으로 맞춘다.
- 위쪽 벽의 사물함 두 칸(12번 아저씨, 13번 아주머니, `WorkMap.HelperLockerX`)은 도우미의 것이다. 이기기 전에는 잠겨 있어 빠루로도 열지 못하고(`LockerSystem.Sealed`), 이기면 열린다. 씬에 없고 `LockerView`가 만든다. 자리는 초안이다.
- 사물함 자리는 벽으로 막은 방이다. 문은 왼쪽 벽 아래쪽(z 3.5~4.9)에 있고 늘 열려 있다. 벽이 AI의 눈을 가리므로 방 밖에서는 도둑질을 보지 못한다.

## 퇴근

- 여럿이 하는 판은 첫 근무 앞에도 쉬는 시간이 있다(`ShiftSystem.WaitForCards`, `Shift.Number` 0, P-224). 모두 출근 카드를 찍으면 첫 근무가 시작된다. 혼자 하면 예전처럼 바로 시작한다.
- 근무의 수는 정해져 있지 않다. 근무가 끝났을 때 가지고 있는 해바라기씨(`GameState.TeamSeeds`)가 10,000개 이상이면 퇴근한다(`UpgradeTable.EndingSeeds`, `ShiftSystem.Finished`). 목표는 인원과 상관없다. 전광판은 가진 씨앗과 목표를 보인다.
- 목표를 채운 근무 뒤는 `SimShift.Leaving`인 쉬는 시간이다(`HomeSystem`). 장난은 그대로 칠 수 있고 출근 카드만 안 된다. 노을 조명은 `Game/SkyClock.cs`가 켠다.
- 해바라기씨 자루(`ThingType.Sack`, 높이는 `SimThing.Size`)를 버스 문까지 안고 가서 싣고, 모두 앉으면(`SimPlayer.Seated`) `ShiftPhase.Ride`가 된다. 방장이 앉아서 E를 1초 누르면 안 앉은 사람이 있어도 떠난다.
- 버스 장면은 `Game/CommuteHome.cs`, 카메라는 `HomeStage.cs`, 하루의 기록은 `DayRecordView.cs`, 소리는 `Audio/HomeSounds.cs`다. 장면의 시간을 바꾸면 `HomeSystem.ReadySeconds`도 맞춘다.
- 센 횟수는 `SimPlayer.Falls`, `Slaps`, `Thefts`다.
- 아직 없는 것: 큰 자루가 버스 문에 끼는 것(SYS-16 21번), 버스 안에서 둘러보고 옆자리 때리기(29번).
- 쉬는 시간, 점심시간, 퇴근 시간이 시작되면 판 전체를 저장하고(`GameSession.Autosave`, `Game/GameSave.cs`, P-136), 퇴근 버스가 떠나면 지운다. 파일은 방을 연 사람의 컴퓨터에 하나다(`persistentDataPath/game.sav`). 이어서 하기는 `GameSim.Resume`이다. 방장은 출근 카드 기계 앞에 서고, 함께 일하던 친구는 같은 컴퓨터로 들어오면 주머니에 든 것과 기록을 돌려받는다(`SimPlayer.Saved`). 다음 근무부터 지금 인원에 맞춘다.
- `GameState` 아래에 칸을 더하면 저절로 저장된다. 옛 저장에 없는 칸은 기본값이 된다. 칸의 이름을 바꾸면 `[FormerlySavedAs]`를 붙여야 옛 저장을 읽는다. 맵의 자판기, 사물함, 차의 수가 달라지면 옛 저장은 열지 않는다(`GameSave.Fits`). 강화와 직원이 없던 때의 저장은 `GameSim.Resume`이 맞춘다. 이미 있던 테이블 칸은 산 것으로 치고, 보낸 상자는 보낸 트럭 × 3으로 셈하며, AI에게 이름과 순위를 준다. 도우미의 사물함이 없던 저장에는 두 칸을 더하고, 산 수(`Purchases`)를 세지 않던 저장은 강화와 능력의 단계, 10마리보다 많은 직원으로 어림한다.

## 짐칸 계산

- 안쪽은 폭 2.45m, 깊이 5.4m, 높이 2.5m다(P-205). 바닥 높이 0.78m까지 경사판으로 걸어 올라간다.
- 안쪽 3.8m는 다른 센터의 상자 더미가 막고 있어 1.6m만 쓴다(P-215). 바닥에 3줄 × 2줄이고 3층까지 18개다. 막는 깊이는 `WorkMap.PileDepth` 하나로 바꾼다. 규칙은 더미의 앞면을 평면(`WorkMap.BedEnd`)으로 보고, 들쭉날쭉한 모습은 `Game/FreightPile.cs`가 트럭마다 다르게 그린다.
- 빨강 AI가 삐뚤게 걸치는 상자는 문쪽 바닥의 빈 곳, 없으면 다른 상자 위에 놓인다(P-221, `TruckSystem.FindCrooked`).
- 종이 울리면 `TruckSystem.CountClosing`이 경적을 울리거나 문을 닫던 트럭을 바로 보낸 것으로 세고, 그 뒤에는 `SimShift.Met`이 바뀌지 않는다(P-220). `Met`은 온 트럭(`Arrived`)의 4분의 3 이상을 다 채워 보냈다는 뜻이다(P-263). 근무가 일찍 끝나는 기준은 올 트럭(`Goal`)이 덜 찬 것까지 모두 떠났을 때다(`TruckSystem.AllGone`). 종소리(`Shift_End`, `Shift_End_Low`)와 AI의 모습(`HamsterModel.Feel`)이 이 값을 따른다.
- 두 번째 근무부터 문쪽에 다른 센터 상자가 1~2개 실려 온다(P-216, `WorkTuning.FreightFrom`, `MaxFreight`). `SimThing.Home`이 실려 온 트럭의 번호다. 옮기고 던지고 위에 쌓을 수 있지만 주문으로 세지 않는다.
- 다른 센터 상자는 트럭과 경사판을 벗어나면 `TruckSystem.BringBack`이 짐칸으로 돌려보낸다. 문 밖으로 던지면 문턱에서 안으로 튕긴다. 문 밖으로 삐져나오면 우리 상자처럼 문에 걸린다.
- 상자는 앞뒤·좌우 아무 데나 놓이고 3층까지 쌓인다. 놓을 때 겹치면 0.24m 안에서 가까운 빈 곳으로 맞춘다.
- 위 상자의 가운데나 마주 보는 두 모서리를 아래 상자가 받치지 못하면 짐칸 바닥으로 무너진다. 아래 상자를 빼도 같다.
- 문 밖으로 삐져나온 상자가 있으면 문이 걸린다.
- 던져 넣은 상자는 멈춘 자리에 굴러온 각도로 선다. 번호가 다르면 밖으로 나온다.
- 짐칸에 놓인 상자만 플레이어를 막는다(`WorkView`의 BoxCollider). 규칙은 이 판정을 쓰지 않는다.
- 문이 닫히는 짐칸 안의 플레이어는 경사판 앞으로 밀려난다.

## 싸대기와 넘어짐

- `SlapSystem`이 맞는 사람과 AI, 달리다 부딪힌 사람을 정한다. 내 몸은 내 화면이 움직이므로 밀리는 거리를 사건(`PlayerHit`, `PlayerFell`)으로 받아 `PlayerController.Knock`이 민다.
- 던진 물건과 상자에 맞아도 휘청인다. AI가 떨어뜨린 것은 1초 뒤 다시 줍는다.

## 주문과 트럭의 수

- 트럭 한 대에 주문 3개다(`WorkTuning.OrdersPerTruck`). 보낼 트럭은 근무와 인원에 따라 `WorkTuning.ShiftTrucks`에 적혀 있다. 9번째 근무부터는(`MoreTrucksFrom`) 지금까지 보낸 상자가 `MoreTrucksOver`의 수를 넘으면 `MoreTrucks`만큼 온다. 단골 트럭은 따로 더한다.
- 트럭마다 제한 시간이 있다(P-261, `WorkTuning.TruckLimitSeconds`, 임시값: 몇 명이든 450초). 근무 중에만 줄고(`SimTruck.TimeLeft`), 다 되면 걸린 상자를 밀어내고 덜 찬 채로 떠난다(`TruckSystem.TimeUp`). 덜 찬 트럭은 `Sent`에 세지 않는다. 0이면 제한이 없다(시작 화면의 배경).
- 떠나기 30초 전부터(`TruckSoonSeconds`) 트럭이 떨리고 비상등이 깜빡이며, 주문 목록의 그 줄 뒤에서 빨간 띠가 짧아진다(P-262, `TruckSystem.Soon`).
- 못 싣고 남은 상자의 번호는 `SimThing.Number`에 남는다. 번호가 같은 다음 트럭의 주문과 맞으면 다시 쓰고(`OrderSystem.Reuse`), 안 맞으면 센터에 남는다.
- 문이 닫힌 짐칸에 남은 플레이어는 실려 간다(P-262, `TruckSystem.RideOff`, `SimPlayer.Cargo`). 문이 닫히는 동안에는 걸어 나올 수 있고, 문 밑에 서 있으면 경사판 앞으로 밀려난다. `WorkTuning.CargoSeconds`(10초, 임시값) 뒤 같은 자리에 온 다음 트럭의 경사판 위에서 굴러 나와 넘어진다. 더 올 트럭이 없거나 근무가 끝나면 셔터 앞이다. 그동안 `Driving`이 켜져 아무것도 못 하고, 판 위치는 `WorkMap.OnTheRoad`다. 손에 든 것은 돌아와 넘어질 때 떨어뜨린다. AI는 짐칸에 들어가지 않아 실려 가지 않는다. 데구루루 소리는 아직 없어 `Box_Drop`을 쓴다.
- 근무를 시작할 때 서 있는 세 대는 1번 자리부터 30초 간격으로 제한 시간이 끝난다(Q-65의 5번, 2026-12-31 사용자 선택. 간격은 임시값, `TruckStaggerSeconds`). 1번이 기본 시간이고 2번은 30초, 3번은 60초를 더 기다린다.
- 종이 울리면 해바라기씨를 받는다(P-264): 실은 상자 × 1 + 다 채운 트럭 × 2(`WorkTuning.SeedsPerBox`, `SeedsPerFullTruck`). 덜 찬 트럭의 상자와, 종이 울릴 때 서 있던 트럭에 실린 상자도 센다(`SimShift.Boxes`, 서 있던 트럭은 Q-66의 초안). 받은 수는 `SimShift.Earned`, 팀이 모은 수는 `GameState.TeamSeeds`다(P-266). 근무 강화로 더 받는 씨앗(일찍 끝낸 몫, 황금 상자, 깨우기)도 `Earned`에 들어가고, 영수증에서는 마지막 트럭에서 나온다.
- 이렇게 번 씨앗은 지금까지 산 수(`GameState.Purchases`: 강화와 능력의 한 단계, 고용 한 마리가 모두 하나)만큼 늘어난다. 하나에 1~4명일 때 4.20, 3.90, 2.80, 2.55%이고 더하기로 늘어난다(`UpgradeTable.PurchaseBonus`, `UpgradeSystem.Earn`). 소수 둘째 자리까지 쌓고(`SeedCents`) 화면에는 정수만 보인다.
- 오른쪽 위의 영수증(`ReceiptHud`, P-249, P-265)은 트럭마다 실은 수(`SimShift.Loads`, 온 순서)를 그린다. 상자가 빠지면 그림도 줄어든다. 아직 안 온 트럭은 흐리다. 종이 울리면 치우는 동안(`ClearSeconds`) 트럭 그림에서 씨앗이 나와 씨앗 수로 날아간다. 날아가는 씨앗은 120개까지만 그리고, 더 벌면 하나가 여러 개를 나른다. `ClearSeconds`를 4초보다 짧게 하면 `ReceiptHud`의 시간도 줄인다. 쉬는 시간에는 씨앗만 남는다. 씨앗이 쏟아지는 소리는 아직 없다. 개발자 모드로 근무를 끝내면(F10) 모두 채운 만큼 받는다.
- 송장이 없어도 주문에 있는 물건은 검수 레일이 받는다. 이미 검수를 지나 포장되고 있는 수는 뺀다(`OrderSystem.Need`).
- 벽의 트럭 그림은 7칸이 넘으면 `WorkView.MorePictures`가 위로 한 줄씩 늘린다(21칸까지).

## 강화(SYS-17)

- 쉬는 시간에 인쇄기, 검수기, 포장 테이블, 강화 컴퓨터를 조준하고 E를 누르면 창이 열린다(`UpgradeSystem.Open`, `SimPlayer.Typing`과 `Panel`). 멀어지거나 근무가 시작되면 닫힌다.
- 가격과 효과의 글은 `UpgradeTable` 한 곳에 있다. 가격은 몇 명이든 같다(`_crowd`로 배수를 줄 수 있다). 씬의 Tuning에 저장되지 않는다.
- 사는 명령은 보고 있던 단계를 함께 보낸다(`GameSim.UpgradeAction`). 두 사람이 같이 눌러도 한 번만 산다.
- 새 강화를 더하는 순서: `UpgradeKind` → `UpgradeTable`(가격, 이름, 효과, 창) → 값을 쓰는 규칙이 `_sim.Upgrades`에서 읽기 → 설비라면 `UpgradeParts.Point`에 부품 자리. `UpgradeKind`의 순서는 저장에 쓰이므로 `Count` 앞에만 더한다.
- 들기와 주머니를 올리면 손에 겹쳐 든 것은 `SimPlayer.Papers`, 주머니의 나머지 칸은 `Pockets`에 있다.
- 내 능력의 스태미나는 기획이 정해지지 않아(Q-58) 없다.
- 기획서에 없어서 AI가 정한 값: 송장 붙이기 구역의 배율(1, 1.12, 1.24, 1.4), 깨우기 수당은 한 마리에 1개, 황금 상자는 앞쪽 3분의 2의 트럭에만.

## 직원(P-270~P-272)

- 직원은 `SimWorker.Name`이 있는 AI다(`StaffSystem.Hired`). 혼자 하면 3마리(찾기, 포장, 싣기), 방이면 0마리로 시작하고(`WorkTuning.SoloStaff`, `RoomStaff`), 12마리까지 고용한다. 시작 화면의 배경은 10마리다. 10마리보다 적으면 쉬는 시간에 일하지 않는 햄스터가 빈자리를 채우고(`WorkerSystem.FillSeats`), 근무가 시작되면 사라진다. 이름은 컴퓨터와 사물함에서만 보인다(P-102).
- 업무의 순위(`Ranks`)가 할 일을 정한다. 1순위에 할 일이 없으면 2순위로 가고, 0(X)은 하지 않는다. 보호모의 색(`Role`)은 1순위 업무를 따른다. 두 업무가 같은 순위를 갖지 못한다. 겹치면 서로 바꾼다.
- 지원자 4마리는 쉬는 시간마다 새로 뽑는다(`GameState.Applicants`). 누구나 16개이고 처음 능력은 모두 0단계다. 새 직원은 빈자리를 채우던 햄스터의 자리를 이어받는다. 근무가 바뀌면 `Id`가 밀릴 수 있다. 그래서 `Id`를 오래 기억하지 않는다. 오래 기억할 때는 `Name`을 쓴다.
- 능력(`Skills`)은 한 단계에 20%씩 빨라진다. 찾기와 뽑기는 일하는 시간과 쉬는 틈을 함께 줄이고, 포장과 싣기는 일하는 시간만 줄인다. 집중력만 가격이 따로다. 집중력은 놀기 시작할 확률을 15, 12, 9, 6%로 줄인다.
- 주인 없는 사물함은 빈 채로 열려 있고, 고용하면 닫히고 이름표가 붙는다.

## 톱밥에서 물건 찾기

- 포장 물품 7종은 기존의 1.3배 크기로 보인다. 더미 8곳에 7개씩, 사이 바닥에 14개가 놓인다. 각 더미의 위쪽 한 자리는 보충될 때도 깊게 묻힌다.
- 빈손으로 묻힌 자리를 조준하고 마우스 왼쪽 버튼을 1.1초간 누르면 양 앞발로 세 번 파낸다. 중간에 손을 떼거나 시선을 돌려도 이미 파낸 양은 남는다. 다른 플레이어가 이어서 파거나 함께 팔 수 있다.
- 다 파내면 이름이 나타나고 E로 집는다. 나머지 물건 62개는 바로 집을 수 있다. AI는 파낸 물건과 노출된 물건부터 찾는다.
- `SimThing.Cover`는 남은 톱밥의 비율이다. `SlapSystem`이 같은 좌클릭을 파기와 공격 중 한 곳으로 보낸다. `SawdustLayout`은 FBX 표면의 높이를 25cm 간격으로 기록해 조준과 낙하에 쓰고, 화면에서는 같은 모델의 실제 경사에 물건을 놓는다.

## 새 포장 흐름(P-228~P-241)

- 순서: 인쇄기에서 송장 뽑기 → 더미에서 물건 찾기 → 검수 레일 → 받는 자리 → 포장 테이블(박스, 물건, 뽁뽁이, 송장) → 트럭. 게시판과 자동 포장은 없다.
- 배치는 `WorkMap`에 있고, 기계와 가구는 실행할 때 `StationModel`이 놓는다. 씬에 남은 예전 인쇄기, 게시판, 레일은 그때 지운다. 자리를 옮기면 `WorkMap`(`Solids` 포함), `WorkGrid.Build`, `StationModel`을 함께 고친다.
- 송장은 주문 번호가 아니라 '몇 번 트럭의 무엇'(`SimThing.Number`, `Kind`, `Good`)을 갖는다. 그래서 지금 주문에 없어도 나중에 쓸 수 있고 다음 근무까지 남는다. 주문 칸의 종이 표시는 맞는 송장의 수를 그때그때 센다.
- 검수를 지난 물건은 `Checked`다. `WorkTuning.MustInspect`가 켜져 있으면 이런 물건만 박스에 들어간다(기획서에 없어서 AI가 정했다). 끄면 레일을 건너뛸 수 있다.
- 취급 주의 물건(우유, 포도, 물통)과 뽁뽁이 없는 그 상자는 던지면 20%로 깨진다(`WorkTuning.SmashChance`). 던질 때 한 번 정하고(`SimThing.Brittle`) 처음 닿을 때 깨진다. 맞아서 떨어뜨린 것은 깨지지 않는다.
- 타이밍 바는 누른 순간의 바늘 자리를 명령(`Tap:구역:자리`)에 담아 보낸다. 멀티에서 늦게 도착해도 본 대로 맞는다.
- 고장은 물건이 받는 자리로 나간 뒤에 정한다(5%에서 3%씩). 고칠 확률은 `FixChance`, `FixStep`이다. F6은 바로 고장 낸다.
- 바뀐 값은 새 이름의 칸에 넣었다. 씬에 저장된 예전 값이 덮어쓰지 않게 하려는 것이다.
- 소리는 있던 파일의 높낮이를 바꿔 쓴다(`EventSounds`).

## 실패한 까닭과 맞은 기계

- 하려던 일이 안 되면 규칙이 `GameSim.Fail(플레이어, FailReason)`을 부르고, 그 사람의 화면에만 까닭이 2.2초 보인다(`WorkHud.DrawFail`, 글은 `FailText`). 새 까닭은 `FailReason`과 `FailText`에 함께 더한다.
- 레일이나 트럭이 뱉은 것은 올리거나 던진 사람(`SimThing.Thrower`)에게 알린다. AI가 한 일은 알리지 않는다.
- 앞에 맞을 햄스터가 없을 때 검수기, 인쇄기, 자판기를 때리면 기계가 커졌다가 돌아온다(`SlapSystem.HitMachine`, `MachineView`). 고장 난 검수기만 고쳐지고 나머지는 모습뿐이다.

## AI 햄스터

- 파랑의 순서: 송장 붙이기(11초) → 박스 묶음 가져오기(박스 없이 14초) → 포장(20초) → 송장 뽑기(20초, `PrintSeconds` 동안 아무도 안 뽑았을 때). 치는 중에는 비키지 않고, 맞으면 밀려나 10초 동안 돌아오지 않는다. 종이 채우기와 검수기 고치기는 하지 않는다.
- 노랑(찾기), 파랑(포장과 인쇄), 빨강(싣기). 처음에는 `WorkTuning.SoloStaff`대로 나뉘고, 그 뒤에는 강화 컴퓨터에서 매긴 순위를 따른다(P-271). 근무마다 저절로 바뀌지 않는다.
- 일 하나의 시간(능력을 올리면 준다)에서 걷는 시간을 뺀 나머지를 집고 놓는 데 쓴다. 다음 일까지 기다리는 시간도 정해져 있다.
- 플레이어가 주문 물건을 먼저 집으면 다른 일을 고른다. 들고 있던 물건은 더미로 돌려놓는다.
- 쉬는 시간에는 네 번에 한 번 마당으로 나갔다가, 근무가 시작되면 뛰어 들어온다.
- 쉬는 시간이 되면 45초 안에 한 번, 그 뒤 70~110초마다 자기 사물함(`SimWorker.Locker`)에 가서 4~6.5초 뒤적인다(`WorkerSystem.StepLocker`, `WorkTuning.LockerFirst`, `LockerAgain`, `LockerLook`). 문은 보이기만 열리고 `SimLocker.Open`은 바뀌지 않아 물건은 그대로 빠루로 따야 한다. 점심시간에는 식당에 있으므로 가지 않는다.
- 길은 센터 안과 마당 일부를 0.4m 칸으로 나눠 찾는다. 맵의 물건을 옮기면 `WorkGrid.Build`도 고친다.
- 노는 AI(`SimWorker.Loaf`)는 번호에 따라 졸거나(Z 말풍선) 춤춘다(음표 말풍선). `HamsterModel.Idle`이 그린다(P-209). 일 하나를 끝낼 때 15% 확률(집중력을 올리면 준다)로 놀기 시작하고, 혼자일 때 2마리, 여럿일 때 3마리까지다. 맞으면 바로 일하고 30초 동안 쉬지 않는다(P-113, `WorkerSystem.Rouse`). 아무도 때리지 않으면 50초쯤 뒤에 스스로 일한다.
- 다음 일을 기다리는 AI는 맡은 일터를 돌아다니며 뒤적인다(`StepChore`). 보이기만 하고 일하는 양은 늘지 않는다.
- 빨강은 15%를 비뚤게 놓고, 문에 걸린 상자는 플레이어가 고친다.

## 아직 없는 것

- 근무 시작 때의 AI 시범(P-135), 작은 전투 화면(SYS-12 46~49번)
- 근무 중 새 사람 들어오기 막기(P-136), 끊긴 사람이 자리에서 조는 것(P-182). 지금은 언제든 들어오고, 끊기면 든 것을 떨어뜨리고 사라진다.
- 상자를 밀면 벽에서 멈추고 플레이어는 상자를 지나간다.
- 참가자가 트럭이 들어올 자리에 서 있으면 밀려난 위치를 호스트가 한 번 거절할 수 있다.
