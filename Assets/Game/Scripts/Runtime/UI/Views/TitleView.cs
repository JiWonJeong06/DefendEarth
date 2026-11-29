using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 타이틀 화면 프리팹(Title_UI)의 연결표(11/29 프리팹 UI 2단계). TitleScreen이 여기 연결된 글자만 켜고 끄고 움직인다.
    /// 자리·색·크기·글꼴은 프리팹에서 마음대로 고쳐도 된다(제목이 튀어나오는 연출은 프리팹 크기를 기준으로 커진다).
    /// </summary>
    public sealed class TitleView : MonoBehaviour
    {
        public TMP_Text title;
        public TMP_Text subtitle;
        public TMP_Text touch;
        public TMP_Text version;
        [Tooltip("광과민성 경고 화면(같은 Canvas의 HealthWarning_UI)")]
        public HealthWarningView warning;
    }
}
