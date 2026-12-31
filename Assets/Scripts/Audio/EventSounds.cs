using UnityEngine;

namespace Assets.Scripts
{
    // 판의 사건(SimEvent)을 소리로 바꾼다.
    public sealed class EventSounds
    {
        private readonly GameSession _session;
        private readonly SoundPlayer _player;
        private GameSim _sim;
        private bool _slap, _crowbar;      // 이번 프레임에 누가 손을, 빠루를 휘둘렀다. 맞은 소리를 고를 때 쓴다

        public EventSounds(GameSession session, SoundPlayer player)
        {
            _session = session;
            _player = player;
        }

        public void Tick(GameSim sim)
        {
            _sim = sim;
            _slap = _crowbar = false;
            foreach (var e in _session.FrameEvents)
            {
                if (e.Type == SimEventType.Slapped || e.Type == SimEventType.WorkerSlapped || e.Type == SimEventType.BossSlapped || (e.Type == SimEventType.LadyAttacked && e.Id == (int)LadyAttack.Paddle)) _slap = true;
                else if (e.Type == SimEventType.CrowbarSwung) _crowbar = true;
            }
            foreach (var e in _session.FrameEvents) Hear(e);
        }

        // 내가 낸 소리는 치우치지 않게 어디서나 같은 크기로 튼다.
        private bool Mine(int id) => _session.Mode == SessionMode.Playing && id >= 0 && id == _session.LocalPlayerId;

        private Vector3? Body(int id)
        {
            if (id < 0 || id >= _sim.State.Players.Count || Mine(id)) return null;
            return _sim.State.Players[id].Position + Vector3.up * 0.6f;
        }

        private Vector3 Worker(int id)
        {
            foreach (var w in _sim.State.Workers) if (w.Id == id) return w.Position + Vector3.up * 0.6f;
            return Vector3.zero;
        }

        private static Vector3 Truck(int lane) => new Vector3(WorkMap.LaneX(lane), 1.2f, WorkMap.TruckBack + 1f);
        private static Vector3 Vendor(int index) => new Vector3(WorkMap.VendorFront, 0.9f, WorkMap.VendorZ[index]);

        // 손으로 한 일. AI가 하면 작게 들린다.
        private void Hand(string key, SimEvent e, float volume = 1f)
        {
            if (Mine(e.PlayerId)) _player.Play(key, null, volume);
            else _player.Play(key, e.To, e.PlayerId < 0 ? volume * 0.5f : volume);
        }

        // 무엇에 맞았는지에 맞는 소리
        private void Blow(Vector3? at)
        {
            if (_slap) _player.Play("Slap", at);
            else if (_crowbar) _player.Play("Crowbar_Hit", at);
            else _player.Play("Box_Drop", at);
        }

        // 깨지는 소리. 물건마다 다르다(P-235)
        private void Broke(SimEvent e)
        {
            var kind = (GoodsKind)Mathf.RoundToInt(e.Amount);
            if (kind == GoodsKind.Milk)
            {
                _player.Play("Pop", e.To, 1.2f, 0.6f);
                _player.Play("Slide", e.To, 1f, 0.8f);
            }
            else if (kind == GoodsKind.Grape)
            {
                _player.Play("Pop", e.To, 1f, 1.4f);
                _player.Play("Drop", e.To, 1.2f, 0.7f);
            }
            else
            {
                _player.Play("Tumble", e.To, 1.2f, 1.7f);
                _player.Play("Truck_Reject", e.To, 0.5f, 1.8f);
            }
            if (e.Key != null) _player.Play("Box_Drop", e.To);
        }

