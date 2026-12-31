using System.Collections.Generic;
using UnityEngine;

namespace Assets.Scripts
{
    // 강화 단계에 따라 자라는 부품의 모양(P-250, P-252, P-253)과 강화 컴퓨터. 업그레이드 창은 여기서 부품의 자리를 얻어 가격표를 잇고 빛나게 한다.
    // 모델이 없어 임시 모양이다. 인쇄기의 세 부품은 TerminalModel이 그린다.
    public sealed class UpgradeParts
    {
        private readonly StationModel _stations;
        private readonly TerminalModel _terminal;
        private readonly GoodsModel _paint;
        private readonly Transform _wheel, _gear, _tools, _tape, _cheeks;
        private readonly List<Transform> _toolParts = new List<Transform>();
        private readonly Material _red, _green;
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private readonly List<Renderer> _lit = new List<Renderer>();
        private readonly int[] _shown = { -1, -1, -1, -1, -1 };
        private int _slots = -1;
        private bool _broken;

        public UpgradeKind Glow = UpgradeKind.Count;   // 빛낼 부품. 없으면 Count

        public UpgradeParts(StationModel stations, TerminalModel terminal, GoodsModel paint)
        {
            _stations = stations;
            _terminal = terminal;
            _paint = paint;
            _red = paint.Paint(new Color32(255, 58, 40, 255));
            _green = paint.Paint(new Color32(92, 176, 96, 255));
            _wheel = Group(stations.Scanner, "Wheel", new Vector3(1f, 1.85f, 0.72f));
            _gear = Group(stations.Scanner, "Gears", new Vector3(0f, 1.85f, 0.8f));
            _tools = Group(stations.Scanner, "Tools", new Vector3(-1f, 1.85f, 0.75f));
            _tape = Group(stations.Table, "Tape", new Vector3(0f, WorkMap.TableTop, 2.8f));
            _cheeks = Group(terminal.Root, "Cheeks", InvoiceMouth.Origin);
            BuildWheel();
            BuildGears();
            BuildTools();
            BuildTape();
            BuildCheeks();
            BuildComputer(stations.Root);
        }

        private static Transform Group(Transform parent, string name, Vector3 at)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            return t;
        }

        private Material Paint(byte r, byte g, byte b) => _paint.Paint(new Color32(r, g, b, 255));
        private static Transform Cube(Transform parent, Vector3 at, Vector3 size, Material material, float turn = 0f) => GoodsModel.Part(parent, PrimitiveType.Cube, at, size, new Vector3(0f, 0f, turn), material);
        private static Transform Disc(Transform parent, Vector3 at, float wide, float thick, Material material) => GoodsModel.Part(parent, PrimitiveType.Cylinder, at, new Vector3(wide, thick * 0.5f, wide), new Vector3(90f, 0f, 0f), material);

        // ---------- 만들기 ----------

