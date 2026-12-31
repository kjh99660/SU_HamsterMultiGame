namespace Assets.Scripts
{
    public enum MenuPage
    {
        None,       // 인트로 중이거나 플레이 중
        Title,
        Resume,     // 이어서 하기. 저장한 게임이 있을 때만
        Fresh,      // 저장한 게임이 있는데 새로 시작할지 묻는다
        Create,     // 방 만들기
        Join,       // 방 들어가기
        Dress,      // 꾸미기
        Settings,   // 시작 화면과 Esc 메뉴에서 함께 쓴다
        Credits,
        Pause,      // Esc 메뉴
        Leave,      // 시작 화면으로 나갈지 묻는다
    }
}
