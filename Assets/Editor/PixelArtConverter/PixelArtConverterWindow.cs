using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TestProject.EditorTools
{
    public sealed class PixelArtConverterWindow : EditorWindow
    {
        private const int MaxPaletteColors = 256;

        [SerializeField] private Texture2D sourceTexture;
        [SerializeField] private Texture2D paletteTexture;
        [SerializeField] private int targetHeight = 80;
        [SerializeField] private int generatedColorCount = 16;
        [SerializeField] private int outputScale = 1;
        [SerializeField] private float alphaThreshold = 0.05f;
        [SerializeField] private bool useDithering;
        [SerializeField] private bool createOutline;
        [SerializeField] private Color outlineColor = new Color32(22, 20, 31, 255);
        [SerializeField] private float pixelsPerUnit = 32f;

        private Texture2D previewTexture;
        private Vector2 scrollPosition;
        private string statusMessage;
        private MessageType statusType = MessageType.Info;

        [MenuItem("Tools/Pixel Art Converter")]
        private static void OpenWindow()
        {
            PixelArtConverterWindow window = GetWindow<PixelArtConverterWindow>();
            window.titleContent = new GUIContent("Pixel Art Converter");
            window.minSize = new Vector2(430f, 620f);
            window.Show();
        }

        private void OnDisable()
        {
            DestroyPreview();
        }

        private void OnGUI()
        {
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

            EditorGUILayout.LabelField("2D Image to Pixel Art", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "일반 이미지를 저해상도와 제한 팔레트로 변환하는 출발점입니다. " +
                "최종 얼굴, 손, 무기 실루엣은 Pixel Studio에서 소량 보정하는 것이 좋습니다.",
                MessageType.Info);

            EditorGUI.BeginChangeCheck();
            sourceTexture = (Texture2D)EditorGUILayout.ObjectField(
                new GUIContent("Source Image", "투명 PNG를 권장합니다."),
                sourceTexture,
                typeof(Texture2D),
                false);

            targetHeight = EditorGUILayout.IntSlider(
                new GUIContent("Target Height", "변환 결과의 실제 세로 픽셀 수입니다."),
                targetHeight,
                8,
                512);

            paletteTexture = (Texture2D)EditorGUILayout.ObjectField(
                new GUIContent(
                    "Fixed Palette (Optional)",
                    "애니메이션 전체에 동일한 색을 쓰려면 팔레트 색이 들어 있는 작은 PNG를 지정하세요."),
                paletteTexture,
                typeof(Texture2D),
                false);

            using (new EditorGUI.DisabledScope(paletteTexture != null))
            {
                generatedColorCount = EditorGUILayout.IntSlider(
                    new GUIContent("Generated Colors", "투명색을 제외한 목표 색상 수입니다."),
                    generatedColorCount,
                    2,
                    64);
            }

            useDithering = EditorGUILayout.Toggle(
                new GUIContent("Floyd-Steinberg Dithering", "색 띠를 줄이지만 캐릭터에는 노이즈가 생길 수 있습니다."),
                useDithering);

            createOutline = EditorGUILayout.Toggle(
                new GUIContent("Add 1px Outline", "투명 영역과 맞닿은 캐릭터 안쪽 픽셀을 외곽선 색으로 바꿉니다."),
                createOutline);

            if (createOutline)
            {
                outlineColor = EditorGUILayout.ColorField("Outline Color", outlineColor);
            }

            alphaThreshold = EditorGUILayout.Slider(
                new GUIContent("Alpha Cutoff", "이 값보다 투명한 픽셀은 완전히 제거합니다."),
                alphaThreshold,
                0f,
                1f);

            outputScale = EditorGUILayout.IntSlider(
                new GUIContent("PNG Scale", "게임용은 1x를 권장합니다. 공유용 확대본은 2x~8x를 사용하세요."),
                outputScale,
                1,
                8);

            pixelsPerUnit = Mathf.Max(
                1f,
                EditorGUILayout.FloatField(
                    new GUIContent("Pixels Per Unit", "저장한 Sprite에 자동 적용합니다."),
                    pixelsPerUnit));

            if (EditorGUI.EndChangeCheck())
            {
                statusMessage = null;
            }

            EditorGUILayout.Space(8f);

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(sourceTexture == null))
                {
                    if (GUILayout.Button("Generate Preview", GUILayout.Height(32f)))
                    {
                        GeneratePreview();
                    }

                    if (GUILayout.Button("Convert && Save PNG", GUILayout.Height(32f)))
                    {
                        ConvertAndSave();
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(statusMessage))
            {
                EditorGUILayout.HelpBox(statusMessage, statusType);
            }

            DrawPreview();

            EditorGUILayout.Space(8f);
            EditorGUILayout.HelpBox(
                "애니메이션 팁: 첫 프레임에서 만든 팔레트 이미지를 Fixed Palette에 넣고 " +
                "모든 프레임에 재사용하면 색이 프레임마다 반짝이는 현상을 줄일 수 있습니다.",
                MessageType.None);

            EditorGUILayout.EndScrollView();
        }

        private void GeneratePreview()
        {
            try
            {
                DestroyPreview();
                previewTexture = ConvertTexture(sourceTexture);
                previewTexture.hideFlags = HideFlags.HideAndDontSave;
                SetStatus(
                    $"미리보기 생성 완료: {previewTexture.width} x {previewTexture.height}, " +
                    $"팔레트 {(paletteTexture != null ? "고정" : generatedColorCount + "색 자동 생성")}",
                    MessageType.Info);
            }
            catch (Exception exception)
            {
                SetStatus($"변환 실패: {exception.Message}", MessageType.Error);
                Debug.LogException(exception);
            }
        }

        private void ConvertAndSave()
        {
            try
            {
                Texture2D converted = ConvertTexture(sourceTexture);
                string defaultName = sourceTexture.name + "_pixel";
                string assetPath = EditorUtility.SaveFilePanelInProject(
                    "Save Pixel Art PNG",
                    defaultName,
                    "png",
                    "Assets 폴더 안에 저장할 위치를 선택하세요.");

                if (string.IsNullOrWhiteSpace(assetPath))
                {
                    DestroyImmediate(converted);
                    return;
                }

                Texture2D output = outputScale == 1
                    ? converted
                    : ScaleNearest(converted, outputScale);

                string absolutePath = Path.GetFullPath(assetPath);
                File.WriteAllBytes(absolutePath, output.EncodeToPNG());

                if (output != converted)
                {
                    DestroyImmediate(output);
                }

                DestroyImmediate(converted);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                ConfigureSpriteImporter(assetPath);

                Selection.activeObject = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
                EditorGUIUtility.PingObject(Selection.activeObject);
                SetStatus($"저장 완료: {assetPath}", MessageType.Info);
            }
            catch (Exception exception)
            {
                SetStatus($"저장 실패: {exception.Message}", MessageType.Error);
                Debug.LogException(exception);
            }
        }

        private Texture2D ConvertTexture(Texture2D source)
        {
            if (source == null)
            {
                throw new InvalidOperationException("Source Image를 지정하세요.");
            }

            Texture2D readableSource = CreateReadableCopy(source);
            int outputHeight = Mathf.Clamp(targetHeight, 8, 512);
            int outputWidth = Mathf.Max(
                1,
                Mathf.RoundToInt(readableSource.width * (outputHeight / (float)readableSource.height)));

            Color32[] reducedPixels = Downsample(readableSource, outputWidth, outputHeight);
            DestroyImmediate(readableSource);

            List<Color32> palette = paletteTexture != null
                ? ExtractPalette(paletteTexture)
                : BuildMedianCutPalette(reducedPixels, generatedColorCount, alphaThreshold);

            if (palette.Count == 0)
            {
                throw new InvalidOperationException("불투명한 픽셀이나 사용 가능한 팔레트 색상이 없습니다.");
            }

            Color32[] quantizedPixels = useDithering
                ? QuantizeWithDithering(reducedPixels, outputWidth, outputHeight, palette, alphaThreshold)
                : Quantize(reducedPixels, palette, alphaThreshold);

            if (createOutline)
            {
                ApplyInnerOutline(quantizedPixels, outputWidth, outputHeight, (Color32)outlineColor, alphaThreshold);
            }

            Texture2D result = new Texture2D(outputWidth, outputHeight, TextureFormat.RGBA32, false);
            result.name = source.name + "_pixel";
            result.filterMode = FilterMode.Point;
            result.wrapMode = TextureWrapMode.Clamp;
            result.SetPixels32(quantizedPixels);
            result.Apply(false, false);
            return result;
        }

        private static Texture2D CreateReadableCopy(Texture source)
        {
            RenderTexture temporary = RenderTexture.GetTemporary(
                source.width,
                source.height,
                0,
                RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);

            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(source, temporary);
            RenderTexture.active = temporary;

            Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            readable.Apply(false, false);

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(temporary);
            return readable;
        }

        private static Color32[] Downsample(Texture2D source, int width, int height)
        {
            Color32[] output = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    output[y * width + x] = source.GetPixelBilinear(u, v);
                }
            }

            return output;
        }

        private static List<Color32> ExtractPalette(Texture2D texture)
        {
            Texture2D readable = CreateReadableCopy(texture);
            Color32[] pixels = readable.GetPixels32();
            DestroyImmediate(readable);

            List<Color32> palette = new List<Color32>();
            HashSet<int> seen = new HashSet<int>();
            foreach (Color32 pixel in pixels)
            {
                if (pixel.a == 0)
                {
                    continue;
                }

                Color32 opaque = new Color32(pixel.r, pixel.g, pixel.b, 255);
                int key = opaque.r | (opaque.g << 8) | (opaque.b << 16);
                if (seen.Add(key))
                {
                    palette.Add(opaque);
                    if (palette.Count >= MaxPaletteColors)
                    {
                        break;
                    }
                }
            }

            return palette;
        }

        private static List<Color32> BuildMedianCutPalette(
            Color32[] pixels,
            int requestedColors,
            float cutoff)
        {
            byte alphaCutoff = (byte)Mathf.RoundToInt(cutoff * 255f);
            List<Color32> opaquePixels = new List<Color32>(pixels.Length);
            foreach (Color32 pixel in pixels)
            {
                if (pixel.a > alphaCutoff)
                {
                    opaquePixels.Add(new Color32(pixel.r, pixel.g, pixel.b, 255));
                }
            }

            if (opaquePixels.Count == 0)
            {
                return new List<Color32>();
            }

            List<ColorBox> boxes = new List<ColorBox> { new ColorBox(opaquePixels) };
            int colorLimit = Mathf.Clamp(requestedColors, 2, MaxPaletteColors);

            while (boxes.Count < colorLimit)
            {
                int splitIndex = FindSplittableBox(boxes);
                if (splitIndex < 0)
                {
                    break;
                }

                ColorBox box = boxes[splitIndex];
                box.Split(out ColorBox first, out ColorBox second);
                boxes.RemoveAt(splitIndex);
                boxes.Add(first);
                boxes.Add(second);
            }

            List<Color32> palette = new List<Color32>(boxes.Count);
            foreach (ColorBox box in boxes)
            {
                palette.Add(box.AverageColor());
            }

            return palette;
        }

        private static int FindSplittableBox(IReadOnlyList<ColorBox> boxes)
        {
            int bestIndex = -1;
            int bestScore = -1;
            for (int i = 0; i < boxes.Count; i++)
            {
                if (boxes[i].Count < 2)
                {
                    continue;
                }

                int score = boxes[i].Range * boxes[i].Count;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private static Color32[] Quantize(Color32[] pixels, IReadOnlyList<Color32> palette, float cutoff)
        {
            byte alphaCutoff = (byte)Mathf.RoundToInt(cutoff * 255f);
            Color32[] output = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 source = pixels[i];
                if (source.a <= alphaCutoff)
                {
                    output[i] = Color.clear;
                    continue;
                }

                Color32 nearest = FindNearestColor(source, palette);
                nearest.a = source.a;
                output[i] = nearest;
            }

            return output;
        }

        private static Color32[] QuantizeWithDithering(
            Color32[] pixels,
            int width,
            int height,
            IReadOnlyList<Color32> palette,
            float cutoff)
        {
            byte alphaCutoff = (byte)Mathf.RoundToInt(cutoff * 255f);
            Vector3[] working = new Vector3[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                working[i] = new Vector3(pixels[i].r, pixels[i].g, pixels[i].b);
            }

            Color32[] output = new Color32[pixels.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    if (pixels[index].a <= alphaCutoff)
                    {
                        output[index] = Color.clear;
                        continue;
                    }

                    Color32 current = new Color32(
                        ClampByte(working[index].x),
                        ClampByte(working[index].y),
                        ClampByte(working[index].z),
                        pixels[index].a);

                    Color32 nearest = FindNearestColor(current, palette);
                    nearest.a = pixels[index].a;
                    output[index] = nearest;

                    Vector3 error = working[index] - new Vector3(nearest.r, nearest.g, nearest.b);
                    DiffuseError(working, pixels, width, height, x + 1, y, error, 7f / 16f, alphaCutoff);
                    DiffuseError(working, pixels, width, height, x - 1, y + 1, error, 3f / 16f, alphaCutoff);
                    DiffuseError(working, pixels, width, height, x, y + 1, error, 5f / 16f, alphaCutoff);
                    DiffuseError(working, pixels, width, height, x + 1, y + 1, error, 1f / 16f, alphaCutoff);
                }
            }

            return output;
        }

        private static void DiffuseError(
            Vector3[] working,
            Color32[] source,
            int width,
            int height,
            int x,
            int y,
            Vector3 error,
            float weight,
            byte alphaCutoff)
        {
            if (x < 0 || x >= width || y < 0 || y >= height)
            {
                return;
            }

            int index = y * width + x;
            if (source[index].a <= alphaCutoff)
            {
                return;
            }

            working[index] += error * weight;
        }

        private static Color32 FindNearestColor(Color32 source, IReadOnlyList<Color32> palette)
        {
            Color32 nearest = palette[0];
            int bestDistance = int.MaxValue;
            for (int i = 0; i < palette.Count; i++)
            {
                Color32 candidate = palette[i];
                int red = source.r - candidate.r;
                int green = source.g - candidate.g;
                int blue = source.b - candidate.b;

                // Human vision is more sensitive to green, then red, then blue.
                int distance = red * red * 3 + green * green * 4 + blue * blue * 2;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearest = candidate;
                }
            }

            return nearest;
        }

        private static void ApplyInnerOutline(
            Color32[] pixels,
            int width,
            int height,
            Color32 outline,
            float cutoff)
        {
            byte alphaCutoff = (byte)Mathf.RoundToInt(cutoff * 255f);
            Color32[] original = (Color32[])pixels.Clone();
            outline.a = 255;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = y * width + x;
                    if (original[index].a <= alphaCutoff)
                    {
                        continue;
                    }

                    if (TouchesTransparency(original, width, height, x, y, alphaCutoff))
                    {
                        outline.a = original[index].a;
                        pixels[index] = outline;
                    }
                }
            }
        }

        private static bool TouchesTransparency(
            Color32[] pixels,
            int width,
            int height,
            int x,
            int y,
            byte alphaCutoff)
        {
            for (int offsetY = -1; offsetY <= 1; offsetY++)
            {
                for (int offsetX = -1; offsetX <= 1; offsetX++)
                {
                    if (offsetX == 0 && offsetY == 0)
                    {
                        continue;
                    }

                    int sampleX = x + offsetX;
                    int sampleY = y + offsetY;
                    if (sampleX < 0 || sampleX >= width || sampleY < 0 || sampleY >= height)
                    {
                        return true;
                    }

                    if (pixels[sampleY * width + sampleX].a <= alphaCutoff)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static Texture2D ScaleNearest(Texture2D source, int scale)
        {
            int width = source.width * scale;
            int height = source.height * scale;
            Color32[] sourcePixels = source.GetPixels32();
            Color32[] output = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                int sourceY = y / scale;
                for (int x = 0; x < width; x++)
                {
                    output[y * width + x] = sourcePixels[sourceY * source.width + x / scale];
                }
            }

            Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
            result.filterMode = FilterMode.Point;
            result.wrapMode = TextureWrapMode.Clamp;
            result.SetPixels32(output);
            result.Apply(false, false);
            return result;
        }

        private void DrawPreview()
        {
            if (previewTexture == null)
            {
                return;
            }

            EditorGUILayout.Space(12f);
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);

            Rect available = GUILayoutUtility.GetRect(
                64f,
                Mathf.Min(position.width - 36f, 420f),
                64f,
                320f,
                GUILayout.ExpandWidth(true));

            float scale = Mathf.Min(
                available.width / previewTexture.width,
                available.height / previewTexture.height);
            scale = Mathf.Max(1f, Mathf.Floor(scale));

            float width = previewTexture.width * scale;
            float height = previewTexture.height * scale;
            Rect previewRect = new Rect(
                available.x + (available.width - width) * 0.5f,
                available.y + (available.height - height) * 0.5f,
                width,
                height);

            EditorGUI.DrawTextureTransparent(previewRect, previewTexture, ScaleMode.StretchToFill);
            EditorGUILayout.LabelField(
                $"{previewTexture.width} x {previewTexture.height}px (미리보기 {scale:0}x)",
                EditorStyles.centeredGreyMiniLabel);
        }

        private void ConfigureSpriteImporter(string assetPath)
        {
            if (!(AssetImporter.GetAtPath(assetPath) is TextureImporter importer))
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = pixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
        }

        private void SetStatus(string message, MessageType type)
        {
            statusMessage = message;
            statusType = type;
            Repaint();
        }

        private void DestroyPreview()
        {
            if (previewTexture != null)
            {
                DestroyImmediate(previewTexture);
                previewTexture = null;
            }
        }

        private static byte ClampByte(float value)
        {
            return (byte)Mathf.Clamp(Mathf.RoundToInt(value), 0, 255);
        }

        private sealed class ColorBox
        {
            private readonly List<Color32> colors;

            public int Count => colors.Count;
            public int Range { get; private set; }

            public ColorBox(List<Color32> colors)
            {
                this.colors = colors;
                UpdateRange();
            }

            public void Split(out ColorBox first, out ColorBox second)
            {
                FindRanges(out int redRange, out int greenRange, out int blueRange);
                if (redRange >= greenRange && redRange >= blueRange)
                {
                    colors.Sort((left, right) => left.r.CompareTo(right.r));
                }
                else if (greenRange >= blueRange)
                {
                    colors.Sort((left, right) => left.g.CompareTo(right.g));
                }
                else
                {
                    colors.Sort((left, right) => left.b.CompareTo(right.b));
                }

                int middle = colors.Count / 2;
                first = new ColorBox(colors.GetRange(0, middle));
                second = new ColorBox(colors.GetRange(middle, colors.Count - middle));
            }

            public Color32 AverageColor()
            {
                long red = 0;
                long green = 0;
                long blue = 0;
                foreach (Color32 color in colors)
                {
                    red += color.r;
                    green += color.g;
                    blue += color.b;
                }

                int count = Mathf.Max(1, colors.Count);
                return new Color32(
                    (byte)(red / count),
                    (byte)(green / count),
                    (byte)(blue / count),
                    255);
            }

            private void UpdateRange()
            {
                FindRanges(out int redRange, out int greenRange, out int blueRange);
                Range = Mathf.Max(redRange, Mathf.Max(greenRange, blueRange));
            }

            private void FindRanges(out int redRange, out int greenRange, out int blueRange)
            {
                byte minRed = byte.MaxValue;
                byte minGreen = byte.MaxValue;
                byte minBlue = byte.MaxValue;
                byte maxRed = byte.MinValue;
                byte maxGreen = byte.MinValue;
                byte maxBlue = byte.MinValue;

                foreach (Color32 color in colors)
                {
                    minRed = Math.Min(minRed, color.r);
                    minGreen = Math.Min(minGreen, color.g);
                    minBlue = Math.Min(minBlue, color.b);
                    maxRed = Math.Max(maxRed, color.r);
                    maxGreen = Math.Max(maxGreen, color.g);
                    maxBlue = Math.Max(maxBlue, color.b);
                }

                redRange = maxRed - minRed;
                greenRange = maxGreen - minGreen;
                blueRange = maxBlue - minBlue;
            }
        }
    }
}
