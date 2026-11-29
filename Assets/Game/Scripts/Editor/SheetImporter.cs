using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace BouncyUFO.EditorTools
{
    /// <summary>
    /// 스프라이트 시트 자동 자르기(11/28). `Assets/Art/Sheets/이름_가로x세로.png`를 넣으면
    /// 그 칸 크기로 잘라 `이름_r줄_c칸` 스프라이트를 만든다(줄은 위에서부터, 칸은 왼쪽부터, 0부터).
    /// 도트 설정도 같이: PPU 16, Point(흐림 없음), 압축 없음, 밉맵 없음, 기준점 칸 가운데.
    /// 시트를 넓히거나(칸 추가) 같은 이름으로 덮어쓰면 다시 잘린다. 칸 크기를 바꾸려면 파일 이름의 숫자도 바꾼다.
    /// </summary>
    public sealed class SheetImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/Art/Sheets/";
        private static readonly Regex SizePattern = new Regex(@"^(?<name>.+)_(?<w>\d+)x(?<h>\d+)$");

        private void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith(Folder)) return;
            var m = SizePattern.Match(Path.GetFileNameWithoutExtension(path));
            if (!m.Success) return;
            string name = m.Groups["name"].Value;
            int cw = int.Parse(m.Groups["w"].Value), ch = int.Parse(m.Groups["h"].Value);
            if (cw <= 0 || ch <= 0 || !TryReadPngSize(path, out int w, out int h)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            // 칸 전체를 사각형 그대로(Full Rect): 네온 셰이더가 빛을 그림 밖까지 번지게 꼭짓점을 넓힐 수 있게(11/29)
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            int cols = w / cw, rows = h / ch;
            var metas = new SpriteMetaData[cols * rows];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    metas[r * cols + c] = new SpriteMetaData
                    {
                        name = name + "_r" + r + "_c" + c,
                        rect = new Rect(c * cw, h - (r + 1) * ch, cw, ch), // 텍스처는 아래가 0이라 줄을 뒤집는다
                        alignment = (int)SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        // UI 시트(UI_16x16)는 9칸 늘리기(9-slice) 테두리 4픽셀: 버튼·창이 늘어나도 테두리 두께 그대로(11/29)
                        border = name == "UI" ? new Vector4(4, 4, 4, 4) : Vector4.zero,
                    };
#pragma warning disable 0618 // 칸 단위 자르기에는 이것이 가장 간단하다(Unity 6에서도 동작)
            importer.spritesheet = metas;
#pragma warning restore 0618
        }

        /// <summary>PNG 머리(IHDR)에서 가로·세로를 읽는다(가져오기 전이라 텍스처가 아직 없음).</summary>
        private static bool TryReadPngSize(string assetPath, out int w, out int h)
        {
            w = h = 0;
            try
            {
                string full = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? "", assetPath);
                using (var fs = File.OpenRead(full))
                {
                    var b = new byte[24];
                    if (fs.Read(b, 0, 24) < 24) return false;
                    w = (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
                    h = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
                    return w > 0 && h > 0;
                }
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
