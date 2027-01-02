using UnityEngine;

namespace Assets.Scripts
{
    // 조준점이 무엇에 닿았는지 찾는다. 규칙(HandSystem)과 화면(WorkHud의 이름과 누를 키)이 같은 계산을 쓴다. 상태를 바꾸지 않는다.
    public sealed class AimSystem
    {
        private readonly GameSim _sim;

        public AimSystem(GameSim sim)
        {
            _sim = sim;
        }

        public static Vector3 Eye(Vector3 feet) => feet + Vector3.up * WorkMap.EyeHeight;
        public static Vector3 Look(float yaw, float pitch) => Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;

        // held: 손에 든 것(빈손이면 null). reach: 닿는 거리.
        public AimHit Find(Vector3 eye, Vector3 look, SimThing held, float reach)
        {
            var ray = new Ray(eye, look);
            float wall = reach;
            foreach (var solid in WorkMap.Solids) wall = Mathf.Min(wall, Enter(solid, ray));
            float barn = _sim.State.BarnOpen ? float.MaxValue : Enter(WorkMap.BarnDoor, ray);   // 닫힌 창고 문도 벽이다
            wall = Mathf.Min(wall, barn);
            var best = new AimHit { Kind = AimKind.None, Thing = -1, Lane = -1, Distance = Mathf.Min(reach, wall + 0.15f) };

            if (_sim.State.Shift.Phase == ShiftPhase.Break)
            {
                Station(ref best, _sim.State.Shift.Leaving ? AimKind.Bus : AimKind.Card, _sim.State.Shift.Leaving ? WorkMap.BusDoor : WorkMap.Card, ray);
                if (!_sim.State.Shift.Leaving)
                {
                    Machine(ref best, ray);
                    Upgrade(ref best, SimPanel.Scanner, WorkMap.Scanner, ray);
                    Upgrade(ref best, SimPanel.Table, WorkMap.TableBody, ray);
                    Upgrade(ref best, SimPanel.Computer, WorkMap.Computer, ray);
                }
            }
            float lift = _sim.Forklifts.Touch(ray);
            if (lift < best.Distance) best = new AimHit { Kind = AimKind.Forklift, Thing = -1, Lane = -1, Distance = lift };
            float bus = _sim.Buses.Touch(ray);
            if (bus < best.Distance) best = new AimHit { Kind = AimKind.BusCab, Thing = -1, Lane = -1, Distance = bus };
            // 자판기와 담배는 손에 든 것이 있어도 된다(SYS-10 2번, SYS-12 3번).
            for (int i = 0; i < WorkMap.VendorZ.Length; i++)
            {
                float t = Enter(WorkMap.Vendor(i), ray);
                if (t < best.Distance) best = new AimHit { Kind = AimKind.Vendor, Thing = -1, Lane = i, Distance = t };
            }
            foreach (var w in _sim.State.Workers)
            {
                if (!w.Smoking || w.Down > 0f) continue;
                float t = Ball(w.Position + Vector3.up * 0.62f, 0.38f, ray);
                if (t < best.Distance) best = new AimHit { Kind = AimKind.Cigar, Thing = -1, Lane = w.Id, Distance = t };
            }
            if (_sim.State.Boss.Stage == BossStage.Idle)
            {
                float t = Ball(_sim.State.Boss.Position + Vector3.up * 0.85f, 0.45f, ray);
                if (t < best.Distance) best = new AimHit { Kind = AimKind.Boss, Thing = -1, Lane = -1, Distance = t };
            }
            // 사물함은 쉬는 시간에, 빈손이거나 빠루를 들었을 때만 만진다. 열린 칸은 든 것이 있어야 닿는다(SYS-11).
            if (_sim.State.Shift.Phase == ShiftPhase.Break && (held == null || held.Type == ThingType.Crowbar))
                for (int i = 0; i < _sim.State.Lockers.Count; i++)
                {
                    if (_sim.Lockers.Sealed(i)) continue;
                    bool open = _sim.Lockers.IsOpen(i);
                    float t = Enter(WorkMap.Locker(i), ray);
                    if (t >= best.Distance) continue;
                    var inside = open ? _sim.Lockers.Inside(i) : null;
                    if (open && inside == null) continue;
                    best = new AimHit { Kind = open ? AimKind.Loot : AimKind.Locker, Thing = open ? inside.Id : -1, Lane = i, Distance = t };
                }
            // 곡식창고도 같다. 문을 따고, 열린 뒤에는 쉬는 시간에만 해바라기씨를 꺼낸다(SYS-14).
            if (_sim.State.Shift.Phase == ShiftPhase.Break && (held == null || held.Type == ThingType.Crowbar))
            {
                if (barn < best.Distance) best = new AimHit { Kind = AimKind.Barn, Thing = -1, Lane = -1, Distance = barn };
                foreach (var thing in _sim.State.Things)
                {
                    if (thing.Place != ThingPlace.Barn) continue;
                    float t = Ball(thing.Position, 0.24f, ray);
                    if (t < best.Distance) best = new AimHit { Kind = AimKind.Loot, Thing = thing.Id, Lane = -1, Distance = t };
                }
            }
            if (BarnSystem.IsSeed(held))   // 안 먹는 AI를 봐도 닿은 것으로 보고, 누르면 까닭을 알린다(BarnSystem.Why)
                foreach (var w in _sim.State.Workers)
                {
                    if (w.Smoking || w.Meal != DinerState.None) continue;
                    float t = Ball(w.Position + Vector3.up * 0.55f, 0.42f, ray);
                    if (t < best.Distance) best = new AimHit { Kind = AimKind.Feed, Thing = -1, Lane = w.Id, Distance = t };
                }
            if (held == null)
            {
                if (_sim.State.Shift.Lunch)
                {
                    if (!_sim.State.Lady.Fighting) Station(ref best, AimKind.Counter, WorkMap.CounterArea, ray);
                    foreach (var w in _sim.State.Workers)   // 식판을 보거나 먹는 AI를 봐도 뺏는다
                    {
                        if (!CafeSystem.CanTouch(w)) continue;
                        float t = Mathf.Min(Ball(WorkMap.PlateSpot(w.Seat), 0.3f, ray), Ball(w.Position + Vector3.up * 0.6f, 0.36f, ray));
                        if (t < best.Distance) best = new AimHit { Kind = AimKind.Meal, Thing = -1, Lane = w.Id, Distance = t };
                    }
                }
                foreach (var thing in _sim.State.Things)
                {
                    if (thing.Place == ThingPlace.Held || thing.Place == ThingPlace.Pocket || thing.Place == ThingPlace.Locker || thing.Place == ThingPlace.Barn || (thing.Type == ThingType.Can && thing.EmptyDrink) || (thing.Type == ThingType.Tray && thing.Meal != MealState.Full) || thing.Place == ThingPlace.Rail || thing.Place == ThingPlace.Printer || thing.Place == ThingPlace.Printing) continue;
                    if (thing.Place == ThingPlace.Truck && !_sim.Trucks.CanTouch(thing.Truck)) continue;
                    if (thing.Place == ThingPlace.Toss && thing.Cover > 0f) continue;   // 깊이 묻힐 물건은 내려앉은 뒤부터 판다
                    float t = Distance(thing, ray);
                    if (t < best.Distance) best = new AimHit { Kind = AimKind.Thing, Thing = thing.Id, Lane = -1, Distance = t };
                }
                if (_sim.State.Shift.Phase != ShiftPhase.Break) Machine(ref best, ray);
                Station(ref best, AimKind.CartonPile, WorkMap.CartonPile, ray);
                Station(ref best, AimKind.PaperPile, WorkMap.PaperPile, ray);
                Station(ref best, AimKind.WrapPile, WorkMap.WrapPile, ray);
                return best;
            }

            if (held.Type == ThingType.Goods || held.Type == ThingType.Box || held.Type == ThingType.Carton || held.Type == ThingType.Wrap || held.Type == ThingType.Invoice) Table(ref best, held, ray);
            if (held.Type == ThingType.Carton)
            {
                Station(ref best, AimKind.CartonPile, WorkMap.CartonPile, ray);
                if (held.Loose && held.Count < _sim.Tuning.BundleSheets)
                    foreach (var thing in _sim.State.Things)
                    {
                        if (thing.Type != ThingType.Carton || !thing.Loose || (thing.Place != ThingPlace.Floor && thing.Place != ThingPlace.Fly)) continue;
                        float t = Distance(thing, ray);
                        if (t < best.Distance) best = new AimHit { Kind = AimKind.Thing, Thing = thing.Id, Lane = -1, Distance = t };
                    }
            }
            if (held.Type == ThingType.Wrap) Station(ref best, AimKind.WrapPile, WorkMap.WrapPile, ray);
            if (held.Type == ThingType.PaperPack)
            {
                Station(ref best, AimKind.PaperPile, WorkMap.PaperPile, ray);
                Station(ref best, AimKind.Terminal, WorkMap.PaperCabinet(_sim.State.CabinetLevel), ray);
            }
            if (ThingSystem.Bundle(held)) return best;

            if (held.Type == ThingType.Crowbar || held.Type == ThingType.Loot || held.Type == ThingType.Sack || held.Type == ThingType.Tray) return best;   // 레일과 트럭에 넣지 않는다

            if (held.Type == ThingType.Invoice)
            {
                if (_sim.State.Shift.Phase != ShiftPhase.Break) Machine(ref best, ray);
                Station(ref best, AimKind.Trash, WorkMap.Trash, ray);
                foreach (var thing in _sim.State.Things)
                {
                    bool paper = thing.Type == ThingType.Invoice && (thing.Place == ThingPlace.Floor || thing.Place == ThingPlace.Fly);
                    bool loose = thing.Type == ThingType.Box && !thing.Foreign && thing.Place == ThingPlace.Floor;   // 붙일 수 없지만 누르면 까닭을 알린다
                    if (!paper && !loose && !LabelSystem.Bare(thing)) continue;
                    float t = Distance(thing, ray);
                    if (t < best.Distance) best = new AimHit { Kind = paper ? AimKind.Thing : AimKind.Label, Thing = thing.Id, Lane = -1, Distance = t };
                }
            }
            if (held.Holder >= 0 && held.Holder < _sim.State.Players.Count)   // 물건 들기를 올렸으면 같은 것을 더 집는다(P-269)
                foreach (var thing in _sim.State.Things)
                {
                    if (thing.Type != held.Type || thing.Cover > 0f || !_sim.Hands.CanAdd(_sim.State.Players[held.Holder], held, thing)) continue;
                    if (thing.Place == ThingPlace.Held || thing.Place == ThingPlace.Rail || thing.Place == ThingPlace.Table || thing.Place == ThingPlace.Truck || thing.Place == ThingPlace.Toss) continue;
                    float t = Distance(thing, ray);
                    if (t < best.Distance) best = new AimHit { Kind = AimKind.Thing, Thing = thing.Id, Lane = -1, Distance = t };
                }
            Station(ref best, AimKind.RailIn, WorkMap.RailIn, ray);
            for (int lane = 0; lane < WorkMap.Lanes; lane++)
            {
                var truck = _sim.Trucks.At(lane);
                if (truck == null || !_sim.Trucks.CanTouch(truck.Serial)) continue;
                float t = Enter(WorkMap.Bed(lane), ray);
                if (t >= best.Distance) continue;
                var point = BedPoint(truck.Serial, lane, ray, reach);
                if (point.z < WorkMap.TruckBack) continue;   // 짐칸 안에서 밖을 보고 있다
                best = new AimHit { Kind = AimKind.Truck, Thing = -1, Lane = lane, Distance = t, Point = point };
            }
            return best;
        }

