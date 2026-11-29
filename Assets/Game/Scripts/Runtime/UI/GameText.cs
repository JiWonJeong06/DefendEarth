using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace BouncyUFO
{
    /// <summary>
    /// 화면 글자. 글자는 번역 키로 넣는다(GameText.Create(... key ...)).
    /// 11/29 사용자 결정: 빨리 읽히게 **둥근 글꼴 전부** — 배민 주아체(한글·영어) → M PLUS Rounded 1c(일본어) → 갈무리(주아에 없는 드문 한글) 순서로 찾는다.
    /// 실행할 때 필요한 글자만 SDF로 그려서 쓴다(어떤 화면 배율에서도 또렷, 한·일 글자가 많아도 가볍다).
    /// </summary>
    public static class GameText
    {
        public enum Style
        {
            /// <summary>Galmuri11, 12픽셀 글자 (제목·숫자·버튼)</summary>
            Title,
            /// <summary>Galmuri9, 10픽셀 글자 (설명·작은 글씨)</summary>
            Body,
        }


        private static int NativePixels(Style style) => style == Style.Title ? 12 : 10;

        /// <summary>두 갈무리 글꼴(Galmuri11·9) 모두에 이 글자가 있는지(없으면 화면에 □로 나온다).</summary>
        public static bool HasGlyph(char c)
        {
            var t = FontFor(Style.Title);
            var b = FontFor(Style.Body);
            return t != null && b != null && t.HasCharacter(c, true, true) && b.HasCharacter(c, true, true); // 대신 그리는 글꼴까지
        }

        private static TMP_FontAsset shared;

        /// <summary>두 스타일 모두 같은 둥근 글꼴(크기만 다름). 없으면 옛 갈무리.</summary>
        private static TMP_FontAsset FontFor(Style style)
        {
            if (shared != null) return shared;
            var assets = GameAssets.Instance;
            if (assets == null) return null;
            shared = MakeSdf(assets.uiFont != null ? assets.uiFont : assets.titleFont, assets);
            if (shared == null) return null;
            var fallbacks = new List<TMP_FontAsset>();
            var ja = MakeSdf(assets.uiFontJapanese, assets);
            if (ja != null) fallbacks.Add(ja);
            if (assets.uiFont != null)
            {
                var old = MakeSdf(assets.titleFont, assets); // 주아에 없는 드문 한글
                if (old != null) fallbacks.Add(old);
            }
            shared.fallbackFontAssetTable = fallbacks;
            return shared;
        }

        /// <summary>글꼴 하나를 SDF 글자 아틀라스로(필요한 글자만 그때그때 추가).</summary>
        private static TMP_FontAsset MakeSdf(Font font, GameAssets assets)
        {
            if (font == null) return null;
            var asset = TMP_FontAsset.CreateFontAsset(font, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
            if (asset == null) return null;
            asset.name = font.name + " (runtime SDF)";
            if (assets.textShader != null && asset.material != null) asset.material.shader = assets.textShader;
            return asset;
        }

        /// <summary>
        /// 글자를 만든다. scale은 정수 배(1, 2…)로만 키워야 도트가 고르게 보인다.
        /// boxWidthPx는 글자 상자 폭(기준 픽셀). 왼쪽/오른쪽 정렬은 이 상자의 끝에 맞춘다.
        /// wrap이 true면 상자 폭에서 줄을 바꾼다.
        /// </summary>
        public static TextMeshPro Create(string name, Transform parent, Style style, int sortingOrder,
            TextAlignmentOptions align = TextAlignmentOptions.Center, float boxWidthPx = 0f, bool wrap = false, int scale = 1)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * Mathf.Max(1, scale);
            var tmp = go.AddComponent<TextMeshPro>();
            var font = FontFor(style);
            if (font != null) tmp.font = font;

            // TextMeshPro: 글자 크기 10 = 1유닛. 도트 n픽셀 = n/PPU 유닛 → 크기 = n × 10 / PPU
            int ppu = PlayArea.Config != null ? PlayArea.Config.pixelsPerUnit : 16;
            tmp.fontSize = NativePixels(style) * 10f / ppu;
            tmp.alignment = align;
            tmp.textWrappingMode = wrap && boxWidthPx > 0f ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.richText = false;
            tmp.extraPadding = false;
            var rt = tmp.rectTransform;
            float w = boxWidthPx > 0f ? boxWidthPx / ppu : 20f;
            rt.sizeDelta = new Vector2(w, 4f);
            tmp.GetComponent<MeshRenderer>().sortingOrder = sortingOrder;
            return tmp;
        }

        /// <summary>번역 키로 글자를 넣는다. 설정에서 언어를 바꾸면 자동으로 다시 바뀐다.</summary>
        public static void SetKey(TextMeshPro text, string key)
        {
            var loc = text.GetComponent<LocalizedText>();
            if (loc == null) loc = text.gameObject.AddComponent<LocalizedText>();
            loc.SetKey(key);
        }

        /// <summary>번역 키 없이 글자를 직접 넣는다(숫자 등). 이전에 붙은 번역 키는 뗀다.</summary>
        public static void SetPlain(TextMeshPro text, string value)
        {
            var loc = text.GetComponent<LocalizedText>();
            if (loc != null) loc.SetKey(null);
            text.text = value;
        }

        /// <summary>(옛 도트 글꼴 때 흐림 방지용. 11/29 SDF 글꼴로 바꾸면서 할 일 없음 — SDF는 부드러운 필터가 맞다)</summary>
        public static void KeepCrisp() { }
    }
}
