using UnityEngine;

namespace Assets.Scripts
{
    // 개발자용 네트워크 상태(IMGUI). 에디터와 개발 빌드에서 플레이 중에 F1로 켜고 끈다. 시작 화면과 Esc 메뉴는 MenuView다.
    public sealed class TempMenuView : MonoBehaviour
    {
        public const float Width = 460f, Height = 340f;

        public GameSession Session;

        private bool _show;

        private void Update()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (Debug.isDebugBuild && keyboard != null && keyboard.f1Key.wasPressedThisFrame) _show = !_show;
        }

        private void OnGUI()
        {
            var main = Main.Instance;
            if (Session == null || main == null || !main.IsInitialized) return;
            var net = main.Network;
            if (!_show || Session.Mode != SessionMode.Playing) return;
            GUILayout.BeginArea(new Rect(10f, 10f, Width, Height), GUI.skin.box);
            DrawGame(main, net);
            GUILayout.EndArea();
        }

        private void DrawGame(Main main, GameNetworkSystem net)
        {
            var sim = Session.Sim;
            GUILayout.Label($"네트워크: {net.State} / 세대 {net.Epoch} / 틱 {(sim != null ? sim.State.Tick : 0)}" + (net.IsClient ? $" / 밀린 틱 {net.QueuedTicks}" : "") + (net.Resyncing ? " / 다시 맞추는 중" : ""));
            if (net.Online && !string.IsNullOrEmpty(net.RoomAddress))
            {
                GUILayout.Label("방 코드: " + net.RoomAddress + (net.RoomCodeCopied ? " (복사됨)" : "") + "  /  " + net.RoomEndpoint);
                if (net.IsHost && GUILayout.Button("방 코드 복사")) Send(main, GameInputCommandType.CopyGameRoomCode);
            }
            if (net.Online) GUILayout.Label(PortText(net));
            if (sim != null)
                foreach (var p in sim.State.Players)
                {
                    string who = p.Id == Session.LocalPlayerId ? " (나)" : "";
                    string status = p.Present ? "" : p.ReserveTimer > 0f ? $" - 끊김, 자리 맡아 둠 {Mathf.CeilToInt(p.ReserveTimer)}초" : " - 빈 자리";
                    GUILayout.Label($"플레이어 {p.Id + 1}{who}{status}");
                }
            if (net.HostChangedSlot >= 0) GUILayout.Label($"호스트가 플레이어 {net.HostChangedSlot + 1}로 바뀌었습니다.");
            GUILayout.Label("F9: 다음 캔은 소주 / F10: 근무 끝내기");
        }

        // 방의 길(중계 서버, 아니면 자동 포트 포워딩)을 글로.
        private string PortText(GameNetworkSystem net)
        {
            if (net.Relayed) return $"중계 서버: {net.Room.Status} / 방 코드 {net.Room.Code}";
            string role = net.IsHost ? "" : " (내가 호스트를 이어받을 때 쓴다)";
            switch (net.PortStatus)
            {
                case NetPortStatus.Working: return "자동 포트 포워딩: 공유기에 요청하는 중..." + (net.IsHost ? " 지금 방 코드는 같은 네트워크용이다" : "");
                case NetPortStatus.Open: return "자동 포트 포워딩: 열림. 인터넷에서 들어올 수 있다" + role;
                case NetPortStatus.Failed:
                    string why = net.PortFail == NetPortFail.NoRouter ? "공유기가 답하지 않음(UPnP 꺼짐?)" : net.PortFail == NetPortFail.NotPublic ? "바깥 주소가 공인 IP가 아님(공유기 두 겹·통신사 공유망)" : "공유기가 거절";
                    return $"자동 포트 포워딩: 실패 - {why}. 같은 네트워크에서만 들어올 수 있다. 인터넷으로 하려면 공유기에서 UDP 포트 {net.ListenPort}를 이 PC로 연다" + role;
                default: return "자동 포트 포워딩: 하지 않음";
            }
        }

        private void Send(Main main, GameInputCommandType type) => main.Input.Enqueue(new GameInputCommand(type));
    }
}
