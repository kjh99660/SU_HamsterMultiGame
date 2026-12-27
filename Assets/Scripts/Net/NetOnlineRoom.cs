using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using LobbyPlayer = Unity.Services.Lobbies.Models.Player;

namespace Assets.Scripts
{
    // 포트를 열지 않는 방(P-222). 모두가 Unity의 중계 서버(Relay)로 나가는 연결만 하므로 공유기를 건드리지 않는다.
    // - 방 목록(Lobby): 방 코드(짧은 글자)와 지금 방에 있는 사람. 호스트는 자기 칸에 중계 코드(Relay)와 호스트 세대를 적고, 들어오는 사람은 세대가 가장 높은 칸을 보고 붙는다.
    // - 방은 모두 공개다(P-223). 같은 버전의 게임이면 누구나 목록(Refresh, Rooms)에서 보고 들어온다. 방 이름은 저절로 붙는다. 방 코드로도 들어올 수 있다.
    // - 호스트가 바뀌면 새 호스트가 자기 칸에 새 중계 코드와 높은 세대를 적는다. 방 코드는 그대로다.
    // - 로그인은 이름 없는 계정(Authentication 익명)이다. 사용자가 할 일은 없다.
    // 이 클래스는 길(RelayServerData)을 구해 줄 뿐이고, NGO를 시작하는 것은 GameNetworkSystem이다.
    // 요청은 모두 메인 스레드의 async로 한다. 그만두면(_run이 바뀌면) 늦게 온 답을 버린다.
    public sealed class NetOnlineRoom
    {
        public const int Seats = 8;               // 방 목록과 중계 서버의 자리. 튕긴 사람의 자리가 잠시 남으므로 판의 정원(4)보다 넉넉히 둔다. 정원은 NetHost가 지킨다
        private const string Protocol = "dtls";   // 암호화한 UDP
        private const string RelayKey = "relay";  // 호스트가 자기 칸에 적는 중계 코드
        private const string VersionKey = "version";   // 방의 게임 버전. 목록에서 같은 버전만 고른다
        private const string EpochKey = "epoch";  // 호스트 세대(GameNetworkSystem.Epoch)
        private const float OpenSeconds = 25f;
        private const float ReopenSeconds = 60f;
        private const float JoinSeconds = 25f;
        private const float KeepSeconds = 15f;    // 방 목록은 30초 동안 소식이 없으면 잠든다
        private const int PollMs = 1500;          // 방 목록 읽기는 초당 1번까지다
        private const int RetryMs = 4000;
        private const float ListSeconds = 4f;     // 목록을 다시 읽는 간격(초당 1번까지다)
        private const int ListCount = 25;

        private static readonly string[] _moods = { "졸린", "배고픈", "씩씩한", "통통한", "수줍은", "바쁜", "느긋한", "용감한", "말랑한", "엉뚱한", "부지런한", "신난" };
        private static readonly string[] _things = { "해바라기", "도토리", "당근", "치즈", "포도", "쳇바퀴", "톱밥", "수박", "밤톨", "옥수수", "볼주머니", "완두콩" };

        public NetOnlineStatus Status;
        public string FailKey;      // Failed일 때의 이유(NetProtocol.Reason*)
        public string Code;         // 방 코드
        public string Name;         // 방 이름
        public List<NetRoomInfo> Rooms = new List<NetRoomInfo>();   // 지금 들어갈 수 있는 방(Refresh가 채운다)
        public bool Listed;         // 목록을 한 번이라도 읽었다
        public bool ListFailed;     // 마지막으로 읽는 데 실패했다
        public int RouteEpoch;      // 구한 길이 가리키는 호스트의 세대

        private string _profile;    // 한 PC에서 빌드 두 개를 띄울 때 계정을 나누는 이름. 보통은 null
        private string _lobbyId;
        private string _hostId;     // 방 목록의 관리자(판의 호스트와 다를 수 있다). 이 사람이 방 목록을 깨워 둔다
        private string _region;     // 처음 고른 중계 서버의 지역. 다시 열 때 재지 않고 쓴다
        private Dictionary<string, PlayerDataObject> _myData;   // 내 칸에 적은 것(호스트일 때)
        private string _myAllocation;
        private int _run;
        private bool _hasRoute;
        private RelayServerData _route;
        private float _deadline;
        private float _keepAt;
        private bool _keeping;
        private bool _listing;
        private float _listAt;
        private Task _signIn;

