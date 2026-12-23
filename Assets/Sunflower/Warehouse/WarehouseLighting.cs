using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sunflower
{
    // The scene saves its lights and RenderSettings. The sky and glass use temporary
    // shader overrides so changing the clock never edits a shared material.
    public sealed class WarehouseLighting
    {
        public const int DefaultMinute = 15 * 60;
        public static readonly (string label, int hour)[] Presets =
        {
            ("아침", 6), ("낮", 12), ("오후", 15), ("노을", 18), ("밤", 22)
        };

        public static int NextPreset(int minutes)
        {
            foreach (var preset in Presets)
                if (preset.hour * 60 > minutes) return preset.hour * 60;
            return Presets[0].hour * 60;
        }

        static readonly int SkyTime = Shader.PropertyToID("_SunflowerTime");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly float WestAngle = Mathf.Atan(.35f) * Mathf.Rad2Deg;
        static readonly float WestSlope = .378f / Mathf.Sqrt(1 + .35f * .35f);
        static readonly float WestElevation = Mathf.Atan(WestSlope) * Mathf.Rad2Deg;

        readonly Light sun, bounce;
        readonly Renderer[] windows, shafts;
        readonly Transform campus;
        readonly Renderer frontGlass, sideGlass, distantGlass;
        readonly List<(Light lamp, float power)> lamps = new();
        readonly Dictionary<Renderer, MaterialPropertyBlock> originalBlocks = new();
        readonly MaterialPropertyBlock block = new();
        int appliedMinute = -1;
        float noon, twilight, night, westLight;

        public WarehouseLighting(Scene scene)
        {
            sun = RenderSettings.sun;
            var lights = sun ? sun.transform.parent : null;
            if (lights)
            {
                bounce = lights.Find("Fluorescent spill • no shadows/Sun bounce")?.GetComponent<Light>();
                shafts = lights.Find("Dust • west glazing")?.GetComponentsInChildren<Renderer>(true);
            }
            shafts ??= Array.Empty<Renderer>();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Campus") campus = root.transform;
                if (root.name != "Environment") continue;
                var group = root.transform.Find("Windows");
                if (group) windows = Array.FindAll(group.GetComponentsInChildren<Renderer>(true),
                    r => r.name == "Translucent daylight");
            }
            windows ??= Array.Empty<Renderer>();
            if (campus)
            {
                frontGlass = campus.Find("01  Dispatch frontage/Windows")?.GetComponent<Renderer>();
                sideGlass = campus.Find("Outer glazing/Windows")?.GetComponent<Renderer>();
                distantGlass = campus.Find("10  Neighbouring sheds/Windows")?.GetComponent<Renderer>();
            }
        }

        static float Fade(float from, float to, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));

        Color Blend(Color afternoon, Color midday, Color sunset, Color midnight)
        {
            var day = Color.Lerp(afternoon, midday, noon);
            return Color.Lerp(Color.Lerp(day, sunset, twilight), midnight, night);
        }

        public Color Mist(Color original) => Blend(original,
            Color.Lerp(original, new Color(.67f, .84f, .98f), .42f),
            new Color(.86f, .49f, .43f), new Color(.10f, .16f, .29f));

        public void SetTime(int minutes)
        {
            UpdatePreview(minutes);
            ApplyAmbient();
            if (bounce) bounce.intensity = 8 * westLight;
            if (!sun) return;

            float hour = minutes / 60f;
            sun.color = Blend(new Color32(255, 211, 147, 255), new Color(1, .96f, .87f),
                new Color(1, .51f, .26f), new Color(.52f, .69f, 1));
            float sunlight = Mathf.Lerp(5.35f, hour < 12 ? 3.6f : 2.3f, twilight);
            sun.intensity = Mathf.Lerp(sunlight, .68f, night);
            var (yaw, elevation) = LightAngles(hour);
            AimSun(sun, 90 - yaw, elevation);
        }

        (float yaw, float elevation) LightAngles(float hour)
        {
            // At 7.17 m above the floor the east windows reach the aisle at 18°.
            // Turn towards the west windows before noon, then meet the original 15:00 light.
            const float dawnYaw = -78, dawnElevation = 18, noonElevation = 23;
            float westYaw = 90 - WestAngle;
            if (hour >= 6 && hour < 12)
            {
                float eastYaw = Mathf.Lerp(dawnYaw, -westYaw, Fade(6, 9, hour));
                // Cross parallel to the walls between the 10:00 and 10:30 clock steps.
                return (Mathf.Lerp(eastYaw, 90, Fade(9.75f, 10.75f, hour)),
                    Mathf.Lerp(dawnElevation, noonElevation, Fade(6, 12, hour)));
            }
            if (hour >= 12 && hour < 15)
                return (Mathf.Lerp(90, westYaw, Fade(12, 15, hour)),
                    Mathf.Lerp(noonElevation, WestElevation, Fade(12, 15, hour)));
            if (hour >= 15 && hour < 18)
                return (Mathf.Lerp(westYaw, 98, (hour - 15) / 3),
                    Mathf.Lerp(WestElevation, 6, (hour - 15) / 3));

            float timeFromDusk = Mathf.Abs(hour - 12) - 6;
            float yaw = 98 * Mathf.Cos(timeFromDusk * Mathf.PI / 12);
            float elevation = Mathf.Lerp(6, 28, timeFromDusk / 6);
            if (hour < 6)
                return (Mathf.Lerp(dawnYaw, -yaw, night), Mathf.Lerp(dawnElevation, elevation, night));
            return (yaw, elevation);
        }

        public static void AimSun(Light source, float angle, float elevation)
        {
            source.transform.rotation = Quaternion.Euler(elevation, 90 - angle, 0);
            var cards = source.transform.parent?.Find("Dust • west glazing");
            if (!cards) return;
            var rotation = Quaternion.Euler(0, WestAngle - angle, 0);
            float scale = WestSlope / Mathf.Tan(Mathf.Max(10, elevation) * Mathf.Deg2Rad);
            foreach (Transform card in cards)
            {
                card.localRotation = rotation;
                card.localScale = new Vector3(scale, 1, scale);
            }
        }

        void ApplyAmbient()
        {
            RenderSettings.ambientSkyColor = Blend(new Color32(133,154,202,255), new Color(.57f,.72f,.92f),
                new Color(.46f,.38f,.61f), new Color(.21f,.30f,.49f));
            RenderSettings.ambientEquatorColor = Blend(new Color32(142,155,177,255), new Color(.65f,.72f,.78f),
                new Color(.64f,.37f,.35f), new Color(.15f,.21f,.35f));
            RenderSettings.ambientGroundColor = Blend(new Color32(152,137,132,255), new Color(.62f,.61f,.55f),
                new Color(.42f,.29f,.32f), new Color(.11f,.14f,.22f));
        }

        public void RestorePreview(int minutes)
        {
            if (minutes != appliedMinute) UpdatePreview(minutes);
        }

        void UpdatePreview(int minutes)
        {
            appliedMinute = minutes;
            float hour = minutes / 60f;
            float distance = Mathf.Abs(hour - 12);
            noon = 1 - Fade(0, 3, distance);
            twilight = Fade(3, 6, distance);
            night = Fade(6, 7.8f, distance);
            westLight = Fade(12, 15, hour) * (1 - Fade(15, 18, hour));
            Shader.SetGlobalVector(SkyTime, new Vector4(noon, twilight, night, hour < 12 ? twilight * (1 - night) : 0));

            float lightsOn = Fade(5, 6.8f, distance);
            UpdateLamps(lightsOn);
            if (minutes == DefaultMinute)
            {
                RestoreMaterials();
                return;
            }
            var glow = Blend(Color.white * 3.7f, new Color(2.25f, 2.9f, 3.7f),
                new Color(2.8f, .66f, .24f), new Color(.025f, .073f, .22f));
            foreach (var pane in windows) SetOverride(pane, Emission, glow);
            SetOverride(frontGlass, Emission, new Color(.76f, .44f, .19f) * lightsOn);
            SetOverride(sideGlass, Emission, new Color(.49f, .70f, .76f) * lightsOn);
            SetOverride(distantGlass, Emission, new Color(.24f, .15f, .085f) * lightsOn);
            foreach (var card in shafts)
                SetOverride(card, BaseColor, new Vector4(1, 1, 1, westLight));
        }

        void SetOverride(Renderer target, int property, Vector4 value)
        {
            if (!target) return;
            if (!originalBlocks.ContainsKey(target))
            {
                var original = target.HasPropertyBlock() ? new MaterialPropertyBlock() : null;
                if (original != null) target.GetPropertyBlock(original);
                originalBlocks.Add(target, original);
            }
            target.GetPropertyBlock(block);
            block.SetVector(property, value);
            target.SetPropertyBlock(block);
        }

        void RestoreMaterials()
        {
            foreach (var pair in originalBlocks)
                if (pair.Key) pair.Key.SetPropertyBlock(pair.Value);
            originalBlocks.Clear();
        }

        // The lamp heads are baked into the campus mesh. Place temporary, shadowless
        // spots under those fixtures and the two canopies in campus-local coordinates.
        void UpdateLamps(float amount)
        {
            if (!campus) return;
            if (amount > 0 && lamps.Count == 0)
            {
                foreach (int z in new[] { -21, 21, 49 })
                {
                    AddLamp(new Vector3(-38.3f, 8.8f, z), 16, 110);
                    AddLamp(new Vector3(38.3f, 8.8f, z), 16, 110);
                }
                AddLamp(new Vector3(-4, 5.1f, 17.6f), 11, 44);
                AddLamp(new Vector3(8.62f, 2.45f, 16.55f), 5, 6);
            }
            foreach (var (lamp, power) in lamps)
            {
                if (!lamp) continue;
                lamp.enabled = amount > 0;
                lamp.intensity = power * amount;
            }
        }

        void AddLamp(Vector3 position, float range, float power)
        {
            var go = new GameObject("Campus night light") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetPositionAndRotation(campus.TransformPoint(position), campus.rotation * Quaternion.Euler(90, 0, 0));
            var lamp = go.AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.spotAngle = 115;
            lamp.innerSpotAngle = 50;
            lamp.range = range;
            lamp.color = new Color(1, .76f, .49f);
            lamps.Add((lamp, power));
        }

        public void ClearPreview()
        {
            Shader.SetGlobalVector(SkyTime, Vector4.zero);
            RestoreMaterials();
            foreach (var (lamp, _) in lamps)
            {
                if (!lamp) continue;
                if (Application.isPlaying) UnityEngine.Object.Destroy(lamp.gameObject);
                else UnityEngine.Object.DestroyImmediate(lamp.gameObject);
            }
            lamps.Clear();
        }
    }
}
