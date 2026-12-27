using Unity.Netcode;
using UnityEngine;

namespace Assets.Scripts
{
    // 호스트 이전·복구(DP D-52, D-81). 호스트가 나가거나 끊기면 남은 사람 중 한 명이 새 호스트가 되고 나머지는 그쪽으로 다시 붙는다
    // (모두 같은 판 상태를 들고 있어서 가능하다). 후보 순서는 NetCandidates(붙을 수 있는 사람 먼저, 판 번호 순서)이고 모두 같은 순서를 얻는다.
    // 다른 사람이 새 호스트에 붙으려면 그 사람의 포트가 열려 있어야 한다. 그래서 참가자도 접속할 때 자동 포트 포워딩을 해 두고 주소를 명단으로 돌린다.
    // 중계 서버로 하는 방(P-222)은 다르게 찾는다(UpdateRelayed): 주소 대신 방 목록(NetOnlineRoom)에서 세대가 더 높은 호스트를 계속 찾고, 나오면 후보 순서와 상관없이 붙는다.
    // 차례가 된 사람이 아직 아무도 없으면 새 호스트가 된다. 인터넷이 끊긴 것이 나일 수도 있으므로 처음에는 옛 호스트에도 한 번 다시 붙어 본다.
    // 아래는 직접 접속으로 하는 방의 이야기다.
    // DP와 다른 점: DP는 Steam 로비에 진행과 호스트를 적어 후보 순서를 다듬고 갈라진 판(두 사람이 따로 호스트가 됨)을 합쳤다.
    // 여기는 공유하는 로비가 없어 그 둘이 없다. 후보가 붙지 못하는 주소였으면 그 사람은 혼자 호스트가 되고 나머지는 다음 후보로 모인다.
    public sealed class NetMigrator
    {
        private GameNetworkSystem _net;
        private NetMigration _migration;

        public NetMigrator(GameNetworkSystem net)
        {
            _net = net;
        }

        // 새 호스트를 찾는 중이다.
        public bool Active => _migration != null;

        // 지금 후보를 건너뛴다(붙어 본 호스트가 옛 세대였다).
        public void Skip() => NextCandidate();

        public void Reset()
        {
            _migration = null;
        }

        // 찾기를 그만둔다(새 호스트에 붙어 스냅샷을 받았거나 판이 끝났다).
        public void Cancel() => _migration = null;

        // 호스트를 잃었다. preferredSlot: 옛 호스트가 정해 준 새 호스트(없으면 -1). hostLeft: 옛 호스트가 스스로 나갔다.
        public void Begin(int preferredSlot, bool hostLeft)
        {
            var sim = _net.SimSource?.Invoke();
            if (sim == null || _net.LocalSlot < 0)
            {
                _net.Lose(NetProtocol.ReasonLost);
                return;
            }
            int oldHost = _net.Client.HostSlot;
            var migration = new NetMigration { OldHostSlot = oldHost, HostLeft = hostLeft };
            migration.Candidates = NetCandidates.Order(sim.State, oldHost, _net.Client.EndpointOf);
            if (preferredSlot >= 0 && migration.Candidates.Remove(preferredSlot)) migration.Candidates.Insert(0, preferredSlot);
            // 받아 둔 틱을 다 Step한다(DP D-127). 새 호스트가 되면 이 판에서 이어 가고, 아니면 새 호스트의 스냅샷으로 바뀐다.
            if (_net.State == NetState.Playing) _net.DrainTicks?.Invoke();
            float now = Time.realtimeSinceStartup;
            migration.Deadline = now + (_net.Relayed ? NetProtocol.RelayMigrationSeconds : NetProtocol.MigrationSeconds);
            migration.NextAttemptAt = now + NetProtocol.MigrationWait;   // 모두가 끊김을 알아챌 시간
            _migration = migration;
            _net.Leaving = true;      // 옛 연결이 끊기는 것을 장애로 다시 보지 않는다
            _net.StopManager(true);
            _net.Client.DropPending();
            _net.Relay.Clear();
            _net.Resyncing = false;
            _net.State = NetState.Migrating;
            if (_net.Relayed) _net.Room.Find(hostLeft ? _net.Epoch + 1 : _net.Epoch);
            Debug.Log($"새 호스트를 찾습니다. 후보: {string.Join(", ", migration.Candidates.ConvertAll(x => (x + 1).ToString()))}");
        }

