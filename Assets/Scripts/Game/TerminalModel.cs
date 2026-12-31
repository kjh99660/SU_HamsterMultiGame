using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    // 정면을 -Z로 맞춘 검수용 FBX. 같은 원점을 공유하므로 부품별로 다른 단계도 조립할 수 있다.
    public sealed class TerminalModel
    {
        private readonly StationModel _station;
        private readonly Material _source;
        private readonly InvoiceMouth _mouth;
        private readonly List<Material> _owned = new();
        private readonly Transform[] _stages = new Transform[4];
        private readonly Transform[] _sheets = new Transform[12];
        private Transform _lid;
        private Material _display;
        private int _press = -1, _keyboard = -1, _cabinet = -1, _visible = -1;
        private float _open;

        public TerminalModel(StationModel station, GoodsModel paint)
        {
            _station = station;
            _source = paint.Paint(Color.white);
            _mouth = new InvoiceMouth(Root, paint);
        }

        public Transform Root => _station.Printer;

        // 지금 보이는 부품. 업그레이드 창이 선을 잇고 빛나게 한다(P-251).
        public Transform Part(string name)
        {
            int level = name == "Terminal" ? _keyboard : name == "Magazine" ? _cabinet : _press;
            return level >= 0 && _stages[level] ? _stages[level].Find(name) : null;
        }

        private Material Paint(string name, string texture, Color tint)
        {
            var material = new Material(_source) {
                name = name, mainTexture = Resources.Load<Texture2D>(texture),
                mainTextureOffset = Vector2.zero, mainTextureScale = Vector2.one
            };
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", .16f);
            _owned.Add(material);
            return material;
        }

        private void Load(int level)
        {
            if (_stages[level]) return;
            string path = $"InvoiceStation/Stage{level}/";
            var root = Object.Instantiate(Resources.Load<GameObject>(path + "Printer"), Root, false).transform;
            root.name = "Stage" + level;
            root.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            _stages[level] = root;
            var enamel = Paint(root.name, path + "Printer_BaseColor", Color.white);
            enamel.EnableKeyword("_EMISSION");
            enamel.SetTexture("_EmissionMap", Resources.Load<Texture2D>(path + "Printer_Emission"));
            enamel.SetColor("_EmissionColor", Color.white * 1.1f);

            var glass = Paint("Window", path + "Printer_BaseColor", new Color(1, 1, 1, .18f));
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetFloat("_Surface", 1);
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;
            var fur = level switch {
                0 => new Color(.912f, .89f, .88f),
                2 => new Color(1.018f, 1.01f, .99f),
                3 => new Color(1.03f, 1.018f, .982f),
                _ => Color.white
            };
            foreach (Transform piece in root)
            {
                var renderer = piece.GetComponent<MeshRenderer>();
                switch (piece.name)
                {
                    case "Chorong_Head": renderer.sharedMaterial = Paint("Chorong", "Chorong/Coat", fur); break;
                    case "Chorong_Bandage": renderer.sharedMaterial = Paint("Bandage", "Chorong/Bandage_BaseColor", Color.white); break;
                    case "InkGlass":
                    case "Glass":
                        renderer.sharedMaterial = glass;
                        renderer.shadowCastingMode = ShadowCastingMode.Off;
                        break;
                    default: renderer.sharedMaterial = enamel; break;
                }
            }
        }

        private static void Fit(BoxCollider block, Bounds area)
        {
            block.transform.localPosition = area.center;
            block.size = area.size;
        }

        private void Assemble(GameState state)
        {
            _press = state.PrinterLevel;
            _keyboard = state.TypewriterLevel;
            _cabinet = state.CabinetLevel;
            Load(_press);
            Load(_keyboard);
            Load(_cabinet);
            System.Array.Clear(_sheets, 0, _sheets.Length);
            for (int i = 0; i < _stages.Length; ++i)
            {
                if (!_stages[i]) continue;
                foreach (Transform part in _stages[i])
                {
                    bool active;
                    switch (part.name)
                    {
                        case "Terminal": active = i == _keyboard; break;
                        case "Magazine":
                        case "Lid":
                        case "Glass": active = i == _cabinet; break;
                        default:
                            if (part.name.StartsWith("Paper_", System.StringComparison.Ordinal))
                            {
                                if (i == _cabinet) _sheets[int.Parse(part.name.Substring(6)) - 1] = part;
                                active = false;
                            }
                            else active = i == _press;
                            break;
                    }
                    part.gameObject.SetActive(active);
                }
            }
            _lid = _stages[_cabinet].Find("Lid");
            _display = _stages[_press].Find("Press").GetComponent<MeshRenderer>().sharedMaterial;
            Fit(_station.PrinterBlock, WorkMap.PressBody(_press));
            Fit(_station.CabinetBlock, WorkMap.PaperCabinet(_cabinet));
            _visible = -1;
        }

        public void Draw(GameSim sim)
        {
            var state = sim.State;
            if (state.PrinterLevel != _press || state.TypewriterLevel != _keyboard || state.CabinetLevel != _cabinet)
                Assemble(state);
            if (_visible != state.Sheets)
            {
                _visible = state.Sheets;
                for (int i = 0; i < _sheets.Length; ++i)
                    if (_sheets[i]) _sheets[i].gameObject.SetActive(i < _visible);
            }
            _open = Mathf.MoveTowards(_open, _visible == 0 ? 1f : 0f, Time.deltaTime * 3f);
            _lid.localRotation = Quaternion.Euler(Mathf.SmoothStep(0, 42, _open), 0, 0);
            bool printing = sim.Printer.Printing != null;
            float progress = printing ? sim.Printer.Progress : 0f;
            _mouth.Draw(printing, sim.Printer.HangingCount, progress);
            float light = !printing ? 1.1f : 1.4f + .25f * Mathf.Sin(progress * 12f * Mathf.PI);
            _display.SetColor("_EmissionColor", Color.white * light);
        }

        public void Dispose()
        {
            _mouth.Dispose();
            foreach (var material in _owned) Object.Destroy(material);
        }
    }
}
