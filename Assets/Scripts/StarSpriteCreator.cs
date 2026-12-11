using UnityEngine;
using System.IO;

[DefaultExecutionOrder(-1000)]
public class StarSpriteCreator : MonoBehaviour
{
    private const string GoldStarPath = "Assets/Sprites/UI/Star_Gold.png";
    private const string DiamondStarPath = "Assets/Sprites/UI/Star_Diamond.png";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void GenerateOnEditorPlay()
    {
        if (!Application.isPlaying) return;
        GenerateSprites();
    }

    [UnityEditor.MenuItem("Tools/Stars/Generate Gold & Diamond Stars")]
    public static void GenerateSprites()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(GoldStarPath));
        Directory.CreateDirectory(Path.GetDirectoryName(DiamondStarPath));

        if (!File.Exists(GoldStarPath))
            CreateGoldStar(GoldStarPath);
        if (!File.Exists(DiamondStarPath))
            CreateDiamondStar(DiamondStarPath);

        UnityEditor.AssetDatabase.Refresh();
        ConfigureImport(GoldStarPath);
        ConfigureImport(DiamondStarPath);
        Debug.Log("[StarSpriteCreator] Stars generated at " + GoldStarPath + " & " + DiamondStarPath);
    }
#else
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void GenerateOnBuild() { }
#endif

    private static void CreateGoldStar(string path)
    {
        int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color goldBright = new Color(1f, 0.88f, 0.25f, 1f);
        Color goldMid = new Color(1f, 0.75f, 0.1f, 1f);
        Color goldDark = new Color(0.85f, 0.55f, 0.05f, 1f);

        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float outerR = size * 0.42f;
        float innerR = size * 0.18f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float angle = Mathf.Atan2(p.y, p.x);
                float dist = p.magnitude;

                float starR = StarRadius(angle, outerR, innerR, 5);
                float edge = Mathf.Abs(dist - starR);
                float aa = Mathf.Clamp01(1f - edge * 2f);

                float t = dist / outerR;
                Color c = Color.Lerp(goldBright, goldDark, t * 0.7f);
                c = Color.Lerp(c, goldMid, Mathf.Pow(t, 2f) * 0.5f);

                // Tip glow
                float tipGlow = 0f;
                for (int i = 0; i < 5; i++)
                {
                    float tipAngle = i * 2f * Mathf.PI / 5f - Mathf.PI / 2f;
                    float tipDist = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, tipAngle * Mathf.Rad2Deg));
                    tipGlow += Mathf.Exp(-tipDist * 0.1f) * Mathf.Exp(-(dist - outerR) * (dist - outerR) * 0.002f);
                }
                c += new Color(1f, 1f, 0.6f, 0f) * Mathf.Clamp01(tipGlow * 0.3f);

                c.a = aa;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void CreateDiamondStar(string path)
    {
        int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Color diaBright = new Color(0.9f, 0.98f, 1f, 1f);
        Color diaMid = new Color(0.6f, 0.85f, 1f, 1f);
        Color diaDark = new Color(0.3f, 0.6f, 0.95f, 1f);
        Color sparkle = new Color(1f, 1f, 1f, 1f);

        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float outerR = size * 0.42f;
        float innerR = size * 0.16f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float angle = Mathf.Atan2(p.y, p.x);
                float dist = p.magnitude;

                float starR = StarRadius(angle, outerR, innerR, 4);
                float edge = Mathf.Abs(dist - starR);
                float aa = Mathf.Clamp01(1f - edge * 2f);

                float t = dist / outerR;
                Color c = Color.Lerp(diaBright, diaDark, t * 0.6f);
                c = Color.Lerp(c, diaMid, Mathf.Pow(t, 1.5f) * 0.4f);

                // Corner highlights
                float cornerGlow = 0f;
                for (int i = 0; i < 4; i++)
                {
                    float cornerAngle = i * Mathf.PI / 2f - Mathf.PI / 4f;
                    float angleDiff = Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, cornerAngle * Mathf.Rad2Deg));
                    if (angleDiff < 15f && dist > outerR * 0.7f)
                        cornerGlow += Mathf.Exp(-angleDiff * 0.3f) * (1f - t);
                }
                c += sparkle * Mathf.Clamp01(cornerGlow * 2f);

                // Center sparkle
                float centerGlow = Mathf.Exp(-dist * dist * 0.0008f) * 0.6f;
                c += sparkle * centerGlow;

                c.a = aa;
                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static float StarRadius(float angle, float outerR, float innerR, int points)
    {
        float slice = 2f * Mathf.PI / points;
        float halfSlice = slice * 0.5f;
        float localAngle = (angle + halfSlice + points * Mathf.PI) % slice - halfSlice;
        return Mathf.Lerp(innerR, outerR, Mathf.Cos(localAngle * points) * 0.5f + 0.5f);
    }

#if UNITY_EDITOR
    private static void ConfigureImport(string path)
    {
        var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
        if (importer != null)
        {
            importer.textureType = UnityEditor.TextureImporterType.Sprite;
            importer.spriteImportMode = UnityEditor.SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }
    }
#endif
}