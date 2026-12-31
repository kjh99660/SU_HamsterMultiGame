using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 사건이 없는 소리. 판의 상태를 지난 프레임과 견주어 낸다: 발소리, 점프, 물건이 떨어지는 소리, 레일과 자판기, 셔터와 문, 째깍째깍, 쫓는 AI, 아저씨의 예고 동작.
    public sealed class StateSounds
    {
        private const float _stride = 0.46f, _runStride = 0.62f, _bossStride = 0.75f, _airSeconds = 0.12f;

        private sealed class Seen { public ThingPlace Place; public float Fall; public int Pass; }
        private sealed class Mind { public WorkerMood Mood; public bool Seeing, Panic; public float Next; }

        private readonly GameSession _session;
        private readonly SoundPlayer _player;
        private readonly Dictionary<int, Seen> _things = new Dictionary<int, Seen>();
        private readonly Dictionary<int, StepTracker> _feet = new Dictionary<int, StepTracker>(), _paws = new Dictionary<int, StepTracker>();
        private readonly Dictionary<int, Mind> _minds = new Dictionary<int, Mind>();
        private readonly Dictionary<int, float> _hiccups = new Dictionary<int, float>();
        private readonly List<int> _gone = new List<int>();
        private StepTracker _boss = new StepTracker();
        private GameSim _sim;
        private bool _fresh, _shutter, _door;
        private int _pass, _second, _hazard;
        private BossStage _stage;
        private CharacterController _body;
        private StaffDoorView _staff;
        private float _air, _clunk;
        private AudioSource _charge;
        private bool _charging;

        public StateSounds(GameSession session, SoundPlayer player)
        {
            _session = session;
            _player = player;
        }

        // 판이 바뀌었거나 화면에 없다. 다음에는 지금 상태를 외우기만 하고 소리를 내지 않는다.
        public void Forget() => _sim = null;

        public void Tick(GameSim sim)
        {
            _fresh = _sim != sim;
            _sim = sim;
            if (_fresh)
            {
                _things.Clear();
                _feet.Clear();
                _paws.Clear();
                _minds.Clear();
                _hiccups.Clear();
                _boss = new StepTracker();
                _hazard = sim.State.Boss.NextHazard;
            }
            Machines();
            Things();
            Players();
            if (_session.Mode == SessionMode.Playing) Me();
            Workers();
            Boss();
        }

        // ---------- 기계와 문 ----------

        private void Machines()
        {
            var shift = _sim.State.Shift;
            bool open = shift.Phase == ShiftPhase.Working || shift.Phase == ShiftPhase.Clearing;
            if (open != _shutter && !_fresh) _player.Play("Shutter", new Vector3((WorkMap.DockLeft + WorkMap.DockRight) * 0.5f, 2.5f, WorkMap.DockFront));
            _shutter = open;

            if (_staff == null) _staff = Object.FindFirstObjectByType<StaffDoorView>();
            bool door = _staff != null && _staff.IsOpen;
            if (door != _door && !_fresh) _player.Play("Door", _staff != null ? _staff.Center + Vector3.up : Vector3.zero, door ? 1f : 0.6f, door ? 1f : 0.85f);
            _door = door;

            for (int i = 0; i < _sim.State.Vendors.Count; i++)
                if (_sim.State.Vendors[i].Wait <= 0f) _player.Loop("vendor " + i, "Vendor_Hum", new Vector3(WorkMap.VendorFront, 0.9f, WorkMap.VendorZ[i]));

            var lift = _sim.State.Forklift;
            if (lift.Here && lift.Driver >= 0) _player.Loop("forklift", "Bus_Ride", lift.Position + Vector3.up * 0.6f, 0.6f, 1.25f + Mathf.Abs(lift.Speed) * 0.09f);
            if (lift.Here && lift.Rise != 0f) _player.Loop("forks", "Vendor_Hum", lift.Position + Vector3.up * (0.6f + lift.Height), 1f, lift.Rise > 0f ? 1.9f : 1.6f);

            var bus = _sim.State.Bus;
            if (bus.Here && _sim.Buses.At(0) != null) _player.Loop("yard bus", "Bus_Ride", bus.Position + Vector3.up, 0.9f, 0.8f + Mathf.Abs(bus.Speed) * 0.05f);

            // 고장 난 검수기는 고칠 때까지 덜컹거린다(P-233).
            if (shift.RailBroken && Time.time >= _clunk)
            {
                if (_clunk > 0f) _player.Play("Truck_Jam", WorkMap.ScannerTop, 0.45f, 1.35f);
                _clunk = Time.time + Random.Range(1.1f, 1.7f);
            }
            else if (!shift.RailBroken) _clunk = 0f;

            // 30초가 남으면 1초마다 째깍거린다. 10초부터 커진다.
            int second = shift.Phase == ShiftPhase.Working && shift.TimeLeft <= 30f ? Mathf.CeilToInt(shift.TimeLeft) : 0;
            if (second > 0 && second != _second) _player.Play("Tock", null, second <= 10 ? 1f : 0.55f);
            _second = second;
        }

        // ---------- 물건 ----------

        private void Things()
        {
            _pass++;
            bool rail = false;
            foreach (var thing in _sim.State.Things)
            {
                rail |= thing.Place == ThingPlace.Rail;
                if (!_things.TryGetValue(thing.Id, out var seen))
                {
                    seen = new Seen { Place = thing.Place };
                    _things[thing.Id] = seen;
                }
                seen.Pass = _pass;
                var was = seen.Place;
                seen.Place = thing.Place;
                float fall = seen.Fall;
                seen.Fall = thing.Place == ThingPlace.Fly ? thing.Velocity.y : 0f;
                if (thing.Type == ThingType.Invoice) continue;
                bool moving = was == ThingPlace.Toss || was == ThingPlace.Fly || was == ThingPlace.Held;
                if (thing.Place == ThingPlace.Fly && was == ThingPlace.Fly && fall < -2f && seen.Fall > fall * 0.2f) Land(thing, Mathf.Clamp01(-fall / 8f));   // 튀었다
                else if (moving && thing.Place == ThingPlace.Truck) _player.Play("Box_Load", ThingSystem.Where(thing));
                else if ((moving && thing.Place == ThingPlace.Floor) || (was == ThingPlace.Toss && thing.Place == ThingPlace.Pile)) Land(thing, was == ThingPlace.Fly ? 0.35f : 0.8f);
            }
            _gone.Clear();
            foreach (var pair in _things) if (pair.Value.Pass != _pass) _gone.Add(pair.Key);
            foreach (int id in _gone) _things.Remove(id);
            if (rail && !_sim.State.Shift.RailBroken) _player.Loop("rail", "Rail_Move", WorkMap.RailPoint(0.5f));
        }

        private void Land(SimThing thing, float volume) =>
            _player.Play(thing.Type == ThingType.Box || thing.Type == ThingType.Sack || thing.Type == ThingType.Carton ? "Box_Drop" : thing.Type == ThingType.Can || thing.Type == ThingType.Crowbar ? "Tumble" : "Drop", ThingSystem.Where(thing), volume);

        // ---------- 사람 ----------

        private static StepTracker Steps(Dictionary<int, StepTracker> all, int id)
        {
            if (!all.TryGetValue(id, out var one)) all[id] = one = new StepTracker();
            return one;
        }

        private float _chew, _sob;

        private void Players()
        {
            foreach (var p in _sim.State.Players)
            {
                if (!p.Present) continue;
                bool mine = _session.Mode == SessionMode.Playing && p.Id == _session.LocalPlayerId;
                Vector3? at = mine ? (Vector3?)null : p.Position + Vector3.up * 0.3f;
                if (p.PryHold > 0f && p.PryLocker == BarnSystem.Door) _player.Loop("pry " + p.Id, "Pry", WorkMap.BarnDoor.center, 1.2f, 0.7f);
                else if (p.PryHold > 0f && p.PryLocker >= 0) _player.Loop("pry " + p.Id, "Pry", WorkMap.LockerInside(p.PryLocker));
                Tipsy(p, at);
                if (p.Eating > 0f && Time.time >= _chew)   // 우걱우걱
                {
                    _player.Play("Pocket", at, 0.55f, 1.5f);
                    _chew = Time.time + 0.42f;
                }
                if (mine || p.Driving) continue;
                var feet = Steps(_feet, p.Id);
                bool step = feet.Move(p.Position, p.Velocity.sqrMagnitude > 14f ? _runStride : _stride);
                if (feet.Rise > 0.1f) _player.Play("Jump", at, 0.6f);
                else if (step && p.Down <= 0f && !p.Out) _player.Play(p.Sneakers ? "Step_Squeak" : "Step", at);
            }
        }

        // 술이 오르면 딸꾹거린다.
        private void Tipsy(SimPlayer p, Vector3? at)
        {
            if (p.Drunk <= 0f)
            {
                _hiccups.Remove(p.Id);
                return;
            }
            if (!_hiccups.TryGetValue(p.Id, out float next)) next = Time.time + 0.4f;
            if (Time.time >= next)
            {
                _player.Play("Hiccup", at);
                next = Time.time + Random.Range(5f, 9f);
            }
            _hiccups[p.Id] = next;
        }

        // 내 몸은 판보다 먼저 움직이므로 화면의 자리로 듣는다.
        private void Me()
        {
            var me = _session.Local;
            var control = _session.Player;
            if (me == null || control == null) return;
            if (control.Riding || control.Driving)   // 버스나 지게차에 앉아 있다
            {
                _air = 0f;
                return;
            }
            if (_body == null) _body = control.GetComponent<CharacterController>();
            var feet = Steps(_feet, me.Id);
            bool ground = _body != null && _body.isGrounded;
            var speed = _body != null ? _body.velocity : Vector3.zero;
            bool step = feet.Move(control.transform.position, new Vector2(speed.x, speed.z).sqrMagnitude > 14f ? _runStride : _stride);
            if (!ground)
            {
                if (_air <= 0f && speed.y > 2f) _player.Play("Jump");
                _air += Time.deltaTime;
            }
            else
            {
                if (_air > _airSeconds) _player.Play("Box_Drop", null, Mathf.Clamp(_air, 0.2f, 0.7f), 1.5f);
                else if (step && me.Down <= 0f && !me.Out) _player.Play(me.Sneakers ? "Step_Squeak" : "Step", null, 0.8f);
                _air = 0f;
            }

            // 던지려고 힘을 모은다. 톡 던질 때는 들리지 않는다.
            bool charging = _session.ThrowCharge > 0.12f;
            if (charging && !_charging) _charge = _player.Play("Charge");
            else if (!charging && _charging) _player.Stop(_charge, "Charge");
            _charging = charging;

            if (_sim.Bosses.OnEdge(me)) _player.Loop("ear", "Ear_Ring");   // 한 대만 더 맞으면 기절한다
        }

        // ---------- AI ----------

        private void Workers()
        {
            bool cheer = _sim.State.Shift.Phase == ShiftPhase.Clearing && _sim.State.Shift.Met;
            foreach (var w in _sim.State.Workers)
            {
                var at = w.Position + Vector3.up * 0.4f;
                if (w.Meal == DinerState.Crying && w.Path.Count == 0 && Time.time >= _sob)   // 식판을 잃고 훌쩍인다
                {
                    _player.Play("Sniff", at, 0.8f, 1.25f);
                    _sob = Time.time + Random.Range(0.7f, 1.6f);
                }
                if (Steps(_paws, w.Id).Move(w.Position, _stride) && w.Down <= 0f) _player.Play("Step", at, 0.55f);
                if (!_minds.TryGetValue(w.Id, out var mind)) _minds[w.Id] = mind = new Mind { Mood = w.Mood, Seeing = w.Seeing >= 0, Panic = w.Panic > 0f };
                bool seeing = w.Seeing >= 0, panic = w.Panic > 0f;
                if (w.Mood == WorkerMood.Angry && mind.Mood == WorkerMood.Calm) _player.Play(mind.Seeing ? "Squeal" : "Angry", at);
                else if (w.Mood == WorkerMood.Calm && mind.Mood != WorkerMood.Calm) _player.Play("Snort", at);
                else if (seeing && !mind.Seeing && w.Mood == WorkerMood.Calm) _player.Play("Sniff", at);
                if (cheer && w.Mood == WorkerMood.Calm && !WorkerSystem.Rests(w) && w.Stun <= 0f && w.Down <= 0f && Random.value < Time.deltaTime * 0.8f) _player.Play("Squeak", at, 0.7f);   // 환호
                if (panic && !mind.Panic) _player.Play("Squeal", at, 0.6f);
                if (w.Mood == WorkerMood.Chase && Time.time >= mind.Next)
                {
                    if (mind.Mood == WorkerMood.Chase) _player.Play("Angry", at, 0.8f);
                    mind.Next = Time.time + Random.Range(1.1f, 1.8f);
                }
                mind.Mood = w.Mood;
                mind.Seeing = seeing;
                mind.Panic = panic;
            }
        }

        // ---------- 흡연장 아저씨 ----------

        private void Boss()
        {
            var boss = _sim.State.Boss;
            var at = boss.Position + Vector3.up * 0.9f;
            if (boss.Here && _boss.Move(boss.Position, _bossStride)) _player.Play("Step", at, 1.6f, 0.6f);
            if (boss.Stage == BossStage.Windup && _stage != BossStage.Windup && !_fresh)
                _player.Play(boss.Attack == BossAttack.Smoke ? "Boss_Inhale" : boss.Attack == BossAttack.Donut ? "Boss_Puff" : "Swing_Heavy", at);
            _stage = boss.Stage;
            if (boss.Fighting && boss.MaxHp > 0 && boss.Hp * 3 <= boss.MaxHp) _player.Loop("boss", "Boss_Pant", at);
            foreach (var hazard in boss.Hazards)
            {
                if (hazard.Id < _hazard) continue;
                _hazard = hazard.Id + 1;
                if (hazard.Kind == BossAttack.Donut) _player.Play("Donut", hazard.Position);
            }
        }
    }
}
