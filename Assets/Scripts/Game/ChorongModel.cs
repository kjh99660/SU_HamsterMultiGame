using UnityEngine;

namespace Assets.Scripts
{
    // 초롱이의 두 체형은 한 골격을 공유한다. 이동과 충돌은 게임이 맡고 여기서는 자세만 바꾼다.
    internal sealed class ChorongModel
    {
        private readonly ChorongAssets _assets;
        private readonly GameObject _actor;
        private readonly Transform _body, _head, _left, _right;
        private readonly SkinnedMeshRenderer _stand, _four, _vest, _fourVest;
        private readonly bool _dressed;
        private readonly int _fit, _hold, _vestHold;
        private readonly Vector3 _neutral;
        public readonly Transform Face;
        private int _motion = -1, _frame = -1;
        private float _time;
        private bool _onFour, _gesture;
        private PoseBone[] _poseBones;

        public ChorongModel(Transform body, ChorongAssets assets, Color32 fur, Color32? vest, int pattern)
        {
            _body = body;
            _assets = assets;
            _dressed = vest.HasValue;
            _actor = Object.Instantiate(assets.Model, body, false);
            _actor.name = "Chorong";
            // FBX의 기본 Animator가 샘플링한 자세를 덮어쓰지 않게 한다.
            if (_actor.TryGetComponent(out Animator animator)) animator.enabled = false;
            foreach (var skin in _actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                switch (skin.name)
                {
                    case "StandBody": _stand = skin; break;
                    case "StandVest": _vest = skin; break;
                    case "FourBody": _four = skin; break;
                    case "FourVest": _fourVest = skin; break;
                }
            }
            SetCoat(fur, vest, pattern);
            _fit = _stand.sharedMesh.GetBlendShapeIndex("Fit");
            _hold = _stand.sharedMesh.GetBlendShapeIndex("Hold");
            _vestHold = _vest.sharedMesh.GetBlendShapeIndex("Hold");
            foreach (var bone in _actor.GetComponentsInChildren<Transform>(true))
            {
                switch (bone.name)
                {
                    case "Head": _head = bone; break;
                    case "Arm.L": _left = bone; break;
                    case "Arm.R": _right = bone; break;
                }
            }
            Face = new GameObject("Head attachments").transform;
            Face.SetParent(body, false);
            Sample(0, 0, false, false);
            _neutral = body.InverseTransformPoint(_head.position);
        }

        private void SetCoat(Color32 fur, Color32? vest, int pattern)
        {
            _stand.sharedMaterial = _assets.Coat(fur, false, pattern);
            _four.sharedMaterial = _assets.Coat(fur, true, pattern);
            if (vest.HasValue) _vest.sharedMaterial = _fourVest.sharedMaterial = _assets.Vest(vest.Value);
        }

        // 일하는 AI는 이동하면 달리기 박자를 쓴다. 두발과 네발의 전환 속도는 그대로 둔다.
        public void Move(float speed, float runSpeed, bool carry, bool stop, float joy, float slap, bool worker)
        {
            bool gesture = joy > 0f || slap != 0f;
            if (stop || gesture) speed = 0f;
            bool walk = speed > 0.15f;
            bool run = walk && (worker || speed >= runSpeed);
            bool four = !carry && walk && (speed >= runSpeed || (_onFour && speed >= runSpeed * 0.9f));
            int motion = (carry ? 6 : four ? 3 : 0) + (run ? 2 : walk ? 1 : 0);
            var clip = _assets.Clips[motion];
            _time = motion != _motion || !walk ? 0f : Mathf.Repeat(_time + Time.deltaTime, clip.length);
            int frame = Mathf.FloorToInt(_time * clip.frameRate);
            if (_motion == motion && _frame == frame && !gesture && !_gesture) return;
            Sample(motion, frame, four, carry);
            _gesture = gesture;
            if (gesture)
            {
                Lift(_left, -joy, Mathf.Max(-slap, 0f));
                Lift(_right, joy, Mathf.Max(slap, 0f));
            }
            Face.localPosition = _body.InverseTransformPoint(_head.position) - _neutral
                + (four ? new Vector3(0f, -0.09f, -0.025f) : Vector3.zero);
        }

