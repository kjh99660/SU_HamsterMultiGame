using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Assets.Scripts
{
    // 끌어다 놓기. 잡은 때, 끄는 동안, 놓은 때의 화면 자리를 알린다. 끌지 않고 누르기만 해도 알린다. 송장 입력 창의 물건 그림이 쓴다.
    public sealed class UiCarry : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        public Action<Vector2> Began, Moved, Ended;
        public Action Clicked;

        public void OnBeginDrag(PointerEventData e) => Began?.Invoke(e.position);
        public void OnDrag(PointerEventData e) => Moved?.Invoke(e.position);
        public void OnEndDrag(PointerEventData e) => Ended?.Invoke(e.position);

        public void OnPointerClick(PointerEventData e)
        {
            if (!e.dragging) Clicked?.Invoke();
        }
    }
}
