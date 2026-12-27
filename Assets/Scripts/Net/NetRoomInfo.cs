namespace Assets.Scripts
{
    // 방 들어가기 목록의 한 줄(공개방, P-223).
    public sealed class NetRoomInfo
    {
        public string Id;      // 방 목록(Lobby)의 번호. 들어갈 때 쓴다
        public string Name;
        public int Players;    // 지금 있는 사람. 갑자기 끊긴 사람은 2분쯤 더 세어질 수 있다
        public System.DateTime Created;
    }
}
