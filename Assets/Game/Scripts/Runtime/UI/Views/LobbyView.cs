using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// 로비 화면 프리팹(Lobby_UI)의 연결표(11/29 프리팹 UI 3단계).
    /// 위 왼쪽 프로필 카드(조종사·닉네임·Lv·경험치), 위 오른쪽 골드, 오른쪽 세로 아이콘(순위표·설정·도감), 아래 시작 버튼.
    /// 가운데 UFO·지구·별은 게임 그림이라 아직 코드(5단계).
    /// </summary>
    public sealed class LobbyView : MonoBehaviour
    {
        public Button profileCard;
        public UIPilot pilot;
        public TMP_Text nickname;
        public TMP_Text level;
        public UIBar xpBar;
        public TMP_Text gold;
        public Button ranking;
        public Button settings;
        public Button dex;
        public Button start;
    }
}
