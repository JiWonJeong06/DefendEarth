using UnityEngine;
using UnityEngine.UI;

namespace BouncyUFO
{
    /// <summary>
    /// Canvas 안의 조종사 그림(11/29 프리팹 UI 3단계). PilotView(게임 그림)와 같은 6부품을 UI Image로 겹친다:
    /// 뒷머리 → 몸통 → 옷 → 눈 → 앞머리 → 머리 장식. Canvas 안이라 창·확인 창과 겹쳐도 순서가 맞다.
    /// 크기는 이 RectTransform 크기(24×36 도트 × 6 = 144×216이 1배). 부품 Image는 꽉 차게(Stretch) 둔다.
    /// </summary>
    public sealed class UIPilot : MonoBehaviour
    {
        public Image backHair, body, outfit, eyes, frontHair, headwear;
        [Tooltip("켜질 때 저장된 모습으로 다시 그림")]
        public bool refreshOnEnable = true;

        private void OnEnable()
        {
            if (refreshOnEnable && GameAssets.Instance != null) Refresh();
        }

        public void Refresh() => Refresh(CharacterLook.FromSave());

        public void Refresh(CharacterLook d)
        {
            var a = GameAssets.Instance;
            if (a == null) return;
            Color hairColor = PilotView.HairColors[PilotView.Mod(d.hairColor, PilotView.HairColors.Length)];
            int hs = PilotView.Mod(d.hairStyle, PilotView.HairStyleCount);
            Put(backHair, Pick(a.charHairBack, hs), hairColor);
            Put(frontHair, Pick(a.charHairFront, hs), hairColor);
            Put(body, a.charBody, PilotView.SkinColors[PilotView.Mod(d.skinColor, PilotView.SkinColors.Length)]);
            Put(eyes, Pick(a.charEyes, PilotView.Mod(d.eyeStyle, PilotView.EyeStyleCount)), PilotView.EyeColors[PilotView.Mod(d.eyeColor, PilotView.EyeColors.Length)]);
            Put(outfit, Pick(a.charOutfits, PilotView.Mod(d.outfit, PilotView.OutfitCount)), Color.white);
            int hw = PilotView.Mod(d.headwear, PilotView.HeadwearCount); // 0 = 없음
            bool tinted = hw > 0 && a.charHeadwearUsesHairColor != null && hw - 1 < a.charHeadwearUsesHairColor.Length && a.charHeadwearUsesHairColor[hw - 1];
            Put(headwear, hw == 0 ? null : Pick(a.charHeadwear, hw - 1), tinted ? hairColor : Color.white);
        }

        private static void Put(Image img, Sprite s, Color c)
        {
            if (img == null) return;
            img.sprite = s;
            img.color = c;
            img.enabled = s != null; // 그림이 없으면 흰 네모가 되지 않게 끔
        }

        private static Sprite Pick(Sprite[] list, int i) => list != null && i >= 0 && i < list.Length ? list[i] : null;
    }
}
