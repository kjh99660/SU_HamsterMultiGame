namespace Assets.Scripts
{
    // 내가 연 방에 누가 들어올 수 있는가. 화면이 읽는다.
    public enum NetRoomReach
    {
        None,      // 방이 없거나 참가자다
        Opening,   // 방 코드를 받는 중(중계 서버) 또는 공유기에 요청하는 중(직접 접속)
        Internet,  // 인터넷 어디서나 방 코드로 들어올 수 있다
        LanOnly,   // 중계 서버를 쓰지 못해 직접 접속으로 열었고 포트도 열리지 않았다. 같은 네트워크에서만 들어올 수 있다
    }
}
