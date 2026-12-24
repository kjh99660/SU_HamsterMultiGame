using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Scripts
{
    // 끄는 만큼 알린다. 꾸미기에서 햄스터를 돌릴 때 쓴다.
    public sealed class UiDrag : MonoBehaviour, IDragHandler
    {
        public Action<float> Dragged;

        public void OnDrag(PointerEventData e) => Dragged?.Invoke(e.delta.x);
    }
}
