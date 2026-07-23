using UnityEngine;

/// <summary>
/// 草むらスポウナー
/// 空のGameObjectにアタッチして Inspector の [Spawn Grass] を右クリック → 実行
/// </summary>
public class GrassSpawner : MonoBehaviour
{
    [Header("Grass Settings")]
    public int grassCount = 2000;
    public float forestRadius = 70f;
    public float innerClearRadius = 2.5f;

    [Header("Blade Size")]
    public float minWidth  = 0.04f;
    public float maxWidth  = 0.10f;
    public float minHeight = 0.18f;
    public float maxHeight = 0.50f;

    [Header("Sway")]
    public float swaySpeed     = 1.2f;
    public float swayAmplitude = 4.0f; // degrees

    // 草の色パレット（緑系）
    private static readonly Color[] GrassPalette = {
        new Color(0.10f, 0.50f, 0.05f),  // 深緑
        new Color(0.20f, 0.65f, 0.08f),  // 緑
        new Color(0.35f, 0.75f, 0.10f),  // 明緑
        new Color(0.50f, 0.80f, 0.15f),  // 黄緑
        new Color(0.15f, 0.55f, 0.20f),  // 青緑
        new Color(0.60f, 0.85f, 0.20f),  // ライム
        new Color(0.08f, 0.40f, 0.12f),  // 暗緑
        new Color(0.45f, 0.70f, 0.05f),  // オリーブ
    };

    [ContextMenu("Spawn Grass")]
    public void SpawnGrass()
    {
        // 既存の草を削除
        var old = FindObjectsOfType<GrassBlade>();
        foreach (var o in old) DestroyImmediate(o.gameObject);

        for (int i = 0; i < grassCount; i++)
        {
            Vector3 pos = RandomPos();
            SpawnBlade(pos);
        }

        Debug.Log($"[GrassSpawner] 草むら {grassCount} 本を配置しました！");
    }

    [ContextMenu("Clear Grass")]
    public void ClearGrass()
    {
        var all = FindObjectsOfType<GrassBlade>();
        foreach (var o in all) DestroyImmediate(o.gameObject);
        Debug.Log("[GrassSpawner] 草むらを削除しました");
    }

    void SpawnBlade(Vector3 pos)
    {
        Color color = GrassPalette[Random.Range(0, GrassPalette.Length)];
        float w = Random.Range(minWidth, maxWidth);
        float h = Random.Range(minHeight, maxHeight);
        float tilt = Random.Range(-18f, 18f);

        var root = new GameObject("GrassBlade");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(tilt, Random.Range(0f, 360f), 0f);

        // Quad = 1x1 平面、両面表示のためにMeshの両面レンダリングが必要
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Blade";
        quad.transform.SetParent(root.transform);
        quad.transform.localPosition = new Vector3(0f, h * 0.5f, 0f);
        quad.transform.localScale = new Vector3(w, h, 1f);
        DestroyImmediate(quad.GetComponent<Collider>());

        // 両面マテリアル
        var r = quad.GetComponent<Renderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = color;
        // 微弱なエミッション（夜光り感）
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", color * 0.08f);
        // 裏面も表示（Cull Off相当 - URPではDouble Sided GI）
        mat.SetFloat("_Cull", 0f); // 0 = Off (両面)
        r.material = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        // 揺れコンポーネント
        var blade = root.AddComponent<GrassBlade>();
        blade.swaySpeed     = swaySpeed + Random.Range(-0.4f, 0.4f);
        blade.swayAmplitude = swayAmplitude + Random.Range(-1f, 1f);
        blade.phaseOffset   = Random.Range(0f, Mathf.PI * 2f);
    }

    Vector3 RandomPos()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float r = Random.Range(innerClearRadius, forestRadius);
        r = Mathf.Pow(r / forestRadius, 0.5f) * forestRadius;
        return new Vector3(Mathf.Sin(angle) * r, 0f, Mathf.Cos(angle) * r);
    }
}
