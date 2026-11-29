using UnityEngine;
using UnityEngine.Rendering;

namespace BouncyUFO
{
    /// <summary>
    /// 화면 빛 번짐(블룸, 11/29 사용자 결정): 1보다 밝게 그려진 것(네온 셰이더·빛 셰이더 = UFO 빛, 총알, 처치 폭발)만
    /// 주변으로 부드럽게 번져 랜턴·네온사인처럼 빛난다. 보통 그림은 밝기 1 이하라 번지지 않는다.
    /// 설정 「빛 효과 줄이기」면 번짐을 약하게(35%). 게임 장면의 전역 Volume에 붙는다(빌더가 만든 NeonBloom 프로필).
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public sealed class NeonBloom : MonoBehaviour
    {
        private const float ReducedWeight = 0.35f;
        private Volume volume;

        private void Awake() => volume = GetComponent<Volume>();

        private void Update()
        {
            float w = SaveSystem.Data.reduceGlow ? ReducedWeight : 1f;
            if (!Mathf.Approximately(volume.weight, w)) volume.weight = w;
        }
    }
}