        private void Lift(Transform arm, float cheer, float slap)
        {
            var turn = Quaternion.Euler(-85f * slap, 0f, 94f * cheer);
            arm.rotation = _body.rotation * turn * Quaternion.Inverse(_body.rotation) * arm.rotation;
        }

        private void Sample(int motion, int frame, bool four, bool carry)
        {
            if (_motion != motion)
            {
                _stand.enabled = !four;
                _vest.enabled = !four && _dressed;
                _four.enabled = four;
                _fourVest.enabled = four && _dressed;
                _onFour = four;
                _motion = motion;
            }
            _frame = frame;
            var clip = _assets.Clips[motion];
            clip.SampleAnimation(_actor, frame / clip.frameRate);
            _actor.transform.localScale = Vector3.one * 1.22f;
            if (four) return;
            _stand.SetBlendShapeWeight(_fit, _dressed ? 100f : 0f);
            _stand.SetBlendShapeWeight(_hold, carry ? 100f : 0f);
            if (_dressed) _vest.SetBlendShapeWeight(_vestHold, carry ? 100f : 0f);
        }

        // 꾸미기에서만 사용한다. 연속 선택 때도 직전에 보이던 관절의 로컬 자세를 이어받는다.
        private struct PoseBone
        {
            public Transform Joint;
            public bool Hand, Moving;
            public Vector3 Start, End, StartScale, EndScale;
            public Quaternion StartTurn, EndTurn;

            public void Blend(float t)
            {
                if (!Moving) return;
                Joint.SetLocalPositionAndRotation(Vector3.Lerp(Start, End, t), Quaternion.Slerp(StartTurn, EndTurn, t));
                Joint.localScale = Vector3.Lerp(StartScale, EndScale, t);
            }
        }

        public void BeginPose(HamsterStyle style, int gesture)
        {
            if (_poseBones == null)
            {
                var bones = _actor.GetComponentsInChildren<Transform>(true);
                _poseBones = new PoseBone[bones.Length];
                for (int i = 0; i < bones.Length; ++i)
                {
                    var bone = bones[i];
                    _poseBones[i].Joint = bone;
                    _poseBones[i].Hand = bone != _left && bone != _right && (bone.IsChildOf(_left) || bone.IsChildOf(_right));
                }
            }
            for (int i = 0; i < _poseBones.Length; ++i)
            {
                ref var bone = ref _poseBones[i];
                bone.Joint.GetLocalPositionAndRotation(out bone.Start, out bone.StartTurn);
                bone.StartScale = bone.Joint.localScale;
            }

            // 클립의 첫 키는 모두 차렷 자세다. 완성된 손 모양만 읽고 곧바로 원래 자세를 복원한다.
            SetCoat(StyleCatalog.FurColor(style), StyleCatalog.Vests[style.Vest], style.Pattern);
            int motion = 9 + gesture;
            var clip = _assets.Clips[motion];
            Sample(motion, Mathf.RoundToInt(clip.length * clip.frameRate), false, false);
            for (int i = 0; i < _poseBones.Length; ++i)
            {
                ref var bone = ref _poseBones[i];
                bone.Joint.GetLocalPositionAndRotation(out bone.End, out bone.EndTurn);
                bone.EndScale = bone.Joint.localScale;
                bone.Moving = !bone.Start.Equals(bone.End) || !bone.StartTurn.Equals(bone.EndTurn)
                    || !bone.StartScale.Equals(bone.EndScale);
                bone.Blend(0f);
            }
        }

        public void BlendPose(float arm, float hand)
        {
            for (int i = 0; i < _poseBones.Length; ++i)
                _poseBones[i].Blend(_poseBones[i].Hand ? hand : arm);
            Face.localPosition = _body.InverseTransformPoint(_head.position) - _neutral;
        }

        public Vector3 ShoesOffset => _onFour ? new Vector3(0f, 0f, -0.38f) : Vector3.zero;
    }
}
