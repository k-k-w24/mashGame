using UnityEngine;

/// <summary>
/// 動くプレイヤーに「顔」を付けるビジュアルビルダー。
/// Hierarchy の Player を選んで Inspector 右クリック → Apply Cute Face
/// または Tools メニューから実行。
/// </summary>
public class PlayerFaceBuilder : MonoBehaviour
{
    public enum FaceStyle
    {
        MushroomKid,   // キノコ帽子の子（森向け）
        HappyBlob,     // まるい笑顔
        Explorer       // ヘルメット風＋顔
    }

    [Header("Style")]
    public FaceStyle style = FaceStyle.MushroomKid;
    public Color bodyColor = new Color(0.95f, 0.82f, 0.70f);
    public Color capColor  = new Color(1f, 0.25f, 0.35f);
    public Color eyeColor  = new Color(0.12f, 0.10f, 0.15f);
    public Color cheekColor = new Color(1f, 0.55f, 0.55f);

    [ContextMenu("Apply Cute Face")]
    public void ApplyCuteFace()
    {
        BuildFace(gameObject, style, bodyColor, capColor, eyeColor, cheekColor);
        Debug.Log($"[PlayerFace] '{gameObject.name}' に {style} の顔を付けました");
    }

    /// <summary>任意の Player オブジェクトへ顔を適用</summary>
    public static void BuildFace(
        GameObject player,
        FaceStyle style = FaceStyle.MushroomKid,
        Color? bodyColor = null,
        Color? capColor = null,
        Color? eyeColor = null,
        Color? cheekColor = null)
    {
        if (player == null) return;

        Color body  = bodyColor  ?? new Color(0.95f, 0.82f, 0.70f);
        Color cap   = capColor   ?? new Color(1f, 0.25f, 0.35f);
        Color eye   = eyeColor   ?? new Color(0.12f, 0.10f, 0.15f);
        Color cheek = cheekColor ?? new Color(1f, 0.55f, 0.55f);

        // 古い見た目を掃除（コントローラー等は残す）
        ClearVisuals(player);

        // ルートの MeshRenderer（Capsule 本体）は消して、子で組み立てる
        var rootMr = player.GetComponent<MeshRenderer>();
        if (rootMr != null) rootMr.enabled = false;
        var rootMf = player.GetComponent<MeshFilter>();
        if (rootMf != null) rootMf.sharedMesh = null;

        switch (style)
        {
            case FaceStyle.HappyBlob:
                BuildHappyBlob(player.transform, body, eye, cheek);
                break;
            case FaceStyle.Explorer:
                BuildExplorer(player.transform, body, cap, eye, cheek);
                break;
            default:
                BuildMushroomKid(player.transform, body, cap, eye, cheek);
                break;
        }
    }

    static void ClearVisuals(GameObject player)
    {
        // 以前付けたビジュアルだけ消す
        for (int i = player.transform.childCount - 1; i >= 0; i--)
        {
            var child = player.transform.GetChild(i);
            string n = child.name;
            if (n == "Body" || n == "Head" || n == "FaceRoot" || n == "HelmetMesh"
                || n == "HelmetFallback" || n.StartsWith("Visual_") || n == "MushroomHat")
            {
                if (Application.isPlaying) Object.Destroy(child.gameObject);
                else Object.DestroyImmediate(child.gameObject);
            }
        }
    }

    static void BuildMushroomKid(Transform root, Color body, Color cap, Color eye, Color cheek)
    {
        // 胴体
        var torso = Prim(root, "Visual_Body", PrimitiveType.Capsule,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.55f, 0.55f, 0.55f), body);

        // 頭
        var head = Prim(root, "Visual_Head", PrimitiveType.Sphere,
            new Vector3(0f, 1.25f, 0f), Vector3.one * 0.55f, body);

        // 顔パーツは頭の子
        MakeFace(head.transform, eye, cheek, faceScale: 0.55f, forwardZ: 0.28f);

        // キノコ帽子
        var hat = new GameObject("MushroomHat");
        hat.transform.SetParent(root, false);
        hat.transform.localPosition = new Vector3(0f, 1.45f, 0f);

        Prim(hat.transform, "Cap", PrimitiveType.Sphere,
            new Vector3(0f, 0.18f, 0f), new Vector3(0.95f, 0.45f, 0.95f), cap, emission: cap * 0.35f);

        // 白い水玉
        for (int i = 0; i < 4; i++)
        {
            float a = i * 90f * Mathf.Deg2Rad + 0.4f;
            Prim(hat.transform, "Spot_" + i, PrimitiveType.Sphere,
                new Vector3(Mathf.Sin(a) * 0.28f, 0.28f, Mathf.Cos(a) * 0.28f),
                Vector3.one * 0.12f, Color.white, emission: Color.white * 0.8f);
        }

