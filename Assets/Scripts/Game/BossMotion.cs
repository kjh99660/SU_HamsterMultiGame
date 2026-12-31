using UnityEngine;

namespace Assets.Scripts
{
    // 판정 시각에 맞춰 동작을 그린다. 마지막 타격·고리·투척은 판이 이미 Walk인 동안 마무리된다.
    internal sealed class BossMotion
    {
        internal struct Pose
        {
            public Vector3 Tilt, Offset;
            public float Raise, Side, Across, Back, Tuck, Air, Puff, Wave, Flag;
            public bool Blowing, Throwing, Smoking;
        }

        private float _hit, _throw, _slap, _ring, _side;
        private float _surrender, _puff;
        private int _shots;
        private bool _wasThrowing;

        public BossMotion() => Reset();

        public void Reset()
        {
            _hit = _throw = _slap = _ring = 1f;
            _puff = _surrender = 0f;
            _wasThrowing = false;
            _shots = 0;
        }

        public void Hit() => _hit = 0f;
        public void Release() => _throw = 0f;
        public void Slap(float side)
        {
            _side = side;
            _slap = 0f;
        }

        private static float Ease(float start, float end, float t) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, t));

        // 손을 먼저 들고 몸통을 꼰 뒤, 타격 시점에 손바닥이 정면을 지나간다.
        private static void Strike(ref Pose p, float side, float time, bool throwing)
        {
            float up = Ease(throwing ? -0.48f : -0.29f, -0.11f, time);
            float reach = Ease(-0.105f, 0.025f, time);
            float hold = up * (1f - Ease(0.055f, 0.31f, time));
            float twist = hold * (1f - reach);
            float follow = hold * reach;
            p.Side = side;
            p.Raise = hold;
            p.Across = reach;
            p.Back = throwing ? 1f - Ease(-0.23f, -0.10f, time) : 0f;
            p.Tilt += new Vector3(-5f * twist + 6f * follow, side * (19f * twist - 23f * follow), side * (3f * twist - 3f * follow));
            p.Offset += new Vector3(-side * 0.018f * follow, 0.012f * twist + 0.014f * follow, 0.038f * follow - 0.019f * twist);
        }

        public Pose Sample(SimBoss b, WorkTuning tuning, int phase, float tickOffset)
        {
            float dt = Time.deltaTime;
            bool wind = b.Stage == BossStage.Windup, active = b.Stage == BossStage.Attack;
            bool beaten = b.Stage == BossStage.Beaten;
            float timer = b.Timer + tickOffset;
            float prep = wind ? Ease(0f, tuning.BossWindupSeconds, timer) : 0f;
            var p = new Pose();
            p.Throwing = wind && b.Attack == BossAttack.Butt;
            // 보간 도중 발사 이벤트를 놓쳐도 준비 자세에서 이어진다.
            if (_wasThrowing && b.Stage == BossStage.Walk && _throw > 0f) Release();
            _wasThrowing = p.Throwing;
            _surrender = beaten ? _surrender + dt : 0f;
            if (!b.Fighting) _throw = _slap = _ring = 1f;

            float inflate = 0f;
            if (beaten)
            {
                float t = _surrender;
                p.Flag = Ease(0.07f, 0.39f, t);
                p.Wave = Mathf.Max(0f, t - 0.36f) * 8.5f;
                float wave = Mathf.Sin(p.Wave) * p.Flag;
                p.Tuck = Ease(0f, 0.18f, t) - 0.32f * Ease(0.18f, 0.41f, t);
                p.Tilt = new Vector3(6f * p.Tuck, -4f * wave, 2f * wave);
                p.Offset.x = 0.014f * wave;
                p.Side = 1f;
                p.Raise = p.Flag;
            }
            else if (b.Stage == BossStage.Idle && b.Flinch > 0f)
            {
                float f = Ease(0f, 0.22f, b.Flinch);
                p.Tilt = b.Won ? new Vector3(-7f, Mathf.Sin(Time.time * 24f) * 4f, 0f) * f
                               : new Vector3(-9f, 22f, -2f) * f;
                if (b.Won) p.Raise = f; // 양손
            }
            else if (p.Throwing || _throw < 0.31f)
            {
                Strike(ref p, 1f, p.Throwing ? Mathf.Min(-0.001f, timer - tuning.BossWindupSeconds) : _throw, true);
            }
            else if (b.Fighting)
            {
                if (b.Attack == BossAttack.Smoke && (wind || active))
                {
                    float breath = wind ? prep : 1f - Ease(0f, 0.21f, timer);
                    float outbreath = active ? Ease(0f, 0.12f, timer) * (1f - Ease(0.12f, 0.43f, timer)) : 0f;
                    p.Blowing = active && timer < 0.36f;
                    inflate = 0.8f * breath;
                    p.Tilt.x = -9f * breath + 5f * outbreath;
                    p.Offset.y = 0.025f * breath;
                    if (active)
                    {
                        bool second = b.Shots == 1;
                        float impact = timer - tuning.PounceSeconds - (second ? tuning.PounceGapSeconds : 0f);
                        p.Tuck = Ease(-0.50f, -0.33f, impact) * (1f - Ease(-0.33f, -0.22f, impact));
                        p.Air = Ease(-0.30f, -0.19f, impact) * (1f - Ease(-0.12f, 0f, impact));
                        if (impact > -0.29f) Strike(ref p, second ? -1f : 1f, Mathf.Min(impact, 0f), false);
                    }
                }
                if (_slap < 0.31f && p.Raise == 0f)
                {
                    Strike(ref p, _side, _slap, false);
                    p.Tuck += (1f - Ease(0.04f, 0.22f, _slap)) * 0.75f;
                }

                if (b.Attack == BossAttack.Donut)
                {
                    if (b.Shots > _shots && !wind) _ring = 0f;
                    p.Blowing = active || (wind && prep > 0.32f) || _ring < 0.18f;
                    float pulse = Ease(0f, 0.055f, _ring) * (1f - Ease(0.055f, 0.22f, _ring));
                    float draw = wind ? prep : active ? 1f - pulse : 0f;
                    inflate += 0.36f * draw;
                    p.Tilt.x += 6f * pulse - 3f * draw;
                    p.Offset.z += 0.025f * pulse;
                }
            }
            p.Smoking = !beaten && !p.Blowing && !p.Throwing && _throw > 0.54f;
            _shots = b.Shots;
            float hit = (1f - Ease(0.035f, 0.22f, _hit)) * Ease(-0.025f, 0.035f, _hit);
            p.Tilt.x -= 5f * hit;
            p.Tuck += 0.34f * hit;
            float hurt = beaten || b.Won ? 0.75f : b.Fighting ? phase * 0.285f : 0f;
            _puff = Mathf.MoveTowards(_puff, Mathf.Clamp01(hurt + inflate), dt * 4.5f);
            p.Puff = _puff;
            _hit += dt;
            _ring += dt;
            _throw += dt;
            _slap += dt;
            return p;
        }
    }
}
