# 소리 (P-188, P-202, P-213)

효과음 75가지와 배경 음악 네 가지다. 파일은 `Assets/Resources/Sounds`에 있다. 테스트하지 않음: 컴파일과 플레이, 실제로 들리는 느낌은 확인하지 않았다.

## 바꾸는 방법

- 소리 바꾸기: 같은 이름의 파일로 덮어쓴다. `Squeak_1`, `Squeak_2`처럼 번호가 있으면 하나를 무작위로 고른다. 번호는 1부터 이어서 8까지 늘릴 수 있다.
- ogg 대신 wav나 mp3를 쓰면 같은 이름의 ogg는 지운다.
- 크기, 들리는 거리, 높이, 흔들기, 다시 틀 때까지의 초: `Assets/Resources/Sounds/Sounds.csv`에서 고친다. 앞의 여섯 칸만 게임이 읽는다. 칸 안에 쉼표를 쓰지 않는다.

## 코드

| 코드 | 맡은 일 |
| --- | --- |
| `Scripts/Audio/GameAudio.cs` | 게임의 소리 전체. `GameSession`이 붙인다. 어떤 곡을 틀지 정한다 |
| `Scripts/Audio/EventSounds.cs` | 판의 사건(`SimEvent`)을 소리로 바꾼다 |
| `Scripts/Audio/StateSounds.cs`, `StepTracker.cs` | 사건이 없는 소리: 발소리, 점프, 떨어지는 소리, 기계, 문, 째깍째깍, 쫓는 AI, 아저씨의 예고 동작 |
| `Scripts/Audio/IntroSounds.cs` | 인트로의 버스와 발소리. 장면의 시간을 바꾸면 여기도 바꾼다 |
| `Scripts/Audio/MusicPlayer.cs` | 배경 음악. 1초에 걸쳐 바뀐다. 근무 곡은 두 개를 번갈아 튼다 |
| `Scripts/Audio/SoundPlayer.cs`, `SoundLibrary.cs`, `SoundDef.cs` | 효과음 틀기, 파일과 값 찾기 |
| `Scripts/UI/UiSound.cs` | 메뉴 단추 소리 |
| `Editor/HamsterAudioImport.cs` | 소리를 가져올 때의 설정 |

## 알아 둘 것

- 소리는 판을 읽기만 한다. 네트워크 버전과 상관없다.
- 내가 낸 소리는 어디서나 같은 크기로, 남이 낸 소리는 가까울수록 크게 들린다.
- 설정의 배경 음악과 효과음 막대가 바로 듣는다.
- 시작 화면에서는 배경 물류센터의 소리가 0.4배로 작게 들린다.
- `Bus_Horn`은 버스 퇴근을 만들면 쓴다. 식당, 곡식창고, 강화 구입과 직원 고용의 소리는 있던 파일의 높낮이를 바꿔 임시로 쓴다(`EventSounds`). 지게차의 소리는 그 기능을 만들 때 만든다.

## 목록