        // 검수 속도: 쳇바퀴. 가운데를 원점으로 돌고, 단계마다 커진다.
        private void BuildWheel()
        {
            Material rim = Paint(236, 184, 58), rung = Paint(150, 158, 164);
            const int sides = 12;
            for (int i = 0; i < sides; i++)
            {
                float a = i * 360f / sides, r = a * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0f) * 0.24f;
                foreach (float z in new[] { -0.09f, 0.09f }) Cube(_wheel, at + Vector3.forward * z, new Vector3(0.03f, 0.135f, 0.025f), rim, a);
                Cube(_wheel, at, new Vector3(0.018f, 0.018f, 0.18f), rung, a);
            }
            for (int i = 0; i < 3; i++) Cube(_wheel, Vector3.back * 0.09f, new Vector3(0.02f, 0.47f, 0.02f), rung, i * 60f);
        }

        // 튼튼한 부품: 맞물린 톱니 세 개. 단계마다 하나씩 늘고 굵어진다.
        private void BuildGears()
        {
            var steels = new[] { Paint(150, 158, 164), Paint(196, 142, 78), Paint(236, 184, 58) };
            var spots = new[] { new Vector3(0f, 0.2f, 0f), new Vector3(0.33f, 0.16f, 0f), new Vector3(-0.33f, 0.16f, 0f) };
            for (int g = 0; g < 3; g++)
            {
                var gear = Group(_gear, "Gear " + g, spots[g]);
                float wide = g == 0 ? 0.32f : 0.24f;
                Disc(gear, Vector3.zero, wide, 0.09f, steels[g]);
                Disc(gear, Vector3.zero, wide * 0.36f, 0.11f, Paint(52, 56, 62));
                for (int i = 0; i < 8; i++)
                {
                    float r = i * Mathf.PI * 0.25f;
                    Cube(gear, new Vector3(Mathf.Cos(r), Mathf.Sin(r), 0f) * (wide * 0.52f), new Vector3(0.06f, 0.055f, 0.085f), steels[g], i * 45f);
                }
            }
        }

        // 쉬운 수리: 공구함에 도구가 하나씩 늘어난다.
        private void BuildTools()
        {
            Material box = Paint(204, 58, 44), steel = Paint(150, 158, 164), wood = Paint(186, 138, 84), dark = Paint(52, 56, 62);
            Cube(_tools, new Vector3(0f, 0.08f, 0f), new Vector3(0.52f, 0.16f, 0.24f), box);
            Cube(_tools, new Vector3(0f, 0.17f, 0f), new Vector3(0.46f, 0.02f, 0.18f), dark);
            var hammer = Group(_tools, "Hammer", new Vector3(-0.15f, 0.16f, 0f));
            Cube(hammer, new Vector3(0f, 0.13f, 0f), new Vector3(0.035f, 0.26f, 0.035f), wood);
            Cube(hammer, new Vector3(0f, 0.27f, 0f), new Vector3(0.17f, 0.07f, 0.07f), steel);
            var wrench = Group(_tools, "Wrench", new Vector3(0.02f, 0.16f, 0f));
            Cube(wrench, new Vector3(0f, 0.15f, 0f), new Vector3(0.045f, 0.3f, 0.03f), steel);
            foreach (float s in new[] { -0.04f, 0.04f }) Cube(wrench, new Vector3(s, 0.33f, 0f), new Vector3(0.035f, 0.09f, 0.035f), steel, s * -300f);
            var driver = Group(_tools, "Driver", new Vector3(0.17f, 0.16f, 0f));
            Cube(driver, new Vector3(0f, 0.1f, 0f), new Vector3(0.025f, 0.2f, 0.025f), steel);
            Cube(driver, new Vector3(0f, 0.27f, 0f), new Vector3(0.065f, 0.16f, 0.065f), Paint(236, 184, 58));
            _toolParts.Add(hammer);
            _toolParts.Add(wrench);
            _toolParts.Add(driver);
        }

        // 미리 붙은 테이프: 테이블 오른쪽 끝의 두루마리. 낮게 두어 던지는 것을 막지 않는다(P-253).
        private void BuildTape()
        {
            Material tape = Paint(206, 158, 96), core = Paint(246, 238, 218), dark = Paint(52, 56, 62);
            Cube(_tape, new Vector3(0f, 0.02f, 0f), new Vector3(0.5f, 0.04f, 0.16f), dark);
            GoodsModel.Part(_tape, PrimitiveType.Cylinder, new Vector3(0f, 0.13f, 0f), new Vector3(0.2f, 0.05f, 0.2f), new Vector3(90f, 0f, 0f), tape);
            GoodsModel.Part(_tape, PrimitiveType.Cylinder, new Vector3(0f, 0.13f, 0f), new Vector3(0.09f, 0.053f, 0.09f), new Vector3(90f, 0f, 0f), core);
            Cube(_tape, new Vector3(0.17f, 0.075f, 0f), new Vector3(0.02f, 0.08f, 0.11f), Paint(150, 158, 164));
        }

        // 햄스터 입: 물 수 있는 송장이 늘수록 볼이 부푼다(P-254).
        private void BuildCheeks()
        {
            var fur = Paint(250, 226, 190);
            foreach (float s in new[] { -1f, 1f }) GoodsModel.Part(_cheeks, PrimitiveType.Sphere, new Vector3(s * 0.25f, -0.01f, 0.09f), new Vector3(0.2f, 0.18f, 0.18f), Vector3.zero, fur);
        }

        // 강화 컴퓨터(SYS-17): 햄스터 귀가 달린 볼록한 화면
        private void BuildComputer(Transform parent)
        {
            var area = WorkMap.Computer;
            var p = Group(parent, "Computer", new Vector3(area.center.x, 0f, area.center.z));
            Material cream = Paint(246, 238, 218), teal = Paint(58, 132, 138), dark = Paint(40, 42, 46), screen = Paint(96, 206, 190), orange = Paint(244, 130, 40), pink = Paint(236, 158, 150);
            Cube(p, new Vector3(0f, 0.37f, 0.03f), new Vector3(0.68f, 0.74f, 0.5f), teal);
            Cube(p, new Vector3(0f, 0.77f, 0f), new Vector3(0.76f, 0.06f, 0.6f), cream);
            Cube(p, new Vector3(0f, 1.1f, 0.07f), new Vector3(0.64f, 0.52f, 0.42f), cream);
            Cube(p, new Vector3(0f, 1.12f, -0.145f), new Vector3(0.54f, 0.4f, 0.02f), dark);
            Cube(p, new Vector3(0f, 1.12f, -0.157f), new Vector3(0.48f, 0.34f, 0.01f), screen);
            for (int i = 0; i < 3; i++) Cube(p, new Vector3(-0.17f, 1.22f - i * 0.1f, -0.164f), new Vector3(0.07f, 0.07f, 0.01f), orange);
            Cube(p, new Vector3(0f, 0.815f, -0.2f), new Vector3(0.5f, 0.03f, 0.15f), dark);
            foreach (float s in new[] { -0.22f, 0.22f })
            {
                GoodsModel.Part(p, PrimitiveType.Sphere, new Vector3(s, 1.38f, 0.05f), new Vector3(0.17f, 0.17f, 0.1f), Vector3.zero, cream);
                GoodsModel.Part(p, PrimitiveType.Sphere, new Vector3(s, 1.38f, 0f), new Vector3(0.1f, 0.1f, 0.06f), Vector3.zero, pink);
            }
        }

        // ---------- 부품의 자리 ----------

        public Transform Of(UpgradeKind kind)
        {
            switch (kind)
            {
                case UpgradeKind.Typewriter: return _terminal.Part("Terminal");
                case UpgradeKind.Printer: return _terminal.Part("Press");
                case UpgradeKind.Mouth: return _terminal.Part("Chorong_Head");
                case UpgradeKind.Cabinet: return _terminal.Part("Magazine");
                case UpgradeKind.Inspect: return _wheel;
                case UpgradeKind.Sturdy: return _gear;
                case UpgradeKind.Repair: return _tools;
                case UpgradeKind.Table: return _stations.TableParts[Mathf.Clamp(_slots - 1, 0, WorkMap.TableSlots - 1)];
                case UpgradeKind.Tape: return _tape;
                default: return null;
            }
        }

        // 가격표의 선이 닿는 곳
        public Vector3 Point(UpgradeKind kind)
        {
            var part = Of(kind);
            if (part == null) return Vector3.zero;
            var any = part.GetComponentInChildren<Renderer>();
            if (any == null) return part.position;
            var area = any.bounds;
            foreach (var renderer in part.GetComponentsInChildren<Renderer>()) area.Encapsulate(renderer.bounds);
            return area.center;
        }

        // ---------- 그리기 ----------

        public void Draw(GameSim sim)
        {
            var up = sim.Upgrades;
            int slots = sim.State.Table.Count;
            if (_slots != slots)
            {
                _slots = slots;
                for (int i = 0; i < _stations.TableParts.Length; i++) _stations.TableParts[i].gameObject.SetActive(i < slots);
            }
            if (Changed(0, up.Level(UpgradeKind.Inspect)))
            {
                float size = 0.8f + _shown[0] * 0.25f;
                _wheel.localScale = Vector3.one * size;
                _wheel.localPosition = new Vector3(1f, 1.86f + 0.27f * size, 0.72f);
            }
            if (Changed(1, up.Level(UpgradeKind.Sturdy)))
            {
                _gear.localScale = Vector3.one * (0.85f + _shown[1] * 0.13f);
                for (int i = 0; i < _gear.childCount; i++) _gear.GetChild(i).gameObject.SetActive(i <= _shown[1]);
            }
            if (Changed(2, up.Level(UpgradeKind.Repair)))
            {
                _tools.localScale = Vector3.one * (0.85f + _shown[2] * 0.1f);
                for (int i = 0; i < _toolParts.Count; i++) _toolParts[i].gameObject.SetActive(i < _shown[2]);
            }
            if (Changed(3, up.Level(UpgradeKind.Tape))) _tape.localScale = Vector3.one * (1f + _shown[3] * 0.28f);
            if (Changed(4, up.Level(UpgradeKind.Mouth)))
            {
                _cheeks.gameObject.SetActive(_shown[4] > 0);
                _cheeks.localScale = Vector3.one * (0.8f + _shown[4] * 0.16f);
            }

            bool broken = sim.State.Shift.RailBroken;
            if (!broken)
            {
                float turn = Time.deltaTime * (sim.State.Shift.Phase == ShiftPhase.Working ? 90f + 70f * _shown[0] : 12f);
                _wheel.localRotation *= Quaternion.Euler(0f, 0f, -turn);
                for (int i = 0; i < _gear.childCount; i++) _gear.GetChild(i).localRotation *= Quaternion.Euler(0f, 0f, (i == 0 ? turn : -turn) * 0.5f);
            }
            if (broken != _broken)
            {
                _broken = broken;
                foreach (var window in _stations.ScannerWindows) window.sharedMaterial = broken ? _red : _green;
            }
            Shine();
        }

        private bool Changed(int index, int level)
        {
            if (_shown[index] == level) return false;
            _shown[index] = level;
            return true;
        }

        // 고른 부품만 밝아졌다 돌아온다(P-251).
        private void Shine()
        {
            foreach (var renderer in _lit) if (renderer != null) renderer.SetPropertyBlock(null);
            _lit.Clear();
            var part = Glow == UpgradeKind.Count ? null : Of(Glow);
            if (part == null) return;
            float k = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 6f);
            foreach (var renderer in part.GetComponentsInChildren<Renderer>())
            {
                var material = renderer.sharedMaterial;
                if (material == null || !material.HasProperty("_BaseColor")) continue;
                var tint = material.GetColor("_BaseColor");
                _block.Clear();
                _block.SetColor("_BaseColor", Color.Lerp(tint, new Color(1.9f, 1.5f, 0.6f, tint.a), 0.35f + 0.4f * k));
                renderer.SetPropertyBlock(_block);
                _lit.Add(renderer);
            }
        }
    }
}