        // 방 코드로 볼 수 있는 글자인가. 빈칸과 '-'는 빼고 대문자로 바꾼다.
        public static bool TryReadCode(string text, out string code)
        {
            var clean = new StringBuilder();
            foreach (char raw in (text ?? "").ToUpperInvariant())
            {
                if (raw == '-' || char.IsWhiteSpace(raw)) continue;
                if (!(raw >= 'A' && raw <= 'Z') && !(raw >= '0' && raw <= '9'))
                {
                    code = null;
                    return false;
                }
                clean.Append(raw);
            }
            code = clean.ToString();
            return code.Length >= 6 && code.Length <= 12;
        }

        // 계정을 나누는 이름(실행 인자 -playerToken). 글자·숫자·'-'·'_' 30자까지.
        public void SetProfile(string name)
        {
            var clean = new StringBuilder();
            foreach (char c in name ?? "")
                if (clean.Length < 30 && ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_')) clean.Append(c);
            _profile = clean.Length > 0 ? clean.ToString() : null;
        }

        // ---------- 시작 ----------

        // 호스트: 중계 서버에 자리를 잡고 방 목록에 올린다. 이미 방 목록에 있으면(호스트를 이어받음, 끊겼다 다시 엶) 그 방을 그대로 쓴다.
        public void Open(int epoch)
        {
            bool again = _lobbyId != null;
            Begin(again ? ReopenSeconds : OpenSeconds);
            Run(run => OpenAsync(run, epoch, again ? 6 : 2));
        }

        // 참가자: 방 코드로 방 목록에 들어가 호스트로 가는 길을 구한다.
        public void Join(string code)
        {
            Begin(JoinSeconds);
            Run(run => JoinAsync(run, () => LobbyService.Instance.JoinLobbyByCodeAsync(code, new JoinLobbyByCodeOptions { Player = Mine() })));
        }

        // 참가자: 목록에서 고른 방으로 들어간다.
        public void JoinListed(string id)
        {
            Begin(JoinSeconds);
            Run(run => JoinAsync(run, () => JoinById(id)));
        }

        // 들어갈 수 있는 방의 목록을 읽는다. 화면이 열려 있는 동안 프레임마다 불러도 된다(ListSeconds마다 한 번만 읽는다). now면 바로 읽는다.
        public async void Refresh(bool now = false)
        {
            float time = Time.realtimeSinceStartup;
            if (_listing || time < (now ? _listAt - ListSeconds + 1.1f : _listAt)) return;
            _listing = true;
            try
            {
                await SignIn();
                var found = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions
                {
                    Count = ListCount,
                    Filters = new List<QueryFilter>
                    {
                        new QueryFilter(QueryFilter.FieldOptions.S1, GameVersion, QueryFilter.OpOptions.EQ),
                        new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, "0", QueryFilter.OpOptions.GT),
                    },
                });
                Rooms.Clear();
                foreach (var lobby in found.Results) Rooms.Add(new NetRoomInfo { Id = lobby.Id, Name = lobby.Name, Players = lobby.MaxPlayers - lobby.AvailableSlots, Created = lobby.Created });
                Rooms.Sort((a, b) => b.Created.CompareTo(a.Created));   // 새로 연 방이 위로
                Listed = true;
                ListFailed = false;
            }
            catch (Exception error)
            {
                ListFailed = true;
                Rooms.Clear();
                Debug.LogWarning("방 목록을 읽지 못했습니다: " + error.Message);
            }
            finally
            {
                _listing = false;
                _listAt = Time.realtimeSinceStartup + ListSeconds;
            }
        }

        // 참가자: 호스트를 잃었다. 방 목록에서 세대가 epoch 이상인 호스트를 찾는다. 찾을 때까지 돈다(그만두게 하는 것은 NetMigrator).
        public void Find(int epoch)
        {
            Begin(float.PositiveInfinity);
            Run(run => FindAsync(run, epoch, null));
        }

        // 하던 일을 멈춘다. 방 목록에는 남는다.
        public void Stop()
        {
            _run++;
            _hasRoute = false;
            if (Status == NetOnlineStatus.Working) Status = NetOnlineStatus.None;
        }

        // 방을 나간다.
        public void Leave()
        {
            Stop();
            Status = NetOnlineStatus.None;
            FailKey = null;
            string id = _lobbyId;
            _lobbyId = null;
            _hostId = null;
            _region = null;
            _myData = null;
            _myAllocation = null;
            Code = null;
            Name = null;
            if (id != null) Remove(id);
        }

