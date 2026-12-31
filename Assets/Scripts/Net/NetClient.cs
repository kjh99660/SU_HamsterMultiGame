using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Assets.Scripts
{
    // 참가자 쪽 일(DP D-51, DP D-55, DP D-81): 자리와 스냅샷 받기(조각 모으기), 틱 묶음 받아 두기, 해시 비교와 다시 맞추기 요청,
    // 입력·명령 보내기, 판 닫힘 알림 받기. 연결의 수명은 GameNetworkSystem, 끊겼을 때 다시 붙기는 NetRejoin이 맡는다.
    public sealed class NetClient
    {
        private GameNetworkSystem _net;
        private int _snapshotTick = int.MinValue;
        private byte[] _snapshot;
        private bool[] _chunkSeen;
        private int _chunksLeft;
        private GameState _readyState;
        private List<NetTickBundle> _ticks = new List<NetTickBundle>();
        private uint _inputSeq;
        private byte _interactCount;

        public NetClient(GameNetworkSystem net)
        {
            _net = net;
        }

        public int QueuedTicks => _ticks.Count;

        public void Reset()
        {
            _snapshotTick = int.MinValue;
            _snapshot = null;
            _chunkSeen = null;
            _chunksLeft = 0;
            _readyState = null;
            _ticks.Clear();
            _inputSeq = 0;
            _interactCount = 0;
        }

        // 호스트와 끊겼다: 받던 것을 버린다.
        public void DropPending()
        {
            _ticks.Clear();
            _readyState = null;
            _snapshot = null;
        }

        // 다시 붙어 본다: 새 스냅샷의 틱부터 받는다.
        public void ForgetTicks()
        {
            _ticks.Clear();
            _snapshotTick = int.MinValue;
        }

        public void RegisterMessages(CustomMessagingManager messages)
        {
            messages.RegisterNamedMessageHandler(NetProtocol.Welcome, OnWelcome);
            messages.RegisterNamedMessageHandler(NetProtocol.Snapshot, OnSnapshot);
            messages.RegisterNamedMessageHandler(NetProtocol.Tick, OnTick);
            messages.RegisterNamedMessageHandler(NetProtocol.End, OnEnd);
        }

        // ---------- 받기 ----------

        private void OnWelcome(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out int slot);
            r.ReadValueSafe(out int tick);
            r.ReadValueSafe(out int length);
            r.ReadValueSafe(out int chunks);
            if (length <= 0 || length > 64 * 1024 * 1024 || chunks <= 0) return;
            _net.LocalSlot = slot;
            _snapshotTick = tick;
            _snapshot = new byte[length];
            _chunkSeen = new bool[chunks];
            _chunksLeft = chunks;
            _readyState = null;
            _net.LoadProgress = 0f;
            _ticks.Clear();   // 이 스냅샷보다 앞의 틱 묶음은 버린다
            if (_net.State == NetState.Playing) _net.Resyncing = true;
        }

        private void OnSnapshot(ulong sender, FastBufferReader r)
        {
            if (_snapshot == null) return;
            r.ReadValueSafe(out int index);
            r.ReadValueSafe(out int size);
            if (index < 0 || index >= _chunkSeen.Length || _chunkSeen[index]) return;
            int offset = index * NetProtocol.SnapshotChunk;
            if (size <= 0 || offset + size > _snapshot.Length) return;
            var chunk = new byte[size];
            r.ReadBytesSafe(ref chunk, size);
            Buffer.BlockCopy(chunk, 0, _snapshot, offset, size);
            _chunkSeen[index] = true;
            _chunksLeft--;
            _net.LoadProgress = 1f - (float)_chunksLeft / _chunkSeen.Length;
            if (_chunksLeft > 0) return;
            try
            {
                _readyState = _net.Codec.Read(_net.Codec.Decompress(_snapshot));
            }
            catch (Exception error)
            {
                Debug.LogError("스냅샷을 읽지 못했습니다: " + error.Message);
                _net.Rejoin.Cancel();
                _net.Lose(NetProtocol.ReasonVersion);
            }
            _snapshot = null;
            _chunkSeen = null;
        }

        private void OnTick(ulong sender, FastBufferReader r)
        {
            var bundle = new NetTickBundle();
            r.ReadValueSafe(out bundle.Tick);
            r.ReadValueSafe(out bundle.HasHash);
            if (bundle.HasHash) r.ReadValueSafe(out bundle.Hash);
            r.ReadValueSafe(out int count);
            for (int i = 0; i < count; i++) bundle.Commands.Add(_net.Commands.Read(r));
            if (bundle.Tick < _snapshotTick) return;
            var relay = _net.Relay;
            if (relay.Enabled) relay.Hold(new NetDelayed { At = relay.Lag.ReliableAt(Time.realtimeSinceStartup), Bundle = bundle });
            else _ticks.Add(bundle);
        }

        // 지연 흉내로 늦춘 틱 묶음이 때가 되었다. 그 사이 스냅샷을 다시 받았거나 다시 붙는 중이면 버린다.
        public void ApplyDelayed(NetDelayed delayed)
        {
            if (delayed.Bundle.Tick >= _snapshotTick && !_net.Rejoin.Active) _ticks.Add(delayed.Bundle);
        }

        private void OnEnd(ulong sender, FastBufferReader r)
        {
            r.ReadValueSafe(out string reason);
            _net.Lose(reason);
        }

        // ---------- 판(GameSession)이 쓰는 것 ----------

        // 스냅샷을 다 받았으면 한 번 돌려준다.
        public bool TakeSnapshot(out GameState state)
        {
            state = _readyState;
            if (state == null) return false;
            _readyState = null;
            return true;
        }

        // 받은 틱 묶음을 순서대로 하나 꺼낸다.
        public bool TryTakeTick(out NetTickBundle bundle)
        {
            bundle = null;
            if (_net.Resyncing || _net.State != NetState.Playing || _ticks.Count == 0) return false;
            bundle = _ticks[0];
            _ticks.RemoveAt(0);
            return true;
        }

        // Step 전에 부른다. 해시가 있는 묶음이면 내 상태와 비교해 다르면 스냅샷을 다시 달라고 하고 false.
        public bool CheckHash(GameSim sim, NetTickBundle bundle)
        {
            if (sim.State.Tick != bundle.Tick)
            {
                Debug.LogError($"틱이 맞지 않습니다(내 틱 {sim.State.Tick}, 받은 틱 {bundle.Tick}). 스냅샷을 다시 받습니다.");
                RequestResync(bundle.Tick);
                return false;
            }
            if (!bundle.HasHash) return true;
            ulong mine = _net.Codec.Hash(_net.Codec.Write(sim.State));
            if (mine == bundle.Hash) return true;
            Debug.LogError($"판 상태가 틱 {bundle.Tick}에서 호스트와 다릅니다. 스냅샷을 다시 받습니다.");
            GameLog.DumpState(sim.State, bundle.Tick, "client", $"플레이어 {_net.LocalSlot + 1}");   // 호스트도 같은 틱을 남긴다(DP D-127)
            RequestResync(bundle.Tick);
            return false;
        }

        private void RequestResync(int tick)
        {
            _net.Relay.Resyncs++;
            _net.Resyncing = true;
            _ticks.Clear();
            _net.SendSmall(NetProtocol.Resync, NetworkManager.ServerClientId, w => w.WriteValueSafe(tick));
        }

        // 이번 틱 입력을 호스트로 보낸다. 늦게 와도 되는 값이라 순서만 지키고 다시 보내지 않는다.
        public void SendInput(NetworkManager manager, Vector3 position, float yaw, float pitch, bool attack, bool interactPressed, bool interactHeld, bool dead, byte drive)
        {
            if (interactPressed) _interactCount++;
            byte flags = (byte)((attack ? 1 : 0) | (interactHeld ? 2 : 0) | (dead ? 4 : 0));
            using (var w = new FastBufferWriter(64, Allocator.Temp))
            {
                w.WriteValueSafe(++_inputSeq);
                w.WriteValueSafe(position);
                w.WriteValueSafe(yaw);
                w.WriteValueSafe(pitch);
                w.WriteValueSafe(flags);
                w.WriteValueSafe(drive);
                w.WriteValueSafe(_interactCount);
                manager.CustomMessagingManager.SendNamedMessage(NetProtocol.Input, NetworkManager.ServerClientId, w, NetworkDelivery.UnreliableSequenced);
            }
        }

        // 판 명령(Action)을 호스트로 보낸다. 호스트가 다음 틱 묶음에 넣으면 모두에게 적용된다.
        public void SendCommand(NetworkManager manager, SimCommand command)
        {
            using (var w = new FastBufferWriter(256, Allocator.Temp))
            {
                _net.Commands.Write(w, command);
                manager.CustomMessagingManager.SendNamedMessage(NetProtocol.Command, NetworkManager.ServerClientId, w, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }
    }
}