        // 프레임마다(Migrating). 후보에 차례로 붙어 보거나 내 차례면 내가 호스트가 된다.
        public void Update()
        {
            var m = _migration;
            if (m == null) return;
            float now = Time.realtimeSinceStartup;
            if (now > m.Deadline)
            {
                _migration = null;
                _net.Fail(NetProtocol.ReasonLost);
                return;
            }
            if (_net.Relayed)
            {
                UpdateRelayed(m, now);
                return;
            }
            if (m.AttemptStarted >= 0f)
            {
                if (now - m.AttemptStarted > NetProtocol.MigrationAttemptSeconds) NextCandidate();
                else if (m.RetryAt > 0f && now >= m.RetryAt && _net.Manager == null)
                {
                    m.RetryAt = 0f;
                    float started = m.AttemptStarted;
                    ConnectToCandidate(m.Candidates[m.Index]);
                    if (_migration != null) _migration.AttemptStarted = started;   // 다시 붙어도 그 후보의 시간은 이어서 센다
                }
                return;
            }
            if (_net.Manager != null || now < m.NextAttemptAt) return;
            if (m.Index >= m.Candidates.Count)
            {
                _migration = null;
                _net.Fail(NetProtocol.ReasonLost);
                return;
            }
            int slot = m.Candidates[m.Index];
            if (slot == _net.LocalSlot) BecomeHost();
            else ConnectToCandidate(slot);
        }

        // 중계 서버로 하는 방: 길을 구했으면 붙어 보고, 아니면 차례를 기다린다.
        private void UpdateRelayed(NetMigration m, float now)
        {
            if (_net.Manager != null)
            {
                // 옛 연결을 치우는 중이거나 붙어 보는 중이다.
                float limit = m.HostAlive || _net.Room.RouteEpoch > _net.Epoch ? NetProtocol.RelayAttemptSeconds : NetProtocol.RelayOldHostSeconds;
                if (m.AttemptStarted >= 0f && now - m.AttemptStarted > limit) RetryRelayed(false);
                return;
            }
            if (m.RetryAt > 0f)
            {
                if (now < m.RetryAt) return;
                m.RetryAt = 0f;
                _net.Room.Find(m.HostLeft || m.TriedOldHost ? _net.Epoch + 1 : _net.Epoch);
            }
            if (_net.Room.TakeRoute(out var route))
            {
                Debug.Log($"세대 {_net.Room.RouteEpoch}의 호스트에 붙어 봅니다(내가 아는 세대 {_net.Epoch}).");
                m.AttemptStarted = now;
                _net.Leaving = false;
                _net.Client.ForgetTicks();
                if (!_net.ConnectRelayed(route)) RetryRelayed(false);
                return;
            }
            if (now < m.NextAttemptAt) return;
            if (m.Index >= m.Candidates.Count)
            {
                _migration = null;
                _net.Fail(NetProtocol.ReasonLost);
                return;
            }
            if (m.Candidates[m.Index] == _net.LocalSlot)
            {
                BecomeHost();
                return;
            }
            m.Index++;
            m.NextAttemptAt = now + NetProtocol.RelayCandidateSeconds;   // 이 후보가 방을 열기를 기다린다
        }

        // 중계 서버로 하는 방: 호스트에 붙었다. 스냅샷을 받을 시간을 새로 준다.
        public void NoteConnected()
        {
            if (_migration == null) return;
            _migration.HostAlive = true;
            _migration.AttemptStarted = Time.realtimeSinceStartup;
        }