        // 구한 길을 한 번 돌려준다.
        public bool TakeRoute(out RelayServerData route)
        {
            route = _route;
            if (!_hasRoute) return false;
            _hasRoute = false;
            return true;
        }

        // 프레임마다. 시간이 다 됐는지 보고, 방 목록을 깨워 둔다.
        public void Tick()
        {
            float now = Time.realtimeSinceStartup;
            if (Status == NetOnlineStatus.Working && now > _deadline)
            {
                _run++;
                Fail(NetProtocol.ReasonNoService, "시간 안에 답이 오지 않았습니다.");
            }
            if (_lobbyId != null && !_keeping && now >= _keepAt)
            {
                _keepAt = now + KeepSeconds;
                Keep(_lobbyId);
            }
        }

        // ---------- 하는 일 ----------

        private void Begin(float seconds)
        {
            _run++;
            _hasRoute = false;
            FailKey = null;
            Status = NetOnlineStatus.Working;
            _deadline = Time.realtimeSinceStartup + seconds;
        }

        private async void Run(Func<int, Task> work)
        {
            int run = _run;
            try
            {
                await work(run);
            }
            catch (Exception error)
            {
                if (run == _run) Fail(ReasonOf(error), error.Message);
            }
        }

        private void Fail(string key, string message)
        {
            Status = NetOnlineStatus.Failed;
            FailKey = key;
            Debug.LogWarning($"중계 서버로 연결하지 못했습니다({key}): {message}\n인터넷이 되는데도 계속 이러면 Unity Cloud 대시보드에서 이 프로젝트의 Relay와 Lobby가 켜져 있는지 보세요.");
        }

        private void Found(RelayServerData route, int epoch)
        {
            _route = route;
            RouteEpoch = epoch;
            _hasRoute = true;
            Status = NetOnlineStatus.Ready;
        }

        // 목록 읽기와 방 들어가기가 겹쳐도 로그인은 한 번만 한다.
        private Task SignIn()
        {
            if (_signIn == null || _signIn.IsCompleted) _signIn = SignInOnce();
            return _signIn;
        }

