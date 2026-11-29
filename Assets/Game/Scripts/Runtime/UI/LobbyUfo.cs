using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 로비 가운데의 큰 UFO(11/28 사용자 결정). 고른 UFO(고른 스킨)가 둥실 떠 있고 돔 안에 조종사(내 캐릭터)가 탔다.
    /// 11/29: 사용자 UFO 그림(48×48)의 돔이 불투명해서, 그리는 순서를
    ///   UFO 그림 → 조종사(돔 모양 마스크 안쪽만 = 얼굴·목) → 돔 유리(돔 색을 반투명하게 덮고 왼쪽 위 반사)
    /// 로 해서 "유리 안에 탄" 느낌을 낸다. 돔 모양은 UFO마다 그림에서 잰 값(DomeSpans). 드릴형은 돔이 없어서 조종사도 없다.
    /// 누르면 통 튄다.
    /// </summary>
    public sealed class LobbyUfo : MonoBehaviour
    {
        private const int UfoScale = 3;     // 48칸 UFO → 화면 144칸(실제 그림 약 114픽셀)
        private const int PilotScale = 2;
        private const int Order = SortOrder.Ufo;
        private const int Cell = 48;

        /// <summary>
        /// UFO 그림 줄(시트 줄 번호)마다 돔 유리 칸: { 위에서부터 줄, 왼쪽 칸, 오른쪽 칸 } (PlayerUfo_48x48에서 잰 값).
        /// null = 돔 없음(드릴형).
        /// </summary>
        private static readonly int[][] DomeSpans =
        {
            // 0 기본형
            new[] { 11,21,26, 12,19,28, 13,16,31, 14,15,32, 15,14,33, 16,13,34, 17,12,35, 18,11,36, 19,11,36, 20,11,36, 21,10,37, 22,10,37, 23,10,37, 24,10,37, 25,10,37, 26,14,33, 27,17,30, 28,19,28 },
            // 1 넓은접시형
            new[] { 17,21,27, 18,18,30, 19,17,31, 20,16,32, 21,15,33, 22,14,34, 23,13,35, 24,13,35, 25,12,36, 26,12,36, 27,12,36, 28,16,32, 29,18,30 },
            // 2 레이저형
            new[] { 11,21,26, 12,19,28, 13,16,31, 14,15,32, 15,14,33, 16,13,34, 17,12,35, 18,11,36, 19,11,36, 20,11,36, 21,10,37, 22,10,37, 23,10,37, 24,10,37, 25,10,37, 26,14,33, 27,17,30, 28,19,28 },
            // 3 드릴형: 돔 없음
            null,
            // 4 폭탄형(위쪽은 상자에 가려짐)
            new[] { 16,13,34, 17,12,35, 18,11,36, 19,11,36, 20,11,36, 21,10,37, 22,10,37, 23,10,37, 24,10,37, 25,10,37, 26,14,33, 27,17,30, 28,19,28 },
        };

        private SpriteRenderer ufo;
        private PilotView pilot;
        private SpriteMask mask;
        private SpriteRenderer glass;
        private SquashStretch bounce;
        private Transform body;
        private Vector2 basePx;
        private float time;
        private int shownRow = -1;

        private GameConfig Config => PlayArea.Config;
        private float U(float px) => Config.PixelsToUnits(px);

        public static LobbyUfo Create(Transform parent, Vector2 centerPx)
        {
            var go = new GameObject("LobbyUfo");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<LobbyUfo>();
            v.Build(centerPx);
            return v;
        }

        private void Build(Vector2 centerPx)
        {
            basePx = centerPx;
            var a = GameAssets.Instance;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            bounce = body.gameObject.AddComponent<SquashStretch>();

            ufo = a.CreateSprite("Ufo", null, Order, body);
            ufo.transform.localScale = Vector3.one * UfoScale;

            // 돔 모양 마스크: 조종사는 이 안쪽만 보인다
            var maskGo = new GameObject("DomeMask");
            maskGo.transform.SetParent(body, false);
            maskGo.transform.localScale = Vector3.one * UfoScale;
            mask = maskGo.AddComponent<SpriteMask>();
            mask.isCustomRangeActive = true;
            mask.frontSortingOrder = Order + 10;
            mask.backSortingOrder = Order;

            pilot = PilotView.Create(body, Vector3.zero, PilotScale, Order + 1);
            foreach (var sr in pilot.GetComponentsInChildren<SpriteRenderer>(true))
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            // 돔 유리(앞): 돔 색을 반투명하게 + 왼쪽 위 반사
            glass = a.CreateSprite("Glass", null, Order + 12, body);
            glass.transform.localScale = Vector3.one * UfoScale;

            Refresh();
        }

        /// <summary>이 UFO 그림 줄의 돔 모양으로 마스크·유리·조종사 자리를 맞춘다.</summary>
        private void LayoutDome(int row)
        {
            if (row == shownRow) return;
            shownRow = row;
            var spans = row >= 0 && row < DomeSpans.Length ? DomeSpans[row] : null;
            bool has = spans != null;
            mask.gameObject.SetActive(has);
            glass.gameObject.SetActive(has);
            pilot.gameObject.SetActive(has);
            if (!has) return;

            mask.sprite = DomeSprite(spans, new Color32(255, 255, 255, 255), false);
            glass.sprite = DomeSprite(spans, new Color32(198, 219, 255, 120), true);

            // 조종사 머리(캐릭터 칸 가운데에서 +4칸)를 돔 가운데에 맞춘다
            int top = spans[0], bottom = spans[spans.Length - 3];
            float domeCenterFromTop = (top + bottom) * 0.5f;                 // 그림 칸 위에서
            float domeCenterUp = (Cell * 0.5f - domeCenterFromTop) * UfoScale; // 칸 가운데보다 위로(화면 픽셀)
            float pilotY = Mathf.Round(domeCenterUp - 4f * PilotScale + 4f);  // 얼굴이 돔 아래쪽까지 보이게 살짝 아래
            pilot.transform.localPosition = new Vector3(0f, U(pilotY), 0f);
        }

        /// <summary>돔 모양 스프라이트(48칸, 가운데 기준). glass면 왼쪽 위에 반사 점을 찍는다.</summary>
        private Sprite DomeSprite(int[] spans, Color32 fill, bool glassShine)
        {
            var px = new Color32[Cell * Cell];
            for (int i = 0; i + 2 < spans.Length; i += 3)
            {
                int row = spans[i];
                for (int x = spans[i + 1]; x <= spans[i + 2]; x++)
                    px[(Cell - 1 - row) * Cell + x] = fill;
            }
            if (glassShine)
            {
                // 첫 줄들의 왼쪽 안쪽에 짧은 반사 줄
                var shine = new Color32(255, 255, 255, 170);
                for (int k = 1; k <= 3 && 3 * k + 2 < spans.Length; k++)
                {
                    int row = spans[3 * k], left = spans[3 * k + 1] + 2;
                    px[(Cell - 1 - row) * Cell + left] = shine;
                    if (k == 1) px[(Cell - 1 - row) * Cell + left + 1] = shine;
                }
            }
            var tex = new Texture2D(Cell, Cell, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, Cell, Cell), new Vector2(0.5f, 0.5f), Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>고른 UFO(스킨)·꾸민 캐릭터를 다시 그린다.</summary>
        public void Refresh()
        {
            int index = UfoTypes.SelectedIndex;
            UfoTypes.Apply(ufo, index);
            LayoutDome(UfoTypes.All[index].sprite);
            pilot.Refresh();
        }

        /// <summary>화면 좌표가 UFO 위인가(누르면 통 튐).</summary>
        public bool Contains(Vector2 worldPos)
        {
            Vector2 d = worldPos - (Vector2)body.position;
            return Mathf.Abs(d.x) < U(19f * UfoScale) && Mathf.Abs(d.y) < U(16f * UfoScale);
        }

        public void Poke()
        {
            bounce.Punch(0.25f);
            Sound.Play(Sfx.Click, 1.2f, 0.6f);
        }

        private void Update()
        {
            // 둥실: 위아래 2픽셀(정수 픽셀로)
            time += Time.deltaTime;
            float bob = Mathf.Round(Mathf.Sin(time * 1.6f) * 2f);
            body.localPosition = new Vector3(U(basePx.x), U(basePx.y + bob), 0f);
        }
    }
}