        // 중계 서버로 하는 방: 붙어 보다 안 됐다. 잠시 뒤 다시 찾는다. hostAlive: 그 호스트는 살아 있다(내 옛 연결이 정리되기를 기다린다).
        public void RetryRelayed(bool hostAlive)
        {
            var m = _migration;
            if (m == null) return;
            float now = Time.realtimeSinceStartup;
            if (hostAlive)
            {
                m.HostAlive = true;
                m.NextAttemptAt = Mathf.Max(m.NextAttemptAt, now + NetProtocol.RelayCandidateSeconds);   // 살아 있는 호스트를 두고 내가 호스트가 되지 않는다
            }
            else if (!m.HostAlive && _net.Room.RouteEpoch <= _net.Epoch) m.TriedOldHost = true;
            m.AttemptStarted = -1f;
            m.RetryAt = now + 1.5f;
            _net.Leaving = true;
            _net.StopManager(true);
            _net.State = NetState.Migrating;
        }

        // 후보에 붙어 보다 끊겼다. 아직 그 후보에 붙어 볼 시간이 남았으면(새 호스트가 방을 여는 중일 수 있다) 1초 뒤 다시, 아니면 다음 후보.
        public void RetryOrNext()
        {
            var m = _migration;
            if (m == null) return;
            float now = Time.realtimeSinceStartup;
            if (m.AttemptStarted >= 0f && now - m.AttemptStarted < NetProtocol.MigrationAttemptSeconds)
            {
                m.RetryAt = now + 1f;
                _net.Leaving = true;
                _net.StopManager(true);
                _net.State = NetState.Migrating;
                return;
            }
            NextCandidate();
        }

        private void NextCandidate()
        {
            var m = _migration;
            if (m == null) return;
            m.Index++;
            m.AttemptStarted = -1f;
            m.RetryAt = 0f;
            m.NextAttemptAt = Time.realtimeSinceStartup + 0.5f;
            _net.Leaving = true;
            _net.StopManager(true);
            _net.State = NetState.Migrating;
        }

        private void ConnectToCandidate(int slot)
        {
            var sim = _net.SimSource?.Invoke();
            string token = sim != null && slot >= 0 && slot < sim.State.Players.Count ? sim.State.Players[slot].Token : null;
            _migration.AttemptStarted = Time.realtimeSinceStartup;
            _net.Leaving = false;
            _net.Client.ForgetTicks();
            var target = token != null ? _net.Client.EndpointOf(token) : null;
            if (!target.HasValue || !NetCandidates.AddressFor(_net.LocalEndpoint(), target.Value, out string address, out ushort port))
            {
                Debug.LogWarning($"후보(플레이어 {slot + 1})의 주소를 모릅니다. 다음 후보로 넘어갑니다.");
                NextCandidate();
                return;
            }
            Debug.Log($"새 호스트 후보(플레이어 {slot + 1})에 붙어 봅니다: {address}:{port}");
            if (!_net.Connect(address, port)) NextCandidate();
        }

        // 내가 새 호스트가 된다. 내 판을 그대로 이어서 방을 다시 열고, 다른 사람의 자리는 돌아올 때까지 맡아 둔다.
        private void BecomeHost()
        {
            var sim = _net.SimSource?.Invoke();
            var m = _migration;
            _migration = null;
            if (sim == null)
            {
                _net.Fail(NetProtocol.ReasonLost);
                return;
            }
            _net.Epoch++;   // 새 세대(DP D-127). 옛 호스트가 돌아와도 이 세대를 아는 참가자는 그쪽에 붙지 않는다
            _net.Host.Reset();
            if (!_net.StartHosting())
            {
                _net.Fail(NetProtocol.ReasonFailed);
                return;
            }
            foreach (var p in sim.State.Players)
            {
                if (!p.Present || p.Id == _net.LocalSlot) continue;
                _net.Host.Pending.Add(p.Id == m.OldHostSlot && m.HostLeft ? SimCommand.Leave(p.Id) : SimCommand.Disconnect(p.Id));
            }
            _net.HostChangedSlot = _net.LocalSlot;
            Debug.Log($"새 호스트가 되었습니다(플레이어 {_net.LocalSlot + 1}).");
        }
    }
}