| 이름 | 쓰는 곳 | 파일 수 | 출처 |
| --- | --- | --- | --- |
| `Ui_Tick` | 단추에 마우스를 올릴 때 | 1 | jsfxr |
| `Ui_Tap` | 단추를 누를 때 | 1 | jsfxr |
| `Ui_Stamp` | 도장이 쾅 찍힐 때, 출근 카드 | 1 | 합성 + Kenney |
| `Step` | 발소리(토도독) | 6 | Nox Sound Essentials(CC0) |
| `Step_Squeak` | 운동화 발소리(뽁뽁) | 3 | FilmCow Royalty Free SFX + Nox Sound Essentials(CC0) |
| `Jump` | 점프(폴짝) | 1 | jsfxr |
| `Fall` | 넘어질 때(쿵, 데굴데굴) | 3 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) + Nox Sound Essentials(CC0) |
| `Squeak` | 맞거나 놀랄 때(찍) | 4 | 합성 |
| `Squeal` | 들켰을 때, 날아갈 때(찍!) | 1 | 합성 |
| `Angry` | 화가 나 쫓아올 때(찍찍) | 3 | 합성 |
| `Snort` | 쫓기를 포기할 때(흥) | 2 | Freesound 녹음(CC0): mingusassin |
| `Sniff` | 들키기 직전(킁킁) | 1 | Freesound 녹음(CC0): higginsdj |
| `Cough` | 연기를 마셨을 때(콜록) | 3 | Freesound 녹음(CC0): Bramdv |
| `Hiccup` | 술이 올랐을 때(딸꾹) | 1 | 합성 |
| `Pick` | 집을 때(폭) | 3 | jsfxr |
| `Pocket` | 주머니에 넣고 꺼낼 때(부스럭) | 2 | Kenney RPG Audio(CC0) |
| `Swing` | 휘두르거나 던질 때(휙) | 3 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Swing_Heavy` | 빠루, 아저씨가 휘두를 때 | 1 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Charge` | 던지려고 힘을 모을 때 | 1 | FilmCow Royalty Free SFX |
| `Drop` | 물건이 떨어질 때(툭) | 5 | FilmCow Royalty Free SFX |
| `Box_Drop` | 상자가 떨어지거나 부딪힐 때 | 3 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) + FilmCow Royalty Free SFX |
| `Tumble` | 캔, 빠루가 떨어질 때 | 1 | FilmCow Royalty Free SFX |
| `Slap` | 싸대기(찰싹) | 4 | FilmCow Royalty Free SFX |
| `Crowbar_Hit` | 빠루에 맞을 때(깡) | 3 | Kenney Impact Sounds(CC0) |
| `Print` | 송장이 나올 때(지지직) | 1 | 합성 |
| `Post` | 송장을 붙일 때 | 2 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) + FilmCow Royalty Free SFX |
| `Scan` | 상자에 송장이 붙었을 때(삑) | 1 | jsfxr |
| `Slide` | 맞지 않는 송장이 미끄러질 때 | 1 | 합성 |
| `Refuse` | 맞지 않는다는 신호(나에게만) | 1 | jsfxr |
| `Rail_Move` | 레일이 물건을 나를 때(되풀이) | 1 | 합성 |
| `Rail_Spit` | 레일이 뱉을 때(퉤) | 1 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Rail_Done` | 포장이 끝났을 때(띵) | 1 | 합성 |
| `Box_Load` | 상자가 짐칸에 실릴 때 | 3 | Kenney Impact Sounds(CC0) |
| `Truck_Reject` | 번호가 다른 상자가 튕길 때(퉁) | 3 | Kenney Impact Sounds(CC0) |
| `Stack_Fall` | 쌓은 상자가 무너질 때(와르르) | 3 | Kenney Impact Sounds(CC0) |
| `Horn` | 트럭 경적 | 1 | 합성 |
| `Truck_Door` | 트럭 문이 닫힐 때 | 1 | Kenney Impact Sounds(CC0) |
| `Truck_Jam` | 문이 상자에 걸릴 때(덜컹) | 1 | Kenney Impact Sounds(CC0) |
| `Truck_Leave` | 트럭이 떠날 때. 떠나기 30초 전에는 높여서 임시로 쓴다 | 1 | 합성 |
| `Truck_Arrive` | 트럭이 들어올 때 | 1 | 합성 |
| `Shutter` | 큰 셔터가 움직일 때 | 1 | FilmCow Royalty Free SFX + Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Door` | 직원 문 | 2 | Kenney RPG Audio(CC0) |
| `Tock` | 30초가 남았을 때(째깍째깍) | 2 | jsfxr |
| `Shift_Start` | 근무 시작 | 1 | 합성 |
| `Shift_End` | 근무가 끝나는 종 · 온 트럭의 4분의 3 이상을 보냈을 때 | 1 | FilmCow Royalty Free SFX |
| `Shift_End_Low` | 근무가 끝나는 종 · 못 채웠을 때 | 1 | FilmCow Royalty Free SFX |
| `Break` | 쉬는 시간 시작 | 1 | 합성 |
| `Card` | 출근 카드(찰칵) | 1 | jsfxr |
| `Vendor_Hum` | 자판기(웅, 되풀이) | 1 | 합성 |
| `Vendor_Press` | 캔이 나올 때(덜컹, 데구루루) | 1 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) + FilmCow Royalty Free SFX |
| `Vendor_Click` | 아직 뽑을 수 없을 때(딸깍) | 2 | Kenney Casino Audio(CC0) |
| `Drink` | 캔을 마실 때(칙, 꿀꺽) | 1 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) + 합성 |
| `Pry` | 사물함을 딸 때(끼익, 되풀이) | 1 | Freesound 녹음(CC0): kyles |
| `Locker_Open` | 사물함이 열릴 때(텅) | 3 | FilmCow Royalty Free SFX + Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Empty` | 빈 사물함(휑) | 1 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Shine` | 물건이 들어 있을 때(반짝) | 1 | FluidR3 악기 샘플(MIT) |
| `Pop` | 담배를 뺏어 물 때(쏙) | 1 | 합성 |
| `Cigar_Fly` | 담배가 날아가 꺼질 때(탁, 치익) | 1 | 합성 |
| `Boss_Start` | 싸움이 시작될 때 | 1 | FilmCow Royalty Free SFX + FluidR3 악기 샘플(MIT) |
| `Boss_Snort` | 콧방귀(흥) | 1 | 합성 |
| `Boss_Inhale` | 연기 공격 예고(후읍) | 1 | 합성 |
| `Boss_Blow` | 연기를 뿜을 때 | 1 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) + FilmCow Royalty Free SFX |
| `Boss_Puff` | 도넛 예고(뻐끔) | 1 | 합성 |
| `Donut` | 도넛 연기가 날아갈 때 | 1 | 합성 |
| `Boss_Slap` | 아저씨의 싸대기 | 4 | FilmCow Royalty Free SFX + Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Boss_Hurt` | 아저씨가 맞을 때 | 3 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Boss_Pant` | 지쳐 갈 때(거친 숨, 되풀이) | 1 | Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Boss_Beaten` | 아저씨가 졌을 때(푸쉬쉭) | 1 | FilmCow Royalty Free SFX + Chequered Ink 400 Sounds·96 Extra SFX(CC0) |
| `Boss_Laugh` | 아저씨가 이겼을 때 | 1 | FluidR3 악기 샘플(MIT) + FilmCow Royalty Free SFX |
| `Ear_Ring` | 곧 기절할 때의 귀울림(나에게만) | 1 | 합성 |
| `Faint` | 기절할 때(털썩) | 1 | 합성 + Kenney |
| `Woke` | 동료가 깨웠을 때(딸랑) | 1 | jsfxr |
| `Bus_Ride` | 달리는 버스 안(되풀이) | 1 | 합성 |
| `Bus_Stop` | 버스가 멈출 때(끼익, 치익) | 1 | 합성 |
| `Bus_Door` | 버스 문 | 1 | 합성 + Kenney |
| `Bus_Horn` | 버스 경적(버스 퇴근을 만들면 쓴다) | 1 | 합성 |
| `Music_Bus` | 시작 화면, 버스 | 1 | 이 게임을 위해 새로 쓴 곡 · FluidR3 악기 샘플(MIT) |
| `Music_Work` | 근무. 두 곡을 번갈아 튼다 | 2 | 이 게임을 위해 새로 쓴 곡 · FluidR3 악기 샘플(MIT) |
| `Music_Break` | 쉬는 시간 | 1 | 이 게임을 위해 새로 쓴 곡 · FluidR3 악기 샘플(MIT) |
| `Music_Boss` | 보스 싸움 | 1 | Tallbeard Music Loop Bundle(CC0): Sketchbook 2025-12-14 |
