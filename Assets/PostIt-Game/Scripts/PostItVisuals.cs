using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Shared colors / materials for the post-it mini game.
/// Post-it "codes": 0 = empty, 1 = original yellow, 2..5 = stuck by player 1..4.
/// </summary>
public static class PostItVisuals
{
    public const byte Empty = 0;
    public const byte Original = 1;

    private static readonly Color OriginalColor = new(1.00f, 0.88f, 0.25f);

    // Same order as MiniGameManager characters: Blue, Cyan, Pink, Purple
    private static readonly Color[] PlayerColors =
    {
        new(0.30f, 0.60f, 1.00f),
        new(0.25f, 0.92f, 0.85f),
        new(1.00f, 0.50f, 0.75f),
        new(0.70f, 0.45f, 1.00f),
    };

    private static readonly Dictionary<byte, Material> Materials = new();

    public static byte PlayerCode(int playerIndex) => (byte)(2 + Mathf.Clamp(playerIndex, 0, 3));

    public static Color PlayerColor(int playerIndex) => PlayerColors[Mathf.Clamp(playerIndex, 0, 3)];

    public static Color CodeToColor(byte code) => code <= Original ? OriginalColor : PlayerColor(code - 2);

    public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    public static Material GetMaterial(byte code)
    {
        if (Materials.TryGetValue(code, out Material cached) && cached != null)
            return cached;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Standard");

        var material = new Material(shader) { name = $"PostIt_{code}" };
        Color color = CodeToColor(code);
        material.color = color;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.15f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off); // visible from both sides

        Materials[code] = material;
        return material;
    }

    /// <summary>Creates a single post-it quad (no collider, no shadow).</summary>
    public static GameObject CreateNote(string name, Transform parent, float size, byte code)
    {
        GameObject note = GameObject.CreatePrimitive(PrimitiveType.Quad);
        note.name = name;
        Object.Destroy(note.GetComponent<Collider>());

        note.transform.SetParent(parent, false);
        note.transform.localScale = Vector3.one * size;

        var meshRenderer = note.GetComponent<MeshRenderer>();
        meshRenderer.sharedMaterial = GetMaterial(code);
        meshRenderer.shadowCastingMode = ShadowCastingMode.Off;

        return note;
    }

    public static void SetCode(GameObject note, byte code)
    {
        if (note != null)
            note.GetComponent<MeshRenderer>().sharedMaterial = GetMaterial(code);
    }
}
