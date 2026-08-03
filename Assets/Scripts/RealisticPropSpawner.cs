using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Poly Haven (CC0・商用利用可) の実写PBRアセットで地面まわりの装飾を強化するスポナー。
/// キノコ自体は「音階=色」を表現するゲームプレイの核なので、あえてスタイル(発光・原色)を変えず、
/// 足元の切り株・苔むした岩・シダ・根っこ・倒木だけをリアル系モデルに置き換えて対比を作る。
/// モデル/テクスチャは Assets/Resources/PolyHaven 以下に配置し、Resources.Load でランタイム読込する
/// （他のシステムと同様、Editorでの手動プレハブ配置を必要としない）。
/// </summary>
public class RealisticPropSpawner : MonoBehaviour
{
    [System.Serializable]
    public class PropDef
    {
        [Tooltip("Assets/Resources/PolyHaven/<resourceId>/ 以下のフォルダ名")]
        public string resourceId;
        public int count = 40;
        public float minScale = 0.8f;
        public float maxScale = 1.4f;
        [Tooltip("小さく数の多い草・シダ・苔は影を落としてもほぼ見えず負荷だけかかるため無効化する")]
        public bool castShadows = true;
    }

    [Header("Props (Poly Haven CC0)")]
    public PropDef[] props = new PropDef[]
    {
        new PropDef { resourceId = "tree_stump_01",    count = 25, minScale = 0.8f, maxScale = 1.6f, castShadows = true },
        new PropDef { resourceId = "dead_tree_trunk",  count = 18, minScale = 0.8f, maxScale = 1.3f, castShadows = true },
        new PropDef { resourceId = "rock_moss_set_01", count = 45, minScale = 0.6f, maxScale = 1.8f, castShadows = true },
        new PropDef { resourceId = "root_cluster_01",  count = 30, minScale = 0.8f, maxScale = 1.4f, castShadows = true },
        new PropDef { resourceId = "fern_02",          count = 60, minScale = 0.7f, maxScale = 1.3f, castShadows = false },
        new PropDef { resourceId = "grass_medium_01",  count = 80, minScale = 0.8f, maxScale = 1.5f, castShadows = false },
        new PropDef { resourceId = "moss_01",          count = 35, minScale = 1.0f, maxScale = 2.2f, castShadows = false },
        // [もっとリアルな草] 単一種の繰り返しを減らすため、違う草・花を追加
        new PropDef { resourceId = "grass_bermuda_01", count = 70, minScale = 0.7f, maxScale = 1.4f, castShadows = false },
        new PropDef { resourceId = "dandelion_01",     count = 25, minScale = 0.8f, maxScale = 1.3f, castShadows = false },
    };

    [Header("Placement")]
    public float spawnRadius = 70f;
    public float innerClearRadius = 6f;

    private readonly Dictionary<string, GameObject> prefabCache = new Dictionary<string, GameObject>();
    private readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();

    void Start()
    {
        // MushroomForestSpawner の設定に合わせて散布範囲を揃える（OrbSpawnerと同じ考え方）
        var forestSpawner = FindObjectOfType<MushroomForestSpawner>();
        if (forestSpawner != null)
        {
            spawnRadius = forestSpawner.forestRadius;
            innerClearRadius = Mathf.Max(innerClearRadius, forestSpawner.innerClearRadius);
        }

        StartCoroutine(SpawnAllDelayed());
    }

    IEnumerator SpawnAllDelayed()
    {
        // MushroomForestSpawner が地面(EnsureGround)を用意してから配置する
        yield return new WaitForSeconds(1.0f);

        int total = 0;
        foreach (var def in props)
        {
            SpawnProp(def);
            total += def.count;
            yield return null; // 種類ごとに1フレーム空けて生成スパイクを避ける
        }
        Debug.Log($"[RealisticPropSpawner] Poly Haven製の環境オブジェクトを{total}個配置しました");
    }

