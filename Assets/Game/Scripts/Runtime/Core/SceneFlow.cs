using UnityEngine;
using UnityEngine.SceneManagement;

namespace BouncyUFO
{
    /// <summary>
    /// 씬 이동과 씬 사이에 넘기는 데이터를 한곳에서 관리한다.
    /// 타이틀 → 로비 → 로딩 → 게임 → 결과. 씬을 더 만들면 여기에 이름을 추가한다.
    /// </summary>
    public static class SceneFlow
    {
        public const string Title = "Title";
        public const string Lobby = "Lobby";
        public const string Loading = "Loading";
        public const string Game = "Game";
        public const string Result = "Result";

        /// <summary>로딩 씬이 다음에 불러올 씬.</summary>
        public static string LoadingTarget { get; private set; } = Game;

        /// <summary>방금 끝난 판의 결과(게임 → 결과 씬으로 전달).</summary>
        public static RunResult LastResult { get; set; }
        public static bool HasResult { get; set; }

        /// <summary>이번 판 라운드(0~19, 11/28 스테이지 방식). 출격 준비에서 고른다.</summary>
        public static int Round { get; set; }

        /// <summary>이번 판이 튜토리얼인지(처음 한 번, 또는 설정의 "튜토리얼 다시 보기" 뒤). 게임 시작 때 정한다.</summary>
        public static bool IsTutorial { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            LoadingTarget = Game;
            HasResult = false;
            IsTutorial = false;
        }

        public static void GoTitle() => Go(Title);
        public static void GoLobby() => Go(Lobby);
        public static void GoResult() => Go(Result);

        /// <summary>설정의 "튜토리얼 하기": 튜토리얼을 지금 바로(이미 했어도).</summary>
        public static void StartTutorial()
        {
            LoadingTarget = Game;
            IsTutorial = true;
            Go(Loading);
        }

        /// <summary>고른 라운드로 시작(출격 준비의 시작 버튼).</summary>
        public static void StartRound(int round)
        {
            Round = Mathf.Clamp(round, 0, Stages.TotalRounds - 1);
            StartGame();
        }

        /// <summary>로딩 화면을 거쳐 게임을 시작한다.</summary>
        public static void StartGame()
        {
            LoadingTarget = Game;
            IsTutorial = false; // 11/29: 튜토리얼은 처음 켤 때(타이틀) 또는 로비 설정의 "튜토리얼 하기"로만
            Go(Loading);
        }

        private static void Go(string scene)
        {
            if (scene != Loading && scene != Game) IsTutorial = false; // 게임을 떠나면 튜토리얼 표시도 끝(로비 강화 표시가 원래대로)
            Time.timeScale = 1f;
            UiLayer.Reset();
            SceneManager.LoadScene(scene);
        }
    }
}
