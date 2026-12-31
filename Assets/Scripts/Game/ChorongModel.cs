using UnityEngine;

namespace Assets.Scripts
{
    // 초롱이의 두 체형은 한 골격을 공유한다. 이동과 충돌은 게임이 맡고 여기서는 자세만 바꾼다.
    internal sealed class ChorongModel
    {
        private readonly ChorongAssets _assets;
        private readonly GameObject _actor;
        private readonly Transform _body, _head, _earL, _earR, _left, _right, _tipL, _tipR, _footL, _footR;
        private readonly SkinnedMeshRenderer _stand, _four, _vest, _fourVest;
        private readonly MeshFilter _standItem, _fourItem;
        private readonly bool _dressed;
        private readonly int _fit, _hold, _vestHold;
        private readonly Vector3 _neutral;
        private readonly Pose _standHat, _fourHelmet, _fourHat;
        private readonly EarFit _standL, _standR, _fourL, _fourR;
        private Transform _hat;
        private (MeshFilter Slot, Mesh Stand, Mesh Four) _fitted;
        private bool _foldEars;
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
                    case "Ear.L": _earL = bone; break;
                    case "Ear.R": _earR = bone; break;
                    case "Arm.L": _left = bone; break;
                    case "Arm.R": _right = bone; break;
                    case "Stand.Finger2.03.L": _tipL = bone; break;
                    case "Stand.Finger2.03.R": _tipR = bone; break;
                    case "Foot.L": _footL = bone; break;
                    case "Foot.R": _footR = bone; break;
                }
            }
            Face = new GameObject("Head attachments").transform;
            Face.SetParent(body, false);
            Sample(3, 0, true, false);
            var tilt = Quaternion.Euler(8f, 0f, 0f);
            _fourHelmet = HelmetPose(new Vector3(0f, 0.693f, 0.279f) - tilt * new Vector3(0f, 0.96f, 0.012f), tilt);
            _fourHat = HelmetPose(Vector3.zero, Quaternion.identity);
            _fourL = new EarFit(body, _earL, 0.050f);
            _fourR = new EarFit(body, _earR, 0.050f);
            if (_dressed) _fourItem = FaceSlot("Four accessory");
            Sample(0, 0, false, false);
            _standHat = HelmetPose(Vector3.zero, Quaternion.identity);
            _standL = new EarFit(body, _earL, 0.048f);
            _standR = new EarFit(body, _earR, 0.048f);
            if (_dressed) _standItem = FaceSlot("Stand accessory");
            _neutral = body.InverseTransformPoint(_head.position);
        }

        // 안전모는 두발 FBX 하나를 공유한다. 두 기본 자세에서 귀 사이를 기준으로 머리 본과의 차이를 저장한다.
        private Pose HelmetPose(Vector3 origin, Quaternion tilt) => new Pose(
            _head.InverseTransformPoint(_body.TransformPoint(origin)),
            Quaternion.Inverse(_head.rotation) * _body.rotation * tilt * Quaternion.Euler(0f, 180f, 0f));

        // Blender 착용 자세를 각 체형의 머리 기준으로 보관한다. 매 프레임 회전이 누적되지 않는다.
        private readonly struct EarFit
        {
            private readonly Pose _open, _folded;

            public EarFit(Transform body, Transform ear, float inset)
            {
                _open = new Pose(ear.localPosition, ear.localRotation);
                float side = Mathf.Sign(body.InverseTransformPoint(ear.position).x);
                var offset = body.TransformVector(new Vector3(-side * inset, -0.014f, 0f));
                var turn = Quaternion.AngleAxis(side * 17f, body.forward);
                _folded = new Pose(_open.position + ear.parent.InverseTransformVector(offset),
                    Quaternion.Inverse(ear.parent.rotation) * turn * ear.rotation);
            }

            public void Apply(Transform ear, bool folded)
            {
                var pose = folded ? _folded : _open;
                ear.SetLocalPositionAndRotation(pose.position, pose.rotation);
            }
        }

        public void MountHat(Transform hat, int kind = 0, Color32 color = default)
        {
            SetHatVisible(false);
            _hat = hat;
            _foldEars = kind == 3 || kind == 4;
            _fitted = kind > 1 ? _assets.FittedHat(hat.gameObject, kind, color) : default;
            if (!_hat) return;
            _hat.SetParent(_body, false);
            if (_fitted.Slot) _fitted.Slot.sharedMesh = _onFour ? _fitted.Four : _fitted.Stand;
            UpdateHat();
        }

        public void SetHatVisible(bool visible)
        {
            if (!_foldEars) return;
            (_onFour ? _fourL : _standL).Apply(_earL, visible);
            (_onFour ? _fourR : _standR).Apply(_earR, visible);
        }

        private void UpdateHat()
        {
            if (!_hat) return;
            if (_hat.gameObject.activeSelf) SetHatVisible(true);
            var pose = !_onFour ? _standHat : _fitted.Slot ? _fourHat : _fourHelmet;
            _hat.SetPositionAndRotation(_head.TransformPoint(pose.position), _head.rotation * pose.rotation);
        }

        // 두 체형의 소품은 각각 기본 자세의 발을 원점으로 제작했다. 그 자세에서 머리 본에 고정한다.
        // 꾸미기 포즈가 관절을 기억하므로 소품을 바꿀 때도 슬롯은 유지하고 메시만 교체한다.
        private MeshFilter FaceSlot(string name)
        {
            var slot = new GameObject(name);
            slot.SetActive(false);
            slot.transform.SetParent(_body, false);
            slot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // 소품 FBX의 앞은 -Z, 햄스터는 +Z.
            slot.transform.SetParent(_head, true);
            slot.AddComponent<MeshRenderer>();
            return slot.AddComponent<MeshFilter>();
        }

        public void WearFaceItem(HamsterStyle style)
        {
            var color = StyleCatalog.HatColors[style.HatColor];
            _assets.SetFaceItem(_standItem, style.Extra, false, color);
            _assets.SetFaceItem(_fourItem, style.Extra, true, color);

            // 귀가 접힐 때만 리본을 모자 단 아래로 옮긴다. 다른 소품을 끼우면 원래 자리로 돌린다.
            bool tuck = style.Extra == 3 && _foldEars;
            PlaceItem(_standItem.transform, _standHat, tuck ? 0.063f : 0f);
            PlaceItem(_fourItem.transform, _fourHat, tuck ? (style.Hat == 4 ? 0.078f : 0.063f) : 0f);
        }

        private static void PlaceItem(Transform item, Pose origin, float drop)
        {
            // 소품의 로컬 축에서 볼의 경사를 따라 앞쪽과 바깥쪽으로 조금씩 이동한다.
            var offset = new Vector3(-drop / 3f, -drop, -drop / 3f);
            item.localPosition = origin.position + origin.rotation * Vector3.Scale(item.localScale, offset);
        }

        private void SetCoat(Color32 fur, Color32? vest, int pattern)
        {
            _stand.sharedMaterial = _assets.Coat(fur, false, pattern);
            _four.sharedMaterial = _assets.Coat(fur, true, pattern);
            if (vest.HasValue) _vest.sharedMaterial = _fourVest.sharedMaterial = _assets.Vest(vest.Value);
        }

        // 일하는 AI는 이동하면 달리기 박자를 쓴다. 두발과 네발의 전환 속도는 그대로 둔다.
        public void Move(float speed, float runSpeed, bool carry, bool stop, float joy, in HamsterAction action, bool worker)
        {
            bool gesture = joy > 0f || action.Active;
            if (stop || gesture) speed = 0f;
            bool walk = speed > 0.15f;
            bool run = walk && (worker || speed >= runSpeed || (_motion % 3 == 2 && speed >= runSpeed * 0.9f));   // 달리던 중이면 속도가 조금 흔들려도 걷기로 바꾸지 않는다
            // 뛰다가 부딪히면 네발인 채로 옆으로 구른다. 정지 판정으로 먼저 일어서지 않는다.
            bool four = action.Falling ? _onFour : !carry && walk && (speed >= runSpeed || (_onFour && speed >= runSpeed * 0.9f));
            if (action.Falling) carry = false;
            int motion = (carry ? 6 : four ? 3 : 0) + (run ? 2 : walk ? 1 : 0);
            var clip = _assets.Clips[motion];
            _time = motion != _motion || !walk ? 0f : Mathf.Repeat(_time + Time.deltaTime, clip.length);
            int frame = Mathf.FloorToInt(_time * clip.frameRate);
            if (_motion == motion && _frame == frame && !gesture && !_gesture) return;
            Sample(motion, frame, four, carry);
            _gesture = gesture;
            Quaternion turn = Quaternion.identity;
            if (gesture)
            {
                PoseArm(_left, _tipL, -1f, joy, action);
                PoseArm(_right, _tipR, 1f, joy, action);
                Kick(_footL, action.FootL);
                Kick(_footR, action.FootR);
                turn = Quaternion.Euler(action.Head);
                Rotate(_head, turn);
            }
            // 얼굴에 붙인 모자와 소품도 목을 축으로 함께 돌린다.
            Face.SetLocalPositionAndRotation(_body.InverseTransformPoint(_head.position) - turn * _neutral
                + (four ? new Vector3(0f, -0.09f, -0.025f) : Vector3.zero), turn);
            UpdateHat();
        }

        private void Rotate(Transform bone, Quaternion turn)
        {
            bone.rotation = _body.rotation * turn * Quaternion.Inverse(_body.rotation) * bone.rotation;
        }

        private void Kick(Transform foot, float amount)
        {
            if (amount <= 0f) return;
            Rotate(foot, Quaternion.Euler(-43f * amount, 0f, 0f));
            // 네발은 배가 낮아서 발을 당길 때 발끝이 배 안에 묻히지 않게 한다.
            var offset = _onFour ? new Vector3(0f, -0.038f, 0.022f) : new Vector3(0f, -0.012f, 0.036f);
            foot.position += _body.TransformVector(offset * amount);
        }

        private void PoseArm(Transform arm, Transform tip, float side, float joy, in HamsterAction action)
        {
            var s = action.Swing;
            if (s.Side == side)
            {
                // 어깨에서 손끝까지의 길이는 그대로 두고 옆으로 열었다가 몸 앞을 가로지른다.
                var start = _body.InverseTransformDirection(tip.position - arm.position).normalized;
                var open = new Vector3(side, 0.42f, 0.27f).normalized;
                var end = new Vector3(side * (0.35f - 0.6f * s.Follow), 1.62f - 0.48f * s.Follow, 1f).normalized;
                var aim = Vector3.Slerp(open, end, s.Across);
                var rotation = Quaternion.FromToRotation(start, aim);
                float weight = s.Raise * (1f - s.Lower);
                Rotate(arm, Quaternion.Slerp(Quaternion.identity, rotation, weight));
                arm.position += _body.TransformVector(new Vector3(0f, 0.032f, 0.052f) * weight);
                return;
            }
            if (action.Dig.Weight > 0f)
            {
                // 손끝은 안으로 뻗었다가 몸 옆으로 쓸어 내린다. 팔 길이는 바꾸지 않는다.
                var stroke = side < 0f ? action.Dig.Left : action.Dig.Right;
                var start = _body.InverseTransformDirection(tip.position - arm.position).normalized;
                var aim = new Vector3(side * (0.12f - 0.52f * stroke.x + 0.4f * stroke.y),
                    -0.45f + 0.95f * stroke.x - 0.55f * stroke.y, 0.8f + 0.2f * stroke.x - 0.58f * stroke.y);
                Rotate(arm, Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(start, aim), action.Dig.Weight));
                return;
            }
            if (action.Tuck > 0f || action.Brace > 0f)
            {
                float paw = side < 0f ? action.PawL : action.PawR;
                if (_onFour)
                {
                    Rotate(arm, Quaternion.Euler(-22f * action.Brace - 14f * paw, 0f, side * (12f * action.Tuck - 4f * paw)));
                    return;
                }
                var start = _body.InverseTransformDirection(tip.position - arm.position).normalized;
                bool near = side * action.Floor.x > 0f;
                var outstretched = new Vector3(0.9f * side, 0.28f, 0.6f).normalized;
                if (near) outstretched = (outstretched + action.Floor * 0.85f).normalized;
                var folded = new Vector3((0.18f - 0.14f * paw) * side, (near ? -0.52f : 0.38f) + 0.28f * paw, 1f).normalized;
                var aim = Vector3.Slerp(Vector3.Slerp(start, folded, action.Tuck), outstretched, action.Brace);
                // 손바닥이 바닥에 닿으면 팔 길이를 유지한 채 바닥을 따라 미끄러지게 한다.
                float clearance = arm.position.y - _body.parent.position.y - 0.041f;
                float limit = Mathf.Clamp(clearance / Vector3.Distance(arm.position, tip.position), -1f, 1f);
                if (Vector3.Dot(aim, action.Floor) > limit)
                {
                    var tangent = Vector3.ProjectOnPlane(aim, action.Floor).normalized;
                    aim = limit * action.Floor + Mathf.Sqrt(1f - limit * limit) * tangent;
                }
                Rotate(arm, Quaternion.FromToRotation(start, aim));
                return;
            }
            float counter = s.Raise * (1f - s.Lower);
            float spread = 94f * joy + 18f * counter + 24f * action.Flinch;
            float lift = 4f * counter - 25f * action.Flinch;
            Rotate(arm, Quaternion.Euler(lift, 0f, side * spread));
        }

        private void Sample(int motion, int frame, bool four, bool carry)
        {
            if (_motion != motion)
            {
                _stand.enabled = !four;
                _vest.enabled = !four && _dressed;
                _four.enabled = four;
                _fourVest.enabled = four && _dressed;
                if (_standItem != null) _standItem.GetComponent<MeshRenderer>().enabled = !four;
                if (_fourItem != null) _fourItem.GetComponent<MeshRenderer>().enabled = four;
                if (_fitted.Slot && four != _onFour) _fitted.Slot.sharedMesh = four ? _fitted.Four : _fitted.Stand;
                _onFour = four;
                _motion = motion;
            }
            _frame = frame;
            var clip = _assets.Clips[motion];
            clip.SampleAnimation(_actor, frame / clip.frameRate);
            _actor.transform.localScale = Vector3.one * 1.22f;
            if (_foldEars && _hat.gameObject.activeSelf) SetHatVisible(true);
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
            UpdateHat();
        }

        public bool OnFour => _onFour;
        public bool Vested => _dressed;
        public Vector3 ShoesOffset => _onFour ? new Vector3(0f, 0f, -0.38f) : Vector3.zero;
    }
}
