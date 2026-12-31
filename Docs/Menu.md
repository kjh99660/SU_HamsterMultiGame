# 시작 화면과 메뉴

기획 원본은 노션 SYS-16 §4다. 결정은 P-208(시작 화면), P-212(인트로), P-210(꾸미기)이다.

| 코드 | 맡은 일 |
| --- | --- |
| `Scripts/UI/MenuView.cs` | 시작 화면(방 만들기, 방 들어가기, 꾸미기, 설정, 크레딧, 끝내기)과 Esc 메뉴 |
| `Scripts/UI/UiKit.cs` | 송장 모양의 종이, 단추, 색 고르기, 막대, 글자 칸을 코드로 만드는 도구. 색과 글꼴도 여기에 있다 |
| `Scripts/UI/UiGroup.cs`, `UiHover.cs`, `UiDrag.cs`, `UiSound.cs` | 나타나기, 올렸을 때 움직임, 끌기, 단추 소리 |
| `Scripts/Game/CommuteIntro.cs` | 인트로. 새벽 버스로 출근하는 햄스터들 |
| `Scripts/Game/RoadsideRow.cs` | 인트로 동안 정류장 옆 나무와 덤불을 버스 길 밖으로 밀어 둔다. 풍경 메시의 이름(`Hedges and verges`, `Northeast`)으로 찾으므로 아트가 이름을 바꾸면 같이 고친다 |
| `Scripts/Game/TitleStage.cs` | 인트로를 트는 때, 배경을 보여 주는 카메라, 꾸미기의 햄스터 |
| `Scripts/Game/GameSettings.cs` | 내 컴퓨터에 남는 설정과 꾸민 모습(PlayerPrefs) |
| `Scripts/Game/StyleCatalog.cs`, `Scripts/Sim/HamsterStyle.cs` | 꾸미기 목록의 색과 이름, 고른 번호 |
| `Assets/Resources/Credits.txt` | 크레딧의 글. 이름은 이 파일에서 고친다 |

## 알아 둘 것

- 화면은 실행할 때 코드로 만든다. 씬을 다시 만들지 않아도 된다.
- 글꼴은 `Assets/Resources/Fonts/UI`(ttf나 otf)가 있으면 그것을, 없으면 맑은 고딕을 쓴다.
- 배경은 AI만 일하는 다른 판이다(`GameSession.Shown`, `WorkTuning.Demo`). 네트워크와 상관없고, 게임을 시작하면 버린다. 화면을 그리는 코드는 `Session.Sim`이 아니라 `Session.Shown`을 읽는다.
- 배경 카메라의 자리는 `TitleStage._shots`에 있다. 16초마다 바뀐다.
- 인트로는 15.4초이고 게임을 켰을 때 한 번만 나온다. 아무 키나 누르면 넘어간다. 맵의 버스(`ShuttleDoor`가 붙은 것)와 `WarehouseLighting`을 빌려 쓰고 끝나면 되돌린다. 버스가 없으면 인트로 없이 시작한다.
- 꾸민 모습은 판에 들어갈 때 명령 `Look:털,조끼,모자,모자색,소품`으로 모두에게 알린다. 조끼가 겹치면 판이 다음 색을 준다.
- Esc를 누르면 `PlayerController`가 마우스를 풀고 `MenuView`가 메뉴를 연다. 계속하기를 누르면 다시 잠근다.
- F1은 네트워크 상태, F6은 포장 기계 고장 내기, F7은 흡연장 아저씨와 싸우기(누를 때마다 체력이 준다), F8은 빠루를 발 앞에 놓고 다음 사물함에 운동화 넣기, F9는 다음 캔을 소주로, F10은 근무 끝내기, F11은 퇴근 시간으로 가기(한 번 더 누르면 버스가 떠난다)다(에디터와 개발 빌드).

- 이어서 하기는 읽을 수 있는 저장이 있을 때만 맨 위에 보인다. 혼자 할지 친구와 할지 고르며, 저장할 때와 달라도 된다. 저장이 있을 때 방 만들기를 누르면 새로 시작할지 묻는다. 앞의 저장은 새 게임이 처음 저장될 때 덮어쓴다.

## 아직 없는 것

- 출근 버스.
