using UnityEngine;

namespace Assets.Scripts
{
    // 게임의 소리를 맡는다(P-213). 판(Session.Shown)과 이번 프레임의 사건을 읽기만 한다. 소리마다의 값은 Resources/Sounds/Sounds.csv에 있다.
    // 사건에서 나는 소리는 EventSounds, 상태를 지켜보다 내는 소리(발소리, 떨어지는 소리, 기계)는 StateSounds, 인트로는 IntroSounds가 맡는다.
    public sealed class GameAudio : MonoBehaviour
    {
        public GameSession Session;
        public TitleStage Stage;
        public HomeStage Home;

        private SoundPlayer _player;
        private MusicPlayer _music;
        private EventSounds _events;
        private StateSounds _states;
        private IntroSounds _intro;
        private HomeSounds _home;
        private Camera _lens;

        private void Start()
        {
            SoundLibrary.Reset();
            _player = new SoundPlayer(transform);
            _music = new MusicPlayer(transform);
            _events = new EventSounds(Session, _player);
            _states = new StateSounds(Session, _player);
            _intro = new IntroSounds(_player);
            _home = new HomeSounds(_player);
        }

        private void LateUpdate()
        {
            if (Session == null || _player == null) return;
            if (_lens == null && Session.Player != null && Session.Player.CameraPivot != null) _lens = Session.Player.CameraPivot.GetComponent<Camera>();
            if (_lens != null) _player.Ear = _lens.transform.position;
            bool playing = Session.Mode == SessionMode.Playing, intro = !playing && Stage != null && Stage.InIntro;
            _player.World = playing ? 1f : 0.4f;   // 시작 화면에서는 일하는 소리가 멀리서 들린다
            _intro.Tick(intro ? Stage.IntroTime : -1f);
            _home.Tick(playing && Home != null ? Home.RideTime : -1f);
            var sim = Session.Shown;
            if (sim != null && !intro && (playing || Session.DemoReady))
            {
                _events.Tick(sim);
                _states.Tick(sim);
            }
            else _states.Forget();
            _music.Want(Song(sim, playing));
            _music.Tick();
            _player.Tick();
        }

        // 근무, 쉬는 시간, 보스 싸움, 버스 네 가지다. 싸움 곡은 싸우는 곳 안에 있는 사람에게만 들린다.
        private string Song(GameSim sim, bool playing)
        {
            if (!playing || sim == null) return "Music_Bus";
            var state = sim.State;
            if (state.Boss.Fighting && Session.Player != null && WorkMap.InDen(Session.Player.transform.position)) return "Music_Boss";
            if (state.Lady.Fighting && Session.Player != null && WorkMap.InCafe(Session.Player.transform.position)) return "Music_Boss";
            if (state.Shift.Phase == ShiftPhase.Ride) return "Music_Bus";
            return state.Shift.Phase == ShiftPhase.Working ? "Music_Work" : "Music_Break";
        }
    }
}
