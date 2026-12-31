using UnityEngine;

namespace Assets.Scripts
{
    // 참가자가 판 중에 호스트와 끊겼을 때(P-181). 호스트가 꺼진 것인지 내 인터넷이 끊긴 것인지 바로는 알 수 없으므로 같은 호스트에 잠깐 다시 붙어 본다.
    // 붙으면 맡아 둔 내 자리로 돌아가고, RejoinSeconds 안에 못 붙으면 게임이 끝나고 시작 화면으로 간다. 다른 사람이 호스트를 이어받지 않는다.
    // 호스트가 스스로 나가면 이것을 거치지 않고 바로 끝난다(HM.End).
    public sealed class NetRejoin
    {
        private readonly GameNetworkSystem _net;
        private float _deadline, _nextAt;
        private float _started = -1f;   // 붙어 보는 중이면 시작 시각
        private bool _finding;          // 중계 서버: 방 목록에서 호스트로 가는 길을 구하는 중

        public NetRejoin(GameNetworkSystem net)
        {
            _net = net;
        }

        public bool Active { get; private set; }

        public void Begin()
        {
            if (_net.SimSource?.Invoke() == null || _net.LocalSlot < 0)
            {
                _net.Lose(NetProtocol.ReasonLost);
                return;
            }
            Debug.LogWarning("호스트와 끊겼습니다. 다시 붙어 봅니다.");
            Active = true;
            _deadline = Time.realtimeSinceStartup + NetProtocol.RejoinSeconds;
            _net.Client.DropPending();
            _net.Relay.Clear();
            _net.Resyncing = false;
            Retry();
        }

        // 다시 붙었거나 판이 끝났다.
        public void Cancel()
        {
            Active = false;
            _finding = false;
            _started = -1f;
        }

        // 프레임마다(Rejoining)
        public void Update()
        {
            if (!Active) return;
            float now = Time.realtimeSinceStartup;
            if (now > _deadline)
            {
                Cancel();
                _net.Fail(NetProtocol.ReasonLost);
                return;
            }
            if (_net.Manager != null)
            {
                // 옛 연결을 치우는 중이거나 붙어 보는 중이다.
                if (_started >= 0f && now - _started > NetProtocol.RejoinAttemptSeconds) Retry();
                return;
            }
            if (now < _nextAt) return;
            bool connected;
            if (_net.Relayed)
            {
                if (!_finding)
                {
                    _finding = true;
                    _net.Room.Find();   // 호스트가 방을 다시 열었으면 중계 코드가 바뀌었다
                    return;
                }
                if (_net.Room.Status == NetOnlineStatus.Failed)
                {
                    Retry();
                    return;
                }
                if (!_net.Room.TakeRoute(out var route)) return;
                _finding = false;
                _net.Client.ForgetTicks();
                connected = _net.ConnectRelayed(route);
            }
            else
            {
                _net.Client.ForgetTicks();
                connected = _net.Connect(_net.HostAddress, _net.HostPort);
            }
            _started = now;
            if (!connected) Retry();
        }

        // 호스트가 받아 주었다. 스냅샷을 받을 시간을 새로 준다.
        public void NoteConnected()
        {
            _started = Time.realtimeSinceStartup;
            _deadline = Mathf.Max(_deadline, _started + NetProtocol.RejoinAttemptSeconds);
        }

        // 이번에는 안 됐다. 잠시 뒤 다시 붙어 본다.
        public void Retry()
        {
            _started = -1f;
            _finding = false;
            _nextAt = Time.realtimeSinceStartup + NetProtocol.RejoinWait;
            _net.Leaving = true;      // 옛 연결이 끊기는 것을 장애로 다시 보지 않는다
            _net.StopManager(true);
            _net.State = NetState.Rejoining;
        }
    }
}