    void SpawnProp(PropDef def)
    {
        if (string.IsNullOrEmpty(def.resourceId) || def.count <= 0) return;

        var prefab = LoadPrefab(def.resourceId);
        if (prefab == null)
        {
            Debug.LogWarning($"[RealisticPropSpawner] {def.resourceId} のモデルが見つかりません（Assets/Resources/PolyHaven/{def.resourceId} を確認）");
            return;
        }
        var mat = GetOrBuildMaterial(def.resourceId);

        for (int i = 0; i < def.count; i++)
        {
            Vector3 pos = RandomGroundPosition();
            var instance = Instantiate(prefab, pos, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            instance.name = def.resourceId;
            float scale = Random.Range(def.minScale, def.maxScale);
            instance.transform.localScale = Vector3.one * scale;
            ApplyMaterialAndStripColliders(instance, mat, def.castShadows);
        }
    }

    GameObject LoadPrefab(string id)
    {
        if (prefabCache.TryGetValue(id, out var cached)) return cached;
        var prefab = Resources.Load<GameObject>($"PolyHaven/{id}/{id}_1k");
        prefabCache[id] = prefab; // null もキャッシュして毎回警告を出さないようにする
        return prefab;
    }

    /// <summary>色/形の組み合わせごとにマテリアルを使い回す（MushroomForestSpawnerと同じ考え方）</summary>
    Material GetOrBuildMaterial(string id)
    {
        if (materialCache.TryGetValue(id, out var cached)) return cached;

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var diff = Resources.Load<Texture2D>($"PolyHaven/{id}/textures/{id}_diff_1k");
        var nor  = Resources.Load<Texture2D>($"PolyHaven/{id}/textures/{id}_nor_gl_1k");
        var ao   = Resources.Load<Texture2D>($"PolyHaven/{id}/textures/{id}_ao_1k");

        if (diff != null) mat.SetTexture("_BaseMap", diff);
        if (nor != null)
        {
            mat.SetTexture("_BumpMap", nor);
            mat.EnableKeyword("_NORMALMAP");
        }
        if (ao != null) mat.SetTexture("_OcclusionMap", ao);
        mat.SetFloat("_Smoothness", 0.22f); // 濡れたような不自然な光沢を避け、土・苔らしいマットな質感にする
        mat.enableInstancing = true; // 同じ種類が数十体並ぶため、GPUインスタンシングでドローコールを削減する

        materialCache[id] = mat;
        return mat;
    }

    void ApplyMaterialAndStripColliders(GameObject go, Material mat, bool castShadows)
    {
        var renderers = go.GetComponentsInChildren<Renderer>();
        foreach (var r in renderers)
        {
            r.sharedMaterial = mat;
            // 小さく数の多い草・シダ・苔は影の寄与がほぼ無いので、負荷軽減のため落とす
            r.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            // LightProbeを拾えるようにする（発光キノコの光がわずかに滲むように）
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.BlendProbes;
        }

        // [パフォーマンス/Android] spawnRadius=70m全域を常時フル描画するとモバイルで重いため、
        // LODGroupで遠距離を非表示にする。草・シダ・苔(castShadows=false)は近くでしか意味が薄いので早めに消す。
        var lodGroup = go.AddComponent<LODGroup>();
        float cullHeight = castShadows ? 0.02f : 0.05f;
        lodGroup.SetLODs(new[] { new LOD(cullHeight, renderers) });
        lodGroup.RecalculateBounds();

        // 装飾オブジェクトなので、FBXインポート時に付くコライダーはプレイヤーの通行を妨げないよう無効化
        foreach (var c in go.GetComponentsInChildren<Collider>())
            c.enabled = false;
    }

    Vector3 RandomGroundPosition()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        // [バグ修正] 半径を単純な線形乱数にすると、円の面積は半径に比例して増えるため
        // 中心付近に不自然に密集し外周がスカスカになる。面積が一様になるようsqrtで補正する。
        float r = Mathf.Sqrt(Random.Range(innerClearRadius * innerClearRadius, spawnRadius * spawnRadius));
        Vector3 origin = new Vector3(Mathf.Sin(angle) * r, 100f, Mathf.Cos(angle) * r);

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 200f))
            return hit.point;

        return new Vector3(origin.x, 0f, origin.z);
    }
}
