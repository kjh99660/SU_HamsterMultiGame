// 화면 버튼과 메뉴 키의 조작 의도. 판 명령(SimCommand)이나 네트워크 메시지가 아니다. DP의 이름을 그대로 쓰고 지금 있는 화면에 필요한 것만 둔다.
public enum GameInputCommandType
{
    ReturnToTitle,
    QuitFromGame,
    ToggleSessionType,
    CreateGame,
    ResumeGame,         // 저장한 게임을 이어서 한다. Text: SessionKind의 이름
    JoinGame,           // Text: 방 코드 또는 "주소:포트"
    CancelJoin,
    CopyGameRoomCode,
    JoinListedRoom      // Text: 공개방 목록의 방 번호(NetRoomInfo.Id)
}
