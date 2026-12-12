using UnityEngine;
using UnityEngine.EventSystems;

namespace Wuyuan.Game
{
    /// <summary>挂在地图视口底层的透明层上，把鼠标操作转给 MapScreen：点击、长按、拖动平移、滚轮缩放、右键旋转。</summary>
    public sealed class MapInput : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IScrollHandler
    {
        public MapScreen Owner;

        public void OnPointerDown(PointerEventData e) { if (Owner != null) Owner.PointerDown(e); }
        public void OnPointerUp(PointerEventData e) { if (Owner != null) Owner.PointerUp(e); }
        public void OnDrag(PointerEventData e) { if (Owner != null) Owner.PointerDrag(e); }
        public void OnScroll(PointerEventData e) { if (Owner != null) Owner.PointerScroll(e); }
    }
}