        private async Task SignInOnce()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                if (_profile != null) options.SetProfile(_profile);
                await UnityServices.InitializeAsync(options);
            }
            var auth = AuthenticationService.Instance;
            if (auth.IsExpired) auth.SignOut();
            if (!auth.IsSignedIn) await auth.SignInAnonymouslyAsync();
        }

        private async Task OpenAsync(int run, int epoch, int tries)
        {
            for (int i = 1; ; i++)
            {
                try
                {
                    await OpenOnce(run, epoch);
                    return;
                }
                catch (Exception error)
                {
                    if (run != _run) return;
                    if (i >= tries) throw;
                    Debug.LogWarning($"방을 열지 못해 다시 해 봅니다({i}번째): {error.Message}");
                    _region = null;   // 그 지역에 자리가 없을 수 있다
                }
                await Task.Delay(RetryMs);
                if (run != _run) return;
            }
        }

        private async Task OpenOnce(int run, int epoch)
        {
            await SignIn();
            if (run != _run) return;
            var allocation = await RelayService.Instance.CreateAllocationAsync(Seats - 1, _region);
            string relayCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            if (run != _run) return;
            _region = allocation.Region;
            _myAllocation = allocation.AllocationId.ToString();
            _myData = new Dictionary<string, PlayerDataObject>
            {
                { RelayKey, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, relayCode) },
                { EpochKey, new PlayerDataObject(PlayerDataObject.VisibilityOptions.Member, epoch.ToString()) },
            };
            if (_lobbyId == null || !await WriteMine(run)) await Enlist(run);
            if (run != _run) return;
            Found(allocation.ToRelayServerData(Protocol), epoch);
        }

        // 방 목록의 내 칸을 고친다. 내 칸이나 방이 없어졌으면 false.
        private async Task<bool> WriteMine(int run)
        {
            try
            {
                var lobby = await LobbyService.Instance.UpdatePlayerAsync(_lobbyId, Me, new UpdatePlayerOptions { AllocationId = _myAllocation, Data = _myData });
                if (run == _run) Adopt(lobby);
                return true;
            }
            catch (LobbyServiceException error)
            {
                if (IsGone(error)) return false;
                throw;
            }
        }

        // 방 목록에 올린다. 알던 방이 있으면 그 방에 다시 들어가 보고(방 코드가 그대로다), 안 되면 새로 만든다.
        private async Task Enlist(int run)
        {
            if (_lobbyId != null)
            {
                try
                {
                    var old = await JoinById(_lobbyId);
                    if (run == _run) Adopt(old);
                    return;
                }
                catch (LobbyServiceException error)
                {
                    Debug.LogWarning($"알던 방으로 돌아가지 못해 새 방 코드를 받습니다: {error.Message}");
                }
                if (run != _run) return;
            }
            var lobby = await LobbyService.Instance.CreateLobbyAsync(Name ?? NewName(), Seats, new CreateLobbyOptions
            {
                IsPrivate = false,
                Player = Mine(),
                Data = new Dictionary<string, DataObject> { { VersionKey, new DataObject(DataObject.VisibilityOptions.Public, GameVersion, DataObject.IndexOptions.S1) } },
            });
            if (run == _run) Adopt(lobby);
            else Remove(lobby.Id);   // 그 사이에 그만뒀다
        }

        private async Task JoinAsync(int run, Func<Task<Lobby>> enter)
        {
            await SignIn();
            if (run != _run) return;
            _myData = null;
            _myAllocation = null;
            Lobby lobby = null;
            try
            {
                lobby = await enter();
            }
            catch (LobbyServiceException error)
            {
                if (error.Reason != LobbyExceptionReason.LobbyConflict && error.Reason != LobbyExceptionReason.Conflict) throw;
            }
            if (lobby == null)
            {
                // 게임이 갑자기 꺼졌던 경우다. 방 목록에는 내가 아직 남아 있으니 빠졌다가 다시 들어간다.
                foreach (string id in await LobbyService.Instance.GetJoinedLobbiesAsync()) await LobbyService.Instance.RemovePlayerAsync(id, Me);
                await Task.Delay(PollMs);
                if (run != _run) return;
                lobby = await enter();
            }
            if (run != _run)
            {
                Remove(lobby.Id);
                return;
            }
            Adopt(lobby);
            await FindAsync(run, 1, lobby);
        }

        private async Task FindAsync(int run, int minEpoch, Lobby lobby)
        {
            while (run == _run)
            {
                if (lobby == null && _lobbyId != null)
                {
                    try
                    {
                        lobby = await LobbyService.Instance.GetLobbyAsync(_lobbyId);
                        if (run != _run) return;
                        if (!Contains(lobby)) lobby = await JoinById(_lobbyId);   // 끊긴 사이에 방 목록에서 빠졌다
                        if (run != _run) return;
                        Adopt(lobby);
                    }
                    catch (Exception error)
                    {
                        if (run != _run) return;
                        lobby = null;
                        Debug.LogWarning("방 목록을 읽지 못했습니다: " + error.Message);
                    }
                }
                string relayCode = lobby != null ? NewestHost(lobby, minEpoch, out int epoch) : NoHost(out epoch);
                if (relayCode != null)
                {
                    try
                    {
                        var allocation = await RelayService.Instance.JoinAllocationAsync(relayCode);
                        if (run != _run) return;
                        _region = allocation.Region;
                        _myData = null;
                        _myAllocation = allocation.AllocationId.ToString();
                        Found(allocation.ToRelayServerData(Protocol), epoch);
                    }
                    catch (Exception error)
                    {
                        if (run != _run) return;
                        Debug.LogWarning($"세대 {epoch}의 호스트로 가는 길을 구하지 못했습니다: {error.Message}");
                    }
                    if (_hasRoute)
                    {
                        await NoteAllocation();
                        return;
                    }
                }
                lobby = null;
                await Task.Delay(PollMs);
            }
        }

        // 내 중계 자리를 방 목록에 적는다(P-222). 연결이 끊기면 서버가 방 목록에서 나를 빼 준다. 못 적어도 판은 된다.
        private async Task NoteAllocation()
        {
            try
            {
                await LobbyService.Instance.UpdatePlayerAsync(_lobbyId, Me, new UpdatePlayerOptions { AllocationId = _myAllocation });
            }
            catch (Exception error)
            {
                Debug.LogWarning("방 목록에 내 자리를 적지 못했습니다: " + error.Message);
            }
        }

        // 세대가 가장 높은 다른 사람의 중계 코드. 세대가 같으면 먼저 들어온 사람(모두 같은 사람을 고른다).
        private string NewestHost(Lobby lobby, int minEpoch, out int epoch)
        {
            string found = null;
            epoch = 0;
            if (lobby.Players == null) return null;
            foreach (var player in lobby.Players)
            {
                if (player.Id == Me || player.Data == null) continue;
                if (!player.Data.TryGetValue(RelayKey, out var relay) || string.IsNullOrEmpty(relay.Value)) continue;
                if (!player.Data.TryGetValue(EpochKey, out var text) || !int.TryParse(text.Value, out int value)) continue;
                if (value < minEpoch || value <= epoch) continue;
                epoch = value;
                found = relay.Value;
            }
            return found;
        }

        private static string NoHost(out int epoch)
        {
            epoch = 0;
            return null;
        }

        // ---------- 방 목록 ----------

        private static string Me => AuthenticationService.Instance.PlayerId;

        private LobbyPlayer Mine() => new LobbyPlayer(id: Me, data: _myData, allocationId: _myAllocation);

        private Task<Lobby> JoinById(string id) => LobbyService.Instance.JoinLobbyByIdAsync(id, new JoinLobbyByIdOptions { Player = Mine() });

        // 규칙이 다른 빌드는 서로의 방이 보이지 않는다.
        private static string GameVersion => NetProtocol.Version + "-" + GameEdition.AppVersion;

        private static string NewName() => _moods[UnityEngine.Random.Range(0, _moods.Length)] + " " + _things[UnityEngine.Random.Range(0, _things.Length)] + " 센터";

        private static bool Contains(Lobby lobby) => lobby.Players != null && lobby.Players.Exists(x => x.Id == Me);

        private void Adopt(Lobby lobby)
        {
            if (_lobbyId != lobby.Id) _keepAt = Time.realtimeSinceStartup + KeepSeconds;
            _lobbyId = lobby.Id;
            _hostId = lobby.HostId;
            Name = lobby.Name;
            if (!string.IsNullOrEmpty(lobby.LobbyCode)) Code = lobby.LobbyCode;
        }

        // 내가 관리자면 방 목록을 깨운다. 아니면 읽어 보고, 관리자가 나로 바뀌었으면 깨우고, 내가 빠졌으면 다시 들어간다.
        private async void Keep(string id)
        {
            _keeping = true;
            try
            {
                if (_hostId != Me)
                {
                    var lobby = await LobbyService.Instance.GetLobbyAsync(id);
                    if (_lobbyId != id) return;
                    if (!Contains(lobby)) lobby = await JoinById(id);
                    if (_lobbyId != id) return;
                    Adopt(lobby);
                }
                if (_hostId == Me) await LobbyService.Instance.SendHeartbeatPingAsync(id);
            }
            catch (LobbyServiceException error)
            {
                if (_lobbyId != id) return;
                _hostId = null;   // 관리자가 바뀌었을 수 있다. 다음 차례에 읽어 본다
                // 방이 없어졌다. 지금 판의 호스트면 새로 올린다(방 코드가 바뀐다).
                if (_myData == null || Status != NetOnlineStatus.Ready || !IsGone(error)) return;
                await Restore();
            }
            catch (Exception error)
            {
                Debug.LogWarning("방 목록과 연락하지 못했습니다: " + error.Message);
            }
            finally
            {
                _keeping = false;
            }
        }

        private async Task Restore()
        {
            int run = _run;
            try
            {
                await Enlist(run);
            }
            catch (Exception error)
            {
                Debug.LogWarning("방을 다시 올리지 못했습니다: " + error.Message);
            }
        }

        private async void Remove(string id)
        {
            try
            {
                await LobbyService.Instance.RemovePlayerAsync(id, Me);
            }
            catch (Exception error)
            {
                Debug.LogWarning("방 목록에서 나가지 못했습니다(서버가 곧 정리합니다): " + error.Message);
            }
        }

        private static bool IsGone(LobbyServiceException error)
        {
            switch (error.Reason)
            {
                case LobbyExceptionReason.LobbyNotFound:
                case LobbyExceptionReason.PlayerNotFound:
                case LobbyExceptionReason.EntityNotFound:
                case LobbyExceptionReason.Gone:
                case LobbyExceptionReason.Forbidden:
                    return true;
                default:
                    return false;
            }
        }

        private static string ReasonOf(Exception error)
        {
            if (!(error is LobbyServiceException lobby)) return NetProtocol.ReasonNoService;
            switch (lobby.Reason)
            {
                case LobbyExceptionReason.InvalidJoinCode:
                case LobbyExceptionReason.LobbyNotFound:
                case LobbyExceptionReason.EntityNotFound:
                case LobbyExceptionReason.ValidationError:
                case LobbyExceptionReason.BadRequest:
                    return NetProtocol.ReasonNoRoom;
                case LobbyExceptionReason.LobbyFull:
                    return NetProtocol.ReasonFull;
                default:
                    return NetProtocol.ReasonNoService;
            }
        }
    }
}