        private static void Upgrade(ref AimHit best, SimPanel panel, Bounds area, Ray ray)
        {
            float t = Enter(area, ray);
            if (t < best.Distance) best = new AimHit { Kind = AimKind.Upgrade, Thing = -1, Lane = (int)panel, Distance = t };
        }

        // 입에서 늘어진 종이가 몸통보다 앞에 있다. 쉬는 시간에는 세 자리에서 같은 창을 연다.
        private void Machine(ref AimHit best, Ray ray)
        {
            var state = _sim.State;
            bool upgrade = state.Shift.Phase == ShiftPhase.Break && !state.Shift.Leaving;
            // 같은 틱에 친구가 마지막 장을 가져가도 수령 입력으로 타자기를 열지 않는다.
            if (!upgrade && (state.Shift.Phase == ShiftPhase.Working || _sim.Printer.Hanging != null))
            {
                Station(ref best, AimKind.Printer, new Bounds(WorkMap.PrinterSlot + new Vector3(.083f, -.11f, 0f), new Vector3(.24f, .33f, .62f)), ray);
                Station(ref best, AimKind.Printer, WorkMap.PrinterFace, ray);
            }
            if (!upgrade && state.Shift.Phase != ShiftPhase.Working) return;
            Station(ref best, AimKind.Terminal, WorkMap.Typewriter, ray);
            Station(ref best, AimKind.Terminal, WorkMap.PressBody(state.PrinterLevel), ray);
            if (upgrade) Station(ref best, AimKind.Terminal, WorkMap.PrinterFace, ray);
            Station(ref best, upgrade ? AimKind.Terminal : AimKind.Magazine, WorkMap.PaperCabinet(state.CabinetLevel), ray);
        }