        // 小さな腕
        Prim(root, "Visual_ArmL", PrimitiveType.Capsule,
            new Vector3(-0.38f, 0.65f, 0f), new Vector3(0.14f, 0.22f, 0.14f), body);
        Prim(root, "Visual_ArmR", PrimitiveType.Capsule,
            new Vector3(0.38f, 0.65f, 0f), new Vector3(0.14f, 0.22f, 0.14f), body);

        // 念のため未使用警告回避
        _ = torso;
    }

    static void BuildHappyBlob(Transform root, Color body, Color eye, Color cheek)
    {
        var bodyGo = Prim(root, "Visual_Body", PrimitiveType.Sphere,
            new Vector3(0f, 0.7f, 0f), new Vector3(0.9f, 1.0f, 0.9f), body);
        MakeFace(bodyGo.transform, eye, cheek, faceScale: 1f, forwardZ: 0.42f);
    }

    static void BuildExplorer(Transform root, Color body, Color helm, Color eye, Color cheek)
    {
        Prim(root, "Visual_Body", PrimitiveType.Capsule,
            new Vector3(0f, 0.55f, 0f), new Vector3(0.5f, 0.55f, 0.5f), body);

        var head = Prim(root, "Visual_Head", PrimitiveType.Sphere,
            new Vector3(0f, 1.25f, 0f), Vector3.one * 0.5f, body);
        MakeFace(head.transform, eye, cheek, faceScale: 0.5f, forwardZ: 0.26f);

        // 角つきヘルメット風
        Prim(root, "Visual_Helm", PrimitiveType.Sphere,
            new Vector3(0f, 1.45f, 0f), new Vector3(0.7f, 0.35f, 0.7f),
            new Color(0.75f, 0.75f, 0.82f), emission: helm * 0.15f);
        Prim(root, "Visual_HornL", PrimitiveType.Capsule,
            new Vector3(-0.28f, 1.75f, 0f), new Vector3(0.08f, 0.2f, 0.08f),
            new Color(0.9f, 0.9f, 0.95f));
        Prim(root, "Visual_HornR", PrimitiveType.Capsule,
            new Vector3(0.28f, 1.75f, 0f), new Vector3(0.08f, 0.2f, 0.08f),
            new Color(0.9f, 0.9f, 0.95f));
    }

    static void MakeFace(Transform head, Color eye, Color cheek, float faceScale, float forwardZ)
    {
        float s = faceScale;
        // 目
        Prim(head, "EyeL", PrimitiveType.Sphere,
            new Vector3(-0.18f * s / 0.55f, 0.08f, forwardZ),
            Vector3.one * (0.11f * s / 0.55f), eye);
        Prim(head, "EyeR", PrimitiveType.Sphere,
            new Vector3(0.18f * s / 0.55f, 0.08f, forwardZ),
            Vector3.one * (0.11f * s / 0.55f), eye);

        // 瞳のハイライト
        Prim(head, "ShineL", PrimitiveType.Sphere,
            new Vector3(-0.15f * s / 0.55f, 0.12f, forwardZ + 0.04f),
            Vector3.one * (0.04f * s / 0.55f), Color.white, emission: Color.white);
        Prim(head, "ShineR", PrimitiveType.Sphere,
            new Vector3(0.21f * s / 0.55f, 0.12f, forwardZ + 0.04f),
            Vector3.one * (0.04f * s / 0.55f), Color.white, emission: Color.white);

        // ほっぺ
        Prim(head, "CheekL", PrimitiveType.Sphere,
            new Vector3(-0.26f * s / 0.55f, -0.06f, forwardZ - 0.02f),
            Vector3.one * (0.09f * s / 0.55f), cheek, emission: cheek * 0.4f);
        Prim(head, "CheekR", PrimitiveType.Sphere,
            new Vector3(0.26f * s / 0.55f, -0.06f, forwardZ - 0.02f),
            Vector3.one * (0.09f * s / 0.55f), cheek, emission: cheek * 0.4f);

        // 口（小さめの横長）
        Prim(head, "Mouth", PrimitiveType.Sphere,
            new Vector3(0f, -0.12f, forwardZ + 0.01f),
            new Vector3(0.14f, 0.05f, 0.06f) * (s / 0.55f),
            new Color(0.45f, 0.15f, 0.2f));
    }

    static GameObject Prim(Transform parent, string name, PrimitiveType type,
        Vector3 localPos, Vector3 localScale, Color color, Color? emission = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = localScale;

        var col = go.GetComponent<Collider>();
        if (col != null)
        {
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
        }

        var r = go.GetComponent<Renderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        if (emission.HasValue)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }
        r.material = mat;
        return go;
    }
}