        private void Hear(SimEvent e)
        {
            var boss = _sim.State.Boss.Position + Vector3.up * 0.8f;
            switch (e.Type)
            {
                // 손
                case SimEventType.ThingPicked: Hand("Pick", e); break;
                case SimEventType.ThingThrown: Hand("Swing", e); break;
                case SimEventType.PocketUsed: if (Mine(e.PlayerId)) _player.Play("Pocket"); break;
                case SimEventType.InvoicePrinted: _player.Play("Print", WorkMap.PrinterSlot); break;
                case SimEventType.PrinterEmpty: _player.Play("Vendor_Click", WorkMap.PrinterSlot, 1f, 0.8f); break;
                case SimEventType.PrinterFilled: _player.Play("Card", WorkMap.PrinterSlot, 1f, 0.8f); break;
                case SimEventType.ActionFailed: if (Mine(e.PlayerId)) _player.Play((FailReason)Mathf.RoundToInt(e.Amount) == FailReason.CartonTied ? "Slide" : "Refuse"); break;
                case SimEventType.MachineHit:
                    if (e.Amount > 0.5f) break;   // 고장 난 검수기를 때린 소리는 RailStruck과 RailFixed가 낸다
                    Blow(e.To);
                    _player.Play("Truck_Reject", e.To, 0.35f, 1.3f);
                    break;
                case SimEventType.InvoiceTrashed: _player.Play("Pocket", WorkMap.Trash.center, 0.9f, 1.2f); break;
                case SimEventType.InvoiceStepped: _player.Play("Slide", e.To, 1f, 1.35f); break;
                case SimEventType.CartonUntied:
                    Hand("Pop", e, 0.9f);
                    Hand("Pocket", e, 0.8f);
                    break;
                case SimEventType.PlayerBounced: _player.Play("Squeak", Body(e.PlayerId)); break;
                case SimEventType.CartonOpened: _player.Play("Post", e.To, 1f, 0.75f); break;
                case SimEventType.GoodsPacked: Hand("Box_Drop", e, 0.7f); break;
                case SimEventType.WrapAdded: _player.Play("Pocket", e.To, 1f, 1.3f); break;
                case SimEventType.GoodsBroke: Broke(e); break;
                case SimEventType.LabelHit: _player.Play("Pop", Mine(e.PlayerId) ? (Vector3?)null : e.To, 0.8f, 1.2f); break;
                case SimEventType.LabelMissed: _player.Play("Refuse", Mine(e.PlayerId) ? (Vector3?)null : e.To); break;
                case SimEventType.LabelDropped: Hand("Slide", e, 0.8f); break;
                case SimEventType.BoxLabeled:
                    Hand("Slap", e, 0.5f);
                    Hand("Post", e, 0.7f);
                    Hand("Scan", e);
                    break;
                case SimEventType.LabelRefused:
                    Hand("Slide", e);
                    break;

                // 레일과 트럭
                case SimEventType.RailAccepted: _player.Play("Drop", e.To, 0.8f); break;
                case SimEventType.RailRejected: _player.Play("Rail_Spit", e.To); break;
                case SimEventType.GoodsInspected: _player.Play("Rail_Done", WorkMap.RailPoint(1f)); break;
                case SimEventType.RailStruck:
                    Blow(e.To);
                    _player.Play("Truck_Reject", e.To, 0.5f, 1.2f);
                    break;
                case SimEventType.RailBroke:
                    _player.Play("Truck_Jam", e.To, 1f, 0.8f);
                    _player.Play("Rail_Spit", e.To, 0.8f, 0.7f);
                    break;
                case SimEventType.RailFixed:
                    Blow(e.To);
                    _player.Play("Shutter", e.To, 0.7f, 1.5f);   // 다시 도는 소리
                    break;
                case SimEventType.TruckRejected: _player.Play("Truck_Reject", e.To); break;
                case SimEventType.FreightReturned: _player.Play("Truck_Reject", e.To, 0.7f); break;
                case SimEventType.StackFell: _player.Play("Stack_Fall", e.To); break;
                case SimEventType.TruckArrived: _player.Play("Truck_Arrive", Truck(e.Id)); break;
                case SimEventType.TruckHorn: _player.Play("Horn", Truck(e.Id)); break;
                case SimEventType.TruckClosing: _player.Play("Truck_Door", Truck(e.Id)); break;
                case SimEventType.TruckJammed: _player.Play("Truck_Jam", Truck(e.Id)); break;
                case SimEventType.TruckSoon: _player.Play("Truck_Leave", Truck(e.Id), 0.7f, 1.3f); break;   // 부르릉(임시 소리)
                case SimEventType.TruckLeft: _player.Play("Truck_Leave", Truck(e.Id)); break;

                // 근무의 흐름
                case SimEventType.ShiftStarted: _player.Play("Shift_Start"); break;
                case SimEventType.ShiftEnded: _player.Play(_sim.State.Shift.Met ? "Shift_End" : "Shift_End_Low"); break;   // 온 트럭의 4분의 3 이상을 보냈는지에 따라 다르다(P-220, P-263)
                case SimEventType.BreakStarted: _player.Play("Break"); break;
                case SimEventType.CardStamped:
                    _player.Play("Card", Mine(e.PlayerId) ? (Vector3?)null : WorkMap.Card.center);
                    _player.Play("Ui_Stamp", Mine(e.PlayerId) ? (Vector3?)null : WorkMap.Card.center);
                    break;

                // 강화와 직원(임시 소리)
                case SimEventType.PrinterUpgraded:
                case SimEventType.StaffTrained: _player.Play("Ui_Stamp", Mine(e.PlayerId) ? (Vector3?)null : e.To); break;
                case SimEventType.StaffHired: _player.Play("Locker_Open", Mine(e.PlayerId) ? (Vector3?)null : e.To); break;

                // 퇴근
                case SimEventType.HomeTime: _player.Play("Bus_Horn"); break;
                case SimEventType.SackLoaded: Hand("Box_Load", e); break;
                case SimEventType.BusBoarded: Hand("Card", e); break;

                // 때리고 맞기
                case SimEventType.Slapped: _player.Play("Swing", Body(e.PlayerId)); break;
                case SimEventType.CrowbarSwung: _player.Play("Swing_Heavy", Body(e.PlayerId)); break;
                case SimEventType.WorkerSlapped: _player.Play("Swing", Worker(e.Id)); break;
                case SimEventType.PlayerHit:
                    Blow(Body(e.PlayerId));
                    _player.Play("Squeak", Body(e.PlayerId));
                    break;
                case SimEventType.PlayerRodeBack: _player.Play("Box_Drop", Body(e.PlayerId)); break;   // 데구루루 소리를 만들면 바꾼다
                case SimEventType.PlayerFell:
                    if (_slap) _player.Play("Slap", Body(e.PlayerId));
                    _player.Play("Fall", Body(e.PlayerId));
                    _player.Play("Squeak", Body(e.PlayerId));
                    break;
                case SimEventType.PlayerFlung:
                    _player.Play("Crowbar_Hit", Body(e.PlayerId));
                    _player.Play("Squeal", Body(e.PlayerId), 0.8f);
                    break;
                case SimEventType.WorkerHit:
                    Blow(Worker(e.Id));
                    if (e.Amount > 0.5f) _player.Play("Fall", Worker(e.Id), 0.8f);
                    _player.Play("Squeak", Worker(e.Id));
                    break;

                // 쉬는 곳
                case SimEventType.CigarStolen: _player.Play("Pop", Mine(e.PlayerId) ? (Vector3?)null : e.To); break;
                case SimEventType.CigarFlew: _player.Play("Cigar_Fly", e.To); break;
                case SimEventType.VendorPressed: _player.Play("Vendor_Press", Vendor(e.Id)); break;
                case SimEventType.VendorClicked: _player.Play("Vendor_Click", Vendor(e.Id)); break;
                case SimEventType.DrinkStarted: _player.Play("Drink", Body(e.PlayerId)); break;
                case SimEventType.LockerOpened:
                    _player.Play("Locker_Open", e.To);
                    _player.Play(Filled(e.Id) ? "Shine" : "Empty", e.To);
                    break;
                case SimEventType.LootTaken: _player.Play((int)e.Amount == (int)LootKind.Sneakers ? "Shine" : "Pick", Mine(e.PlayerId) ? (Vector3?)null : e.To); break;

                // 곡식창고. 있는 소리의 높낮이를 바꿔 임시로 쓴다.
                case SimEventType.BarnOpened:
                    _player.Play("Locker_Open", e.To, 1.2f, 0.6f);
                    _player.Play("Box_Drop", e.To, 1.2f, 0.5f);
                    _player.Play("Shine", e.To);
                    break;
                case SimEventType.WorkerFed:
                    _player.Play("Tumble", Worker(e.Id), 0.8f, 1.9f);   // 오도독
                    _player.Play("Shine", Worker(e.Id), 0.7f, 1.2f);
                    break;
                case SimEventType.WorkerRefused: _player.Play("Snort", Worker(e.Id), 0.8f, 1.2f); break;
                case SimEventType.WorkerSlowed: _player.Play("Snort", Worker(e.Id), 0.8f, 0.65f); break;   // 하품

                // 흡연장 아저씨
                case SimEventType.BossStarted: _player.Play("Boss_Start", boss); break;
                case SimEventType.BossSnubbed: _player.Play(e.Amount > 0.5f ? "Boss_Hurt" : "Boss_Snort", boss); break;
                case SimEventType.BossHurt:
                    Blow(boss);
                    _player.Play("Boss_Hurt", boss);
                    break;
                case SimEventType.BossAttacked:
                    if (e.Id == (int)BossAttack.Smoke) _player.Play("Boss_Blow", boss);
                    else if (e.Id == (int)BossAttack.Butt) _player.Play("Cigar_Fly", boss);
                    break;
                case SimEventType.BossSlapped: _player.Play(e.PlayerId >= 0 ? "Boss_Slap" : "Swing_Heavy", boss); break;
                case SimEventType.BossBeaten: _player.Play("Boss_Beaten", boss); break;
                case SimEventType.BossTriumphed: _player.Play("Boss_Laugh", boss); break;

                // 식당. 아주머니의 목소리와 냄비 소리는 있는 소리의 높낮이를 바꿔 임시로 쓴다.
                case SimEventType.LunchStarted: _player.Play("Shift_Start", null, 0.7f, 1.3f); break;
                case SimEventType.TraySnatched: _player.Play("Squeal", e.To, 0.7f, 1.1f); break;
                case SimEventType.TraySpilled:
                    _player.Play("Tumble", e.To, 1f, 1.3f);
                    _player.Play("Slide", e.To, 0.6f, 0.8f);
                    break;
                case SimEventType.EatFinished: _player.Play("Shine", Mine(e.PlayerId) ? (Vector3?)null : e.To, 0.5f, 1.3f); break;
                case SimEventType.LadyBanged:   // 화날수록 크게 친다
                    _player.Play("Crowbar_Hit", e.To + Vector3.up, 0.5f + e.Amount * 0.12f, 1.5f);
                    if (e.Amount > 1.5f) _player.Play("Angry", e.To + Vector3.up, 0.5f + e.Amount * 0.1f, 0.7f);
                    break;
                case SimEventType.LadyStarted: _player.Play("Boss_Start", e.To + Vector3.up, 1f, 1.35f); break;
                case SimEventType.LadyReady:
                    if (e.Id == (int)LadyAttack.Ladle || e.Id == (int)LadyAttack.Tray) _player.Play("Pick", e.To + Vector3.up, 1.2f, 0.8f);
                    else _player.Play("Angry", e.To + Vector3.up, 0.9f, 0.7f);
                    break;
                case SimEventType.LadyAttacked:
                    _player.Play("Swing_Heavy", e.To + Vector3.up, 1f, 1.2f);
                    if (e.Id == (int)LadyAttack.Dish) _player.Play("Slide", e.To + Vector3.up, 1f, 0.7f);
                    break;
                case SimEventType.LadyBlocked:
                    _player.Play("Crowbar_Hit", e.To + Vector3.up, 1f, 0.75f);
                    _player.Play("Truck_Reject", e.To + Vector3.up, 0.5f, 1.4f);
                    break;
                case SimEventType.LadyHurt:
                    Blow(e.To + Vector3.up);
                    _player.Play("Angry", e.To + Vector3.up, 0.9f, 0.8f);
                    break;
                case SimEventType.LadyShotGone:
                case SimEventType.TrayBounced: _player.Play("Tumble", e.To, 1f, e.Id == (int)LadyAttack.Ladle && e.Type == SimEventType.LadyShotGone ? 1.7f : 1.2f); break;
                case SimEventType.LadyBeaten:
                    _player.Play("Shift_End", null, 0.8f);
                    _player.Play("Boss_Beaten", e.To + Vector3.up, 0.8f, 1.35f);
                    break;
                case SimEventType.LadyTriumphed: _player.Play("Boss_Laugh", e.To + Vector3.up, 0.8f, 1.4f); break;

                // 지게차. 있는 소리의 높낮이를 바꿔 임시로 쓴다.
                case SimEventType.ForkliftMounted: _player.Play("Card", e.To + Vector3.up, 1f, 0.7f); break;
                case SimEventType.ForkliftBumped:
                    _player.Play("Box_Drop", e.To, 1f, 0.6f);
                    _player.Play("Truck_Reject", e.To, 0.6f, 0.8f);
                    break;
                case SimEventType.CarSkewered:
                    _player.Play("Crowbar_Hit", e.To, 1.3f, 0.55f);
                    _player.Play("Truck_Jam", e.To, 1f, 0.7f);
                    _player.Play("Stack_Fall", e.To, 0.9f, 1.2f);
                    break;

                case SimEventType.CarShaken:
                    _player.Play("Truck_Jam", e.To, 1f, 1.1f);
                    _player.Play("Stack_Fall", e.To, 1f, 0.8f);
                    break;
                case SimEventType.CarKnocked: _player.Play("Crowbar_Hit", e.To, Mathf.Clamp(e.Amount / 6f, 0.4f, 1.2f), 0.6f); break;
                case SimEventType.BusMounted: _player.Play(e.Id == 0 ? "Bus_Door" : "Card", e.To + Vector3.up, 0.8f); break;
                case SimEventType.BusBumped:
                    _player.Play("Box_Drop", e.To, 1.2f, 0.45f);
                    _player.Play("Truck_Jam", e.To, 0.8f, 0.6f);
                    break;

                case SimEventType.PlayerCoughed: _player.Play("Cough", Body(e.PlayerId)); break;
                case SimEventType.PlayerHopped: _player.Play("Squeal", Body(e.PlayerId), 0.8f); break;
                case SimEventType.PlayerFainted:
                    Blow(Body(e.PlayerId));
                    _player.Play("Faint", Body(e.PlayerId));
                    break;
                case SimEventType.PlayerWoke:
                    _player.Play("Woke", Body(e.PlayerId));
                    _player.Play("Squeak", Body(e.PlayerId), 0.7f);
                    break;
            }
        }

        private bool Filled(int locker)
        {
            foreach (var thing in _sim.State.Things) if (thing.Place == ThingPlace.Locker && thing.Slot == locker) return true;
            return false;
        }
    }
}
