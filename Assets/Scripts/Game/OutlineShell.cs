using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Scripts
{
    // 물건을 두르는 테두리. 부품마다 조금 큰 껍데기를 겹치고 그 뒷면만 그려서, 물건의 가장자리에만 색이 남는다.
    // 화면이 세로 360픽셀이라 멀리서도 보이게 거리만큼 두껍게 한다(화면에서 두 픽셀쯤).
    public sealed class OutlineShell
    {
        private const float _perMetre = 0.008f, _least = 0.004f, _most = 0.07f;

        private readonly Transform _root;
        private readonly List<Transform> _shells = new List<Transform>();
        private readonly List<Vector3> _sizes = new List<Vector3>(), _meshes = new List<Vector3>();   // 부품의 배율과 메시의 크기

        public OutlineShell(Transform root, Material material)
        {
            _root = root;
            foreach (var part in root.GetComponentsInChildren<MeshFilter>())
            {
                var shell = new GameObject("Outline").transform;
                shell.SetParent(part.transform.parent, false);
                shell.localPosition = part.transform.localPosition;
                shell.localRotation = part.transform.localRotation;
                shell.gameObject.AddComponent<MeshFilter>().sharedMesh = part.sharedMesh;
                var renderer = shell.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                _shells.Add(shell);
                _sizes.Add(part.transform.localScale);
                _meshes.Add(part.sharedMesh.bounds.size);
            }
        }

        // 빛을 받지 않는 흰 재질. screen은 화면을 내는 데 쓰는 재질이라 빌드에도 들어 있다. 뒷면만 그릴 수 없는 재질이면 맵의 재질을 빌린다.
        public static Material Paint(Material screen, Material fallback)
        {
            bool plain = screen != null && screen.HasProperty("_Cull") && screen.HasProperty("_BaseColor");
            var material = new Material(plain ? screen : fallback) { name = "White outline" };
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", null);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Cull", (float)CullMode.Front);
            return material;
        }

        // eye에서 본 거리에 맞춰 두께를 바꾸고, 그 두께를 돌려준다.
        public float Fit(Vector3 eye)
        {
            float thick = Mathf.Clamp(Vector3.Distance(eye, _root.position) * _perMetre, _least, _most);
            for (int i = 0; i < _shells.Count; i++)
            {
                Vector3 size = _sizes[i], mesh = _meshes[i];
                _shells[i].localScale = new Vector3(size.x + thick * 2f / mesh.x, size.y + thick * 2f / mesh.y, size.z + thick * 2f / mesh.z);
            }
            return thick;
        }
    }
}
