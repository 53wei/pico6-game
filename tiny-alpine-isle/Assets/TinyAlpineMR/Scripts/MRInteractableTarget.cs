using UnityEngine;
using UnityEngine.EventSystems;

namespace TinyAlpineMR
{
    public enum MRInteractableKind
    {
        Villager = 0,
        DayNightDial = 1,
        WeatherCloud = 2,
        LanternBuildSlot = 3,
        FocusLockToggle = 4
    }

    /// <summary>
    /// 独立同名 MonoBehaviour 文件（确保 Unity 场景与 Prefab 序列化 GUID 100% 稳定）。
    /// 挂在适配真实手指尺度的碰撞盒上，同时兼容 EventSystem (PICO Spatial / XRI 注视捏合) 与鼠标射线。
    /// </summary>
    public class MRInteractableTarget : MonoBehaviour, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public MRInteractableKind kind;
        public MRTabletopInputRouter router;
        private int? _dragPointer;

        internal void ForgetPointer() => _dragPointer = null;

        private void OnDisable()
        {
            if (_dragPointer.HasValue && router != null) router.HandleEndDrag(this);
            _dragPointer = null;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (router != null && !eventData.dragging && !_dragPointer.HasValue) router.HandleClick(this);
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (kind != MRInteractableKind.WeatherCloud || router == null || router.workFocusSafeLock || _dragPointer.HasValue)
                return;
            _dragPointer = eventData.pointerId;
            eventData.eligibleForClick = false;
            router.HandleBeginDrag(this);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (router == null || _dragPointer != eventData.pointerId) return;
            if (eventData.currentInputModule is StandaloneInputModule && eventData.pressEventCamera != null)
            {
                router.HandleDragScreenRay(this, eventData.pressEventCamera.ScreenPointToRay(eventData.position));
            }
            else if (eventData.pointerCurrentRaycast.isValid)
            {
                router.HandleDragWorld(this, eventData.pointerCurrentRaycast.worldPosition);
            }
            else if (Camera.main != null)
            {
                router.HandleDragScreenRay(this, Camera.main.ScreenPointToRay(eventData.position));
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_dragPointer != eventData.pointerId) return;
            _dragPointer = null;
            if (router != null) router.HandleEndDrag(this);
        }
    }
}
