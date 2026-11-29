using TMPro;
using UnityEngine;

namespace BouncyUFO
{
    /// <summary>순위표 한 줄: 등수·점수·날짜.</summary>
    public sealed class RankingRow : MonoBehaviour
    {
        public TMP_Text rank;
        public TMP_Text score;
        public TMP_Text date;
    }
}
