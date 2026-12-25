using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets.Scripts
{
    // 맵의 시간. 아트의 시간대 조명(WarehouseLighting)을 빌려 하늘, 해, 안개를 바꾸고 Restore가 처음 값으로 돌린다. 인트로의 새벽과 퇴근 시간의 저녁이 쓴다.
    public sealed class SkyClock
    {
        private readonly Sunflower.WarehouseLighting _light;
        private readonly GameLook _look;
        private readonly Light _sun;
        private readonly Color _sunColor, _sky, _equator, _ground;
        private readonly float _sunPower;
        private readonly Quaternion _sunTurn;
        private int _minute = -1;

        public SkyClock(Scene scene)
        {
            _sun = RenderSettings.sun;
            if (_sun != null)
            {
                _sunColor = _sun.color;
                _sunPower = _sun.intensity;
                _sunTurn = _sun.transform.rotation;
            }
            _sky = RenderSettings.ambientSkyColor;
            _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor;
            _light = new Sunflower.WarehouseLighting(scene);
            _look = Object.FindFirstObjectByType<GameLook>();
            if (_look != null) _look.Haze = _light.Mist;
        }

        // minute: 하루의 분(0~1439)
        public void Set(int minute)
        {
            if (minute == _minute) return;
            _minute = minute;
            _light.SetTime(minute);
        }

        public void Restore()
        {
            if (_look != null) _look.Haze = null;
            if (_sun != null) _light.SetTime(Sunflower.WarehouseLighting.DefaultMinute);
            _light.ClearPreview();
            RenderSettings.ambientSkyColor = _sky;
            RenderSettings.ambientEquatorColor = _equator;
            RenderSettings.ambientGroundColor = _ground;
            if (_sun == null) return;
            _sun.color = _sunColor;
            _sun.intensity = _sunPower;
            _sun.transform.rotation = _sunTurn;
        }
    }
}