        // 포장 테이블의 자리. 놓을 수 없어도 닿은 것으로 보고, 누르면 까닭을 알린다(PackSystem.Why).
        private void Table(ref AimHit best, SimThing held, Ray ray)
        {
            var table = _sim.State.Table;
            for (int i = 0; i < table.Count; i++)
            {
                var box = _sim.Pack.BoxAt(i);
                if (held.Foreign || (held.Type == ThingType.Invoice && LabelSystem.Bare(box))) continue;   // 송장을 붙일 수 있는 상자는 Label이다
                float t = Enter(WorkMap.TableArea(i), ray);
                if (t < best.Distance) best = new AimHit { Kind = AimKind.Table, Thing = box != null ? box.Id : -1, Lane = i, Distance = t };
            }
        }

        // 짐칸에서 가리킨 자리: 바닥, 벽, 쌓인 상자 가운데 먼저 닿는 곳. 아무것에도 닿지 않으면 손이 닿는 끝이다.
        private Vector3 BedPoint(int serial, int lane, Ray ray, float reach)
        {
            var bed = WorkMap.Bed(lane);
            Vector3 from = ray.origin, look = ray.direction;
            float far = reach;
            if (look.y < -0.001f) far = Mathf.Min(far, Mathf.Max(0f, (from.y - WorkMap.BedFloor) / -look.y));
            if (look.x > 0.001f) far = Mathf.Min(far, Mathf.Max(0f, (bed.max.x - from.x) / look.x));
            if (look.x < -0.001f) far = Mathf.Min(far, Mathf.Max(0f, (bed.min.x - from.x) / look.x));
            if (look.z > 0.001f) far = Mathf.Min(far, Mathf.Max(0f, (bed.max.z - from.z) / look.z));
            SimThing touched = null;
            foreach (var thing in _sim.State.Things)
            {
                if (thing.Truck != serial || !TruckSystem.InBed(thing)) continue;
                float t = Distance(thing, ray);
                if (t >= far) continue;
                far = t;
                touched = thing;
            }
            var point = from + look * far;
            if (touched == null) return point;
            float top = ThingSystem.Where(touched).y + WorkMap.BoxHalf;
            if (point.y > top - 0.06f) return new Vector3(point.x, top + 0.02f, point.z);   // 윗면: 그 위에
            var flat = new Vector3(look.x, 0f, look.z).normalized;
            return point - flat * (WorkMap.BoxHalf + 0.03f);                                // 옆면: 그 앞에
        }

