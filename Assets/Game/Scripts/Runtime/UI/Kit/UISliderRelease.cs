using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>슬라이더에서 손을 뗐을 때 알려 준다(저장·확인 소리용). Slider 옆에 붙인다.</summary>
    [RequireComponent(typeof(Slider))]
    public sealed class UISliderRelease : MonoBehaviour, IPointerUpHandler
    {
        public event Action<float> Released;

        public void OnPointerUp(PointerEventData e) => Released?.Invoke(GetComponent<Slider>().value);
    }
}
