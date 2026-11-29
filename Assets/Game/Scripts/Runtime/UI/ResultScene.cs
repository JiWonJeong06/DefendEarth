using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BouncyUFO
{
    /// <summary>
    /// 결과 씬: 점수(신기록), 최고 기록, 라운드·버틴 시간·콤보, 골드(운석 + 단계 보상 + 첫 클리어 = 이번 판, 가진 골드),
    /// 플레이 경험치와 계정 레벨. 다시 하기 / 로비. 값은 게임 씬이 정산해서 SceneFlow.LastResult로 넘겨준다.
    /// 11/29 프리팹 UI 2단계: 화면은 Canvas 프리팹(Result_UI)에서 고치고, 여기선 값·색·켜고 끄기만 한다.
    /// 조종사 얼굴(게임 그림)은 Result_UI의 PilotAnchor 자리에 코드가 그린다.
    /// </summary>
    public sealed class ResultScene : MonoBehaviour
    {
        [Tooltip("장면의 Result_UI(메뉴 UI 공사 > 2가 연결)")]
        [SerializeField] private ResultView view;

        private static readonly Color Gold = new Color(1f, 0.86f, 0.4f);

        private float xpShown;
        private float xpTarget;
        private float shownAt;

        private void Start()
        {
            StarField.Create(transform, 25);
            var r = SceneFlow.HasResult ? SceneFlow.LastResult : new RunResult();
            shownAt = Time.unscaledTime;

            if (view == null) view = FindAnyObjectByType<ResultView>(FindObjectsInactive.Include);
            if (view == null) { Debug.LogError("[Bouncy UFO] Result_UI가 장면에 없어요. 메뉴 Bouncy UFO > UI 공사 > 2를 눌러 주세요."); return; }
            var v = view;

            // 11/28 스테이지 방식: 깸 / 나감 / 지구 함락
            if (v.title != null)
            {
                Key(v.title, r.cleared ? "result.clear" : r.quit ? "ui.result.quit" : "result.fail");
                v.title.color = r.cleared ? new Color(0.6f, 1f, 0.6f) : r.quit ? new Color(0.75f, 0.85f, 1f) : new Color(1f, 0.55f, 0.5f);
            }
            if (v.newRecord != null) v.newRecord.gameObject.SetActive(r.newBest);
            if (v.score != null) v.score.text = r.score.ToString();

            Set(v.best, r.bestScore.ToString(), Color.white);
            Set(v.round, Stages.Label(r.round), Color.white);
            int sec = Mathf.FloorToInt(r.seconds);
            Set(v.time, $"{sec / 60}:{sec % 60:00}", Color.white);
            // 이번 판 최고 콤보(11/29, 08 문서). 지금까지 최고를 넘었으면 노랑
            Set(v.combo, r.maxCombo.ToString(), r.newBestCombo && r.maxCombo > 0 ? new Color(1f, 0.92f, 0.45f) : Combo.ColorOf(Combo.TierOf(r.maxCombo)));

            Set(v.meteorGold, "+" + r.meteorGold, Gold);
            Set(v.stageGold, "+" + r.stageGold, Gold);
            Set(v.clearGold, "+" + r.clearGold, Gold);
            Set(v.totalGold, (r.totalGold + r.clearGold).ToString(), Gold);
            Set(v.walletGold, r.walletGold.ToString(), new Color(0.8f, 0.8f, 0.85f));

            // 플레이 경험치 → 계정 레벨
            Set(v.xp, "+" + r.xpGained, new Color(0.6f, 1f, 0.7f));
            if (v.level != null) v.level.text = "Lv " + Mathf.Max(1, r.levelAfter);
            xpTarget = r.xpNeedAfter > 0 ? Mathf.Clamp01((float)r.xpAfter / r.xpNeedAfter) : 0f;
            if (v.xpBar != null) v.xpBar.Value = 0f;
            bool leveled = r.levelAfter > r.levelBefore && r.levelBefore > 0;
            if (v.levelUp != null) v.levelUp.gameObject.SetActive(leveled);
            bool unlocked = !leveled && r.cleared && r.firstClear && r.round < Stages.TotalRounds - 1; // 다음 라운드 열림
            if (v.unlocked != null) v.unlocked.gameObject.SetActive(unlocked);

            // 조종사 얼굴: Canvas(그림 순서 1000)보다 위에 보이게 Hud + 100
            if (v.pilotAnchor != null)
            {
                Vector3 p = v.pilotAnchor.position;
                PilotView.Create(transform, new Vector3(p.x, p.y, 0f), Mathf.Max(1, v.pilotScale), SortOrder.Hud + 100);
            }

            if (v.retry != null) v.retry.onClick.AddListener(SceneFlow.StartGame);
            if (v.lobby != null) v.lobby.onClick.AddListener(SceneFlow.GoLobby);
        }

        private static void Key(TMP_Text t, string key)
        {
            var ui = t.GetComponent<UIText>();
            if (ui != null) ui.Key = key;
            else t.text = Localization.Get(key);
        }

        private static void Set(ResultRow row, string value, Color color)
        {
            if (row != null) row.Set(value, color);
        }

        private void Update()
        {
            if (view != null)
            {
                float t = Time.unscaledTime - shownAt;
                if (view.newRecord != null && view.newRecord.gameObject.activeSelf) view.newRecord.alpha = 0.55f + 0.45f * Mathf.PingPong(t * 2.5f, 1f);
                if (view.levelUp != null && view.levelUp.gameObject.activeSelf) view.levelUp.alpha = 0.55f + 0.45f * Mathf.PingPong(t * 2f, 1f);

                // 경험치 바가 차오르는 연출
                xpShown = Mathf.MoveTowards(xpShown, xpTarget, Time.unscaledDeltaTime * 0.8f);
                if (view.xpBar != null) view.xpBar.Value = xpShown;
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) SceneFlow.GoLobby();
        }
    }
}