        // 이름을 띄울 물건(P-131). 손이 닿지 않아도 3m까지 본다.
        public SimThing Named(Vector3 eye, Vector3 look, float reach)
        {
            var hit = Find(eye, look, null, reach);
            return hit.Kind == AimKind.Thing || hit.Kind == AimKind.Loot ? _sim.Thing(hit.Thing) : null;
        }

        private static void Station(ref AimHit best, AimKind kind, Bounds area, Ray ray)
        {
            float t = Enter(area, ray);
            if (t < best.Distance) best = new AimHit { Kind = kind, Thing = -1, Lane = -1, Distance = t };
        }

        // 상자 모양 자리에 들어가는 거리. 눈이 안에 있으면 0, 닿지 않으면 아주 먼 값.
        private static float Enter(Bounds area, Ray ray)
        {
            if (area.Contains(ray.origin)) return 0f;
            return area.IntersectRay(ray, out float t) && t >= 0f ? t : float.MaxValue;
        }

        private static float Distance(SimThing thing, Ray ray)
        {
            var at = ThingSystem.Where(thing);
            if (thing.Type == ThingType.Box)
            {
                var turn = Quaternion.Euler(0f, -thing.YawDeg, 0f);
                return Enter(new Bounds(Vector3.zero, Vector3.one * WorkMap.BoxSize), new Ray(turn * (ray.origin - at), turn * ray.direction));
            }
            // 물건과 바닥의 송장은 공으로 본다.
            if (thing.Type == ThingType.Sack) return Ball(at, thing.Size * 0.42f, ray);
            if (thing.Place == ThingPlace.Pile) return Ball(at, 0.35f, ray);
            return Ball(at, thing.Type == ThingType.Goods ? 0.27f : thing.Type == ThingType.Crowbar ? 0.34f : 0.24f, ray);
        }

        private static float Ball(Vector3 at, float radius, Ray ray)
        {
            var to = at - ray.origin;
            float along = Vector3.Dot(to, ray.direction);
            if (along < 0f) return float.MaxValue;
            float miss = to.sqrMagnitude - along * along;
            return miss > radius * radius ? float.MaxValue : Mathf.Max(0f, along - Mathf.Sqrt(radius * radius - miss));
        }
    }
}
