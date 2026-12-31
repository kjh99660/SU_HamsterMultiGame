using Assets.Scripts;

// 타이틀 화면의 명령(DP D-47, D-81): 싱글·멀티 바꾸기, 새 게임, 방 코드나 주소로 참가.
public sealed class TitleCommandHandler
{
    // 타이틀 명령이면 처리하고 true.
    public bool Execute(GameInputCommand command)
    {
        switch (command.Type)
        {
            case GameInputCommandType.ToggleSessionType:
            case GameInputCommandType.CreateGame:
            case GameInputCommandType.ResumeGame:
            case GameInputCommandType.JoinGame:
            case GameInputCommandType.JoinListedRoom:
            case GameInputCommandType.CancelJoin:
                var ui = Main.Instance.UI;
                if (ui.Session != null && Handle(command, ui.Session, ui.GameMenu, Main.Instance.Network)) ui.Broadcast(UpdateType.GameMenuChanged);
                return true;
            default:
                return false;
        }
    }

    // 화면을 다시 그려야 하면 true.
    private bool Handle(GameInputCommand command, GameSession session, GameMenuState menu, GameNetworkSystem network)
    {
        switch (command.Type)
        {
            case GameInputCommandType.ToggleSessionType:
                // 싱글 ↔ 멀티(방 코드).
                menu.Session = menu.Session == SessionKind.Single ? SessionKind.Multi : SessionKind.Single;
                network.EndReasonKey = null;
                return true;
            case GameInputCommandType.CreateGame:
                if (session.Mode != SessionMode.Title || network.Online) return false;
                // 멀티: 방을 열고 시작한다(DP D-51, D-52).
                if (menu.Session == SessionKind.Multi && !network.HostGame()) return true;
                session.StartGame();
                return true;
            case GameInputCommandType.ResumeGame:
                if (session.Mode != SessionMode.Title || network.Online) return false;
                // 방을 열기 전에 읽는다. 읽지 못하면 방도 열지 않는다.
                var saved = GameSave.Read(session.Seed, session.Tuning);
                menu.ResumeFailed = saved == null;
                if (saved == null) return true;
                menu.Session = command.Text == nameof(SessionKind.Multi) ? SessionKind.Multi : SessionKind.Single;
                if (menu.Session == SessionKind.Multi && !network.HostGame()) return true;   // 방 코드는 새로 나온다
                session.StartGame(saved);
                return true;
            case GameInputCommandType.JoinGame:
                if (session.Mode != SessionMode.Title || network.Online) return false;
                Join(command.Text, session, menu, network);
                return true;
            case GameInputCommandType.JoinListedRoom:
                if (session.Mode != SessionMode.Title || network.Online) return false;
                menu.JoinError = null;
                network.JoinListedRoom(command.Text, session.Seed);
                return true;
            case GameInputCommandType.CancelJoin:
                if (network.IsClient) network.Leave();
                return true;
            default:
                return false;
        }
    }

    private void Join(string code, GameSession session, GameMenuState menu, GameNetworkSystem network)
    {
        menu.JoinAddress = (code ?? "").Trim();
        // 직접 접속으로 연 방의 코드나 "주소:포트"(같은 PC에서 확인할 때는 127.0.0.1:포트)인지 먼저 본다. 아니면 중계 서버의 방 코드다.
        if (!network.Codes.TryDecode(menu.JoinAddress, out string address, out ushort port) && !NetAddress.TryParseEndpoint(menu.JoinAddress, out address, out port))
        {
            if (NetOnlineRoom.TryReadCode(menu.JoinAddress, out string roomCode))
            {
                menu.JoinError = null;
                network.JoinRoom(roomCode, session.Seed);
                return;
            }
            menu.JoinError = "KEY_UI_Join_BadAddress";
            return;
        }
        menu.JoinError = null;
        network.JoinAddress(address, port, session.Seed);
    }
}
