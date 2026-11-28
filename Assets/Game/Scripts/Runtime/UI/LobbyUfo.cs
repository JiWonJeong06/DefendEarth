using UnityEngine;

namespace BouncyUFO
{
    /// <summary>
    /// 로비 가운데의 큰 UFO(11/28 사용자 결정: 달 마을 대신). 고른 UFO가 둥실 떠 있고 돔 안에 조종사(내 캐릭터)가 탔다.
    /// 그리는 순서: UFO(뒤) → 조종사(돔 모양 마스크 안쪽만 보임 = 얼굴·목) → 돔 유리(앞).
    /// 지금은 임시: UFO 그림 한 장 + 코드로 그린 돔 유리. 사용자가 UFO 뒤·앞 2장을 그리면 그림으로 바꾼다.
    /// 누르면 통 튄다.
    /// </summary>
    public sealed class LobbyUfo : MonoBehaviour
    {
        private const int UfoScale = 4;     // 32칸 UFO → 화면 128칸(실제 그림 약 104픽셀)
        private const int PilotScale = 2;
        private const int Order = SortOrder.Ufo;

        // 임시 UFO 그림(PlayerUfo 32×32)의 돔 안쪽 칸: (위에서부터 줄, 왼쪽 칸, 오른쪽 칸). 칸 가운데(16,16) 기준
        private static readonly int[,] DomeRows =
        {
            { 8, 14, 17 }, { 9, 12, 19 }, { 10, 12, 19 }, { 11, 11, 20 }, { 12, 11, 20 }, { 13, 11, 20 }, { 14, 11, 20 },
        };

        private SpriteRenderer ufo;
        private PilotView pilot;
        private SquashStretch bounce;
        private Transform body;
        private Vector2 basePx;
        private float time;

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
            var mask = maskGo.AddComponent<SpriteMask>();
            mask.sprite = DomeSprite(new Color32(255, 255, 255, 255), false);
            mask.isCustomRangeActive = true;
            mask.frontSortingOrder = Order + 10;
            mask.backSortingOrder = Order;

            // 조종사: 머리가 돔 가운데 오게. 돔 안쪽 가운데 = UFO 칸 가운데에서 (-0.5, +4.5)칸 × 4배 = (-2, +18)픽셀,
            // 캐릭터 머리 가운데 = 캐릭터 칸 가운데에서 +4칸 × 2배 = +8픽셀 → 조종사 가운데 (-2, +10)
            pilot = PilotView.Create(body, Vector3.zero, PilotScale, Order + 1);
            pilot.transform.localPosition = new Vector3(U(-2f), U(10f), 0f);
            foreach (var sr in pilot.GetComponentsInChildren<SpriteRenderer>(true))
                sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            // 돔 유리(앞): 옅은 하늘색 + 왼쪽 위 반사
            var glass = a.CreateSprite("Glass", DomeSprite(new Color32(200, 235, 255, 46), true), Order + 12, body);
            glass.transform.localScale = Vector3.one * UfoScale;

            Refresh();
        }

        /// <summary>돔 안쪽 모양 스프라이트(마스크·유리). glass면 왼쪽 위에 반사 줄을 그린다.</summary>
        private Sprite DomeSprite(Color32 fill, bool glass)
        {
            const int n = 32;
            var px = new Color32[n * n];
            for (int i = 0; i < DomeRows.GetLength(0); i++)
            {
                int row = DomeRows[i, 0];
                for (int x = DomeRows[i, 1]; x <= DomeRows[i, 2]; x++)
                    px[(n - 1 - row) * n + x] = fill;
            }
            if (glass)
            {
                var shine = new Color32(255, 255, 255, 150);
                px[(n - 1 - 9) * n + 13] = shine;
                px[(n - 1 - 10) * n + 13] = shine;
                px[(n - 1 - 11) * n + 12] = shine;
                px[(n - 1 - 9) * n + 14] = shine;
            }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px);
            tex.Apply(false);
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), Config.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>고른 UFO·꾸민 캐릭터를 다시 그린다.</summary>
        public void Refresh()
        {
            UfoTypes.Apply(ufo, UfoTypes.SelectedIndex);
            pilot.Refresh();
        }

        /// <summary>화면 좌표가 UFO 위인가(누르면 통 튐).</summary>
        public bool Contains(Vector2 worldPos)
        {
            Vector2 d = worldPos - (Vector2)body.position;
            return Mathf.Abs(d.x) < U(14f * UfoScale * 0.5f * 2f) && Mathf.Abs(d.y) < U(9f * UfoScale * 0.5f * 2f);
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
