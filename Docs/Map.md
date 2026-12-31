# 맵과 화면

게임 씬(`1_Game`)은 아트 담당의 맵 씬에서 만든다. 결정 번호는 노션 "햄스터 물류센터" 허브의 번호다.

## 씬을 만드는 법

메뉴 `Hamster > 씬 만들기 (0_Start, 1_Game)`를 누른다. 아트가 맵을 새로 주면 다시 누른다.

- 원본: `Assets/Sunflower/Warehouse/Scenes/SC_ArtTest_Warehouse_Campus.unity`. 읽기만 하고 고치지 않는다.
- `1_Game`에서 손으로 고친 내용은 다시 만들 때 사라진다. 고칠 것은 아트의 맵 씬이나 아래 코드에 한다.
- 지금 품질 단계의 렌더 파이프라인을 `Warehouse_URP`로 바꾼다. 빌드에 아트의 셰이더가 들어가게 하려는 것이다.

| 코드 | 맡은 일 |
| --- | --- |
| `Assets/Editor/HamsterSceneBuilder.cs` | 맵 씬을 열어 확인용 오브젝트를 빼고 카메라·플레이어·세션·문을 더해 `1_Game`으로 저장 |
| `Assets/Editor/HamsterMapLayout.cs` | LV-01 좌표대로 물건, 투명한 벽(`Blockers`), 자리 표시(`Spots`)를 놓기 |
| `Assets/Scripts/Game/GameLook.cs` | 아트의 저해상도 화면과 안팎의 안개. 확인용 `WarehouseLook`을 대신한다 |
| `Assets/Scripts/Game/ShutterView.cs` | 큰 셔터. 근무가 시작되면 올라가고 치우고 나면 내려온다 |
| `Assets/Scripts/Game/StaffDoorView.cs` | 직원 문. 다가가면 열린다(여는 방법은 임시) |

## 받은 리소스를 쓰는 것과 임시 모양

- 리소스: 건물과 마당 전체, 큰 셔터, 직원 문, 트럭 앞부분, 사물함 칸막이(벽판), 숨을 상자 더미(상자), 버스, 말뚝
- 임시 모양(이름에 `(Temp)`): 인쇄기, 게시판, 더미 바닥과 무더기, 레일, 속 빈 짐칸, 트럭 그림, 종, 출근 카드 기계, 의자, 사물함, 자판기, 흡연장, 식당(실행할 때 `CafeModel`이 만든다), 사물함 방(`LockerRoomModel`이 씬의 칸막이를 지우고 만든다), 큰 거울, 강화 컴퓨터(`StationModel`), 전광판(`ScoreBoard`). 재질은 맵의 것을 쓴다. 모델이 오면 `HamsterMapLayout`의 그 함수만 바꾼다.
- 햄스터의 몸은 도형을 모은 임시 모습이다(`HamsterModel`). 식당의 오른쪽 벽에는 건물 기둥(z -8.67)이 튀어나와 있어 자리를 그 사이로 잡았다.

## 지킬 것

- 규칙이 쓰는 좌표는 `Assets/Scripts/Sim/Work/WorkMap.cs`에 있다. `HamsterMapLayout`과 같은 값이므로 한쪽을 옮기면 다른 쪽도 옮긴다.
- `WorkView`가 맵의 물건을 이름으로 찾는다(`Layout`, `Truck 1~3`, `Truck goal pictures (Temp)`, `Bell (Temp)`, `Hiding stack - lockers`). 이름을 바꾸면 같이 고친다.
- 레이어 2(Ignore Raycast)는 화면을 내는 판과 투명한 벽이 쓴다. 게임 카메라는 이 레이어를 그리지 않는다. 보여야 하는 물건을 이 레이어에 두지 않는다.
- 게임 카메라는 화면이 아니라 작은 그림(세로 360)에 그린다. 카메라로 화면 좌표를 구할 때는 그림 크기와 화면 크기의 비율을 곱한다.
