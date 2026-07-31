using UnityEngine;

/// <summary>
/// [environment-artist] 水たまり反射 — DESIGN_PROPOSAL.md セクションB「環境系」
/// 森の中に浅い水たまりをプロシージャルに配置し、高smoothness/metallicの
/// URP/Litマテリアルでそれっぽい環境反射を表現する（Planar Reflection等の
/// 重い仕組みは使わず、スカイボックス/アンビエントの反射のみで軽量に済ませる）。
/// MushroomForestSpawner / GrassSpawner と同様のプロシージャル配置パターン。
/// </summary>
[ExecuteAlways]
public class PuddleReflection : MonoBehaviour
{
    [Header("Placement")]
    public int   puddleCount = 8;
    public float spawnRadius = 35f;
    public float minRadius   = 5f;
    public Vector2 sizeRange = new Vector2(1.2f, 3.0f);

    [Header("Look")]
    [Range(0f, 1f)] public float smoothness = 0.95f;
    [Range(0f, 1f)] public float metallic   = 0.8f;
    public Color waterTint = new Color(0.10f, 0.16f, 0.20f, 0.75f);

    [Header("ForestAwakening連携（任意）")]
    [Tooltip("ステージが進むほど水たまりが澄んでくる（濁り→クリア）")]
    public bool linkToForestAwakening = true;

    private Material puddleMaterial;

    void Start()
    {
        if (Application.isPlaying) SpawnPuddles();
    }

    [ContextMenu("Spawn Puddles")]
    public void SpawnPuddles()
    {
        if (FindObjectOfType<PuddleReflection>() != this) return;
        if (transform.childCount > 0) return; // 既に配置済みなら二重生成しない

        BuildSharedMaterial();

        for (int i = 0; i < puddleCount; i++)
        {
            float angle  = Random.Range(0f, 360f);
            float radius = Random.Range(minRadius, spawnRadius);
            Vector3 spawnPos = new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad) * radius,
                80f,
                Mathf.Sin(angle * Mathf.Deg2Rad) * radius);

            BuildPuddle(i, spawnPos);
        }

        Debug.Log($"[PuddleReflection] 水たまりを{puddleCount}個配置しました");
    }

    void BuildSharedMaterial()
    {
        puddleMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        puddleMaterial.color = waterTint;
        puddleMaterial.SetFloat("_Smoothness", smoothness);
        puddleMaterial.SetFloat("_Metallic", metallic);

        // 半透明にして下の地面がうっすら透けるように（URP/Lit を Transparent サーフェスに切り替え）
        puddleMaterial.SetFloat("_Surface", 1f); // 0=Opaque, 1=Transparent
        puddleMaterial.SetFloat("_Blend", 0f);   // 0=Alpha
        puddleMaterial.SetOverrideTag("RenderType", "Transparent");
        puddleMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        puddleMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        puddleMaterial.SetInt("_ZWrite", 0);
        puddleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        puddleMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        puddleMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        // 万一シェーダーバリアントの都合で透過が反映されない場合は、Editor上で
        // マテリアルの Surface Type を手動で Transparent に切り替えて確認する（QA_CHECKLIST参照）
    }

    void BuildPuddle(int index, Vector3 spawnPos)
    {
        var puddle = GameObject.CreatePrimitive(PrimitiveType.Quad);
        puddle.name = $"Puddle_{index}";
        puddle.transform.SetParent(transform);

        // 地面探し（PlayerController.SnapToGround / StoneTabletSpawnerと同じ手法）
        Vector3 groundPoint;
        if (Physics.Raycast(spawnPos, Vector3.down, out RaycastHit hit, 200f))
            groundPoint = hit.point;
        else
            groundPoint = new Vector3(spawnPos.x, 0f, spawnPos.z);

        // Z-fighting防止にごくわずか浮かせる
        puddle.transform.position = groundPoint + Vector3.up * 0.02f;
        puddle.transform.rotation = Quaternion.Euler(90f, Random.Range(0f, 360f), 0f);

        float size = Random.Range(sizeRange.x, sizeRange.y);
        puddle.transform.localScale = new Vector3(size, size * Random.Range(0.6f, 1f), 1f);

        var collider = puddle.GetComponent<Collider>();
        if (collider != null) DestroyImmediate(collider); // プレイヤーが引っかからないように

        puddle.GetComponent<Renderer>().sharedMaterial = puddleMaterial;
    }

    /// <summary>ForestAwakeningからステージ進行時に呼ばれ、水たまりの透明度/色を変える</summary>
    public void SetClarity(float clarity01)
    {
        if (puddleMaterial == null) return;
        Color c = waterTint;
        c.a = Mathf.Lerp(waterTint.a, 0.35f, clarity01); // 澄むほど透明に
        puddleMaterial.color = c;
    }
}
