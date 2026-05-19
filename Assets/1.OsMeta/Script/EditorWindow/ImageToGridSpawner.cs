using System.Collections.Generic;
using UnityEngine;

public class ImageToGridSpawner : MonoBehaviour
{
    [Header("Color Mapping")]
    public List<ColorPrefabData> mappings = new List<ColorPrefabData>();

    [Header("Input")]
    public Sprite sourceSprite;
    public Texture2D sourceTexture;

    [Header("Spawn Settings")]
    public float cellSize = 0.1f;
    public bool centerGrid = true;
    public bool ignoreTransparent = true;

    [Header("Color Match")]
    [Tooltip("Ngưỡng lệch màu cho phép. Càng lớn càng dễ match.")]
    public float colorTolerance = 40f;

    [Tooltip("Nếu bật, sẽ luôn lấy màu gần nhất dù vượt tolerance.")]
    public bool alwaysPickClosest = false;

    [Header("Debug")]
    public bool logColor = false;
    public bool logMissingColor = true;

    void Start()
    {
        Generate();
    }

    public void Generate()
    {
        Texture2D tex;
        Rect rect;

        if (sourceSprite != null)
        {
            tex = sourceSprite.texture;
            rect = sourceSprite.textureRect;
        }
        else if (sourceTexture != null)
        {
            tex = sourceTexture;
            rect = new Rect(0, 0, tex.width, tex.height);
        }
        else
        {
            Debug.LogError("Thiếu Sprite hoặc Texture!");
            return;
        }

        int width = (int)rect.width;
        int height = (int)rect.height;

        Vector3 offset = centerGrid
            ? new Vector3(width / 2f, height / 2f, 0)
            : Vector3.zero;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int texX = (int)rect.x + x;
                int texY = (int)rect.y + y;

                Color32 pixelColor = tex.GetPixel(texX, texY);

                if (ignoreTransparent && pixelColor.a <= 153)
                    continue;

                ColorPrefabData matchedData = GetBestMatch(pixelColor);

                if (matchedData == null || matchedData.prefab == null)
                {
                    if (logMissingColor)
                    {
                        Debug.LogWarning(
                            $"Không match được màu pixel ({x},{y}) = {Color32ToHex(pixelColor)}"
                        );
                    }
                    continue;
                }

                Vector3 pos = new Vector3(x, y, 0);

                if (centerGrid)
                    pos -= offset;

                pos *= cellSize;

                Instantiate(matchedData.prefab, pos, Quaternion.identity, transform);

                if (logColor)
                {
                    Debug.Log(
                        $"Pixel ({x},{y}) = {Color32ToHex(pixelColor)} -> Match {matchedData.hex} -> Spawn {matchedData.prefab.name}"
                    );
                }
            }
        }
    }

    ColorPrefabData GetBestMatch(Color32 inputColor)
    {
        ColorPrefabData bestMatch = null;
        float bestDistance = float.MaxValue;

        foreach (var data in mappings)
        {
            if (data == null || data.prefab == null || string.IsNullOrWhiteSpace(data.hex))
                continue;

            if (!TryHexToColor32(data.hex, out Color32 mappedColor))
                continue;

            float distance = GetColorDistance(inputColor, mappedColor);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestMatch = data;
            }
        }

        if (bestMatch == null)
            return null;

        if (alwaysPickClosest || bestDistance <= colorTolerance)
            return bestMatch;

        return null;
    }

    float GetColorDistance(Color32 a, Color32 b)
    {
        int dr = a.r - b.r;
        int dg = a.g - b.g;
        int db = a.b - b.b;

        return Mathf.Sqrt(dr * dr + dg * dg + db * db);
    }

    bool TryHexToColor32(string hex, out Color32 color)
    {
        color = new Color32();

        hex = NormalizeHex(hex);

        if (hex.Length != 6)
            return false;

        byte r = byte.Parse(hex.Substring(0, 2), System.Globalization.NumberStyles.HexNumber);
        byte g = byte.Parse(hex.Substring(2, 2), System.Globalization.NumberStyles.HexNumber);
        byte b = byte.Parse(hex.Substring(4, 2), System.Globalization.NumberStyles.HexNumber);

        color = new Color32(r, g, b, 255);
        return true;
    }

    string NormalizeHex(string hex)
    {
        hex = hex.Trim().ToUpper();
        if (hex.StartsWith("#"))
            hex = hex.Substring(1);
        return hex;
    }

    string Color32ToHex(Color32 color)
    {
        return $"#{color.r:X2}{color.g:X2}{color.b:X2}";
    }
}

[System.Serializable]
public class ColorPrefabData
{
    public string hex;
    public GameObject prefab;
}