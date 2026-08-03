using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// キノコの森スポウナー（野心モード）
/// 空のGameObjectにアタッチして Inspector の [Spawn Mushroom Forest] を右クリック → 実行
/// [🎯 PdM / 🧭 UX / 💻 FE 合意] 数＋巨大ランドマーク＋フェアリーリングで圧倒する
/// </summary>
public class MushroomForestSpawner : MonoBehaviour
{
    [Header("Forest Settings — 野心スケール")]
    public int smallCount   = 1200; // 小キノコ（群生）
    public int mediumCount  = 600;  // 中キノコ
    public int largeCount   = 250;  // 大キノコ（目立つ）
    public int clusterCount = 120;  // 和音クラスター（群生）の数
    public int giantCount   = 10;   // [🎨 UI] 巨大ランドマーク（遠景シルエット）
    public int fairyRingCount = 14; // [🧭 UX] フェアリーリング（円環群生）
    public float forestRadius = 70f;
    public float innerClearRadius = 5f; // お題キノコとの衝突を避けるため広め
    public bool autoScaleGround = true;

    [Header("Giant Landmark")]
    public float giantMinScale = 4.0f;
    public float giantMaxScale = 8.0f;

    [Header("Fairy Ring")]
    public float fairyRingMinRadius = 2.5f;
    public float fairyRingMaxRadius = 5.5f;
    public int fairyRingMinMushrooms = 10;
    public int fairyRingMaxMushrooms = 18;

    [Header("Glow / Light Budget")]
    public float glowBaseIntensity = 1.0f;
    public float glowPulseSpeed    = 1.8f;
    [Range(0f, 1f)]
    // [パフォーマンス] 0.35だと大キノコ250体中の約90体＋巨大10体で同時点灯ライトが100個規模になり
    // 実機でのスタッター要因になりうるため、間引いてエミッションのみで光る個体を増やした
    public float largeLightChance = 0.15f; // 大キノコにライトを付ける確率（巨大は常時、中以下は無し）
    public float giantLightIntensity = 4.5f;
    public float giantLightRangeMul  = 5.0f;

    // 16色パレット
    private static readonly Color[] Palette = {
        new Color(1f, 0.10f, 0.20f),  // 赤
        new Color(1f, 0.42f, 0.00f),  // オレンジ
        new Color(1f, 0.90f, 0.00f),  // 黄
        new Color(0.45f, 1f, 0.00f),  // 黄緑
        new Color(0.00f, 1f, 0.40f),  // 緑
        new Color(0.00f, 0.95f, 1f),  // 水色
        new Color(0.10f, 0.30f, 1f),  // 青
        new Color(0.60f, 0.00f, 1f),  // 紫
        new Color(1f, 0.00f, 0.80f),  // ピンク
        new Color(1f, 1f, 1f),        // 白
        new Color(0.00f, 1f, 0.90f),  // シアン
        new Color(1f, 0.70f, 0.00f),  // 金
        new Color(0.80f, 1f, 0.30f),  // 黄緑2
        new Color(1f, 0.40f, 0.60f),  // サーモン
        new Color(0.50f, 0.80f, 1f),  // 空色
        new Color(1f, 0.95f, 0.50f),  // クリーム
    };

    private enum CapShape { Dome, Wide, Bell, Pointy, Wavy }

    [ContextMenu("Spawn Mushroom Forest")]
    public void SpawnForest()
    {
        var old = FindObjectsOfType<DecoMushroomAnim>();
        foreach (var o in old) DestroyImmediate(o.gameObject);

        if (autoScaleGround) EnsureGround();

        // 小（ライト無し）
        for (int i = 0; i < smallCount; i++)
            SpawnDeco(RandomPos(0.55f), Random.Range(0.22f, 0.55f));

        // 中（ライト無し：エミッションのみ）
        for (int i = 0; i < mediumCount; i++)
            SpawnDeco(RandomPos(0.6f), Random.Range(0.60f, 1.10f));

        // 大（間引きライト）
        for (int i = 0; i < largeCount; i++)
            SpawnDeco(RandomPos(0.65f), Random.Range(1.20f, 2.40f));

        // 和音クラスター
        int clusterMushrooms = 0;
        for (int c = 0; c < clusterCount; c++)
        {
            Vector3 center     = RandomPos(0.7f);
            Color clusterColor = RandomColor();
            float rootFreq     = PentatonicRoots[Random.Range(0, PentatonicRoots.Length)];
            int n = Random.Range(5, 11);
            clusterMushrooms += n;
            for (int i = 0; i < n; i++)
            {
                float ratio = ChordRatios[i % ChordRatios.Length];
                float freq  = rootFreq * ratio;
                Vector3 offset = new Vector3(
                    Random.Range(-1.4f, 1.4f), 0f,
                    Random.Range(-1.4f, 1.4f));
                SpawnDeco(center + offset, Random.Range(0.16f, 0.48f), clusterColor, freq);
            }
        }

        // [🧭 UX] フェアリーリング — 円環で和音が鳴る
        int ringMushrooms = SpawnFairyRings();

        // [🎨 UI] 巨大ランドマーク — 遠景の灯台
        for (int i = 0; i < giantCount; i++)
        {
            float scale = Random.Range(giantMinScale, giantMaxScale);
            Color c = RandomColor();
            float freq = PentatonicRoots[Random.Range(0, PentatonicRoots.Length)] * 0.5f; // 低音
            SpawnDeco(RandomPos(0.75f), scale, c, freq, forceWideCap: true);
        }

        int total = smallCount + mediumCount + largeCount + clusterMushrooms + ringMushrooms + giantCount;
        Debug.Log(
            $"[MushroomForest] 野心モード完了！ 合計 {total} 本 " +
            $"（小{smallCount} 中{mediumCount} 大{largeCount} クラスター{clusterCount}群={clusterMushrooms} " +
            $"リング{fairyRingCount}環={ringMushrooms} 巨大{giantCount}）半径={forestRadius}");
    }

    /// <summary>[🧭 UX] 円環状の群生。中心は空けて「輪の中に入れる」感じ</summary>
    int SpawnFairyRings()
    {
        int spawned = 0;
        for (int r = 0; r < fairyRingCount; r++)
        {
            Vector3 center = RandomPos(0.72f);
            float ringR = Random.Range(fairyRingMinRadius, fairyRingMaxRadius);
            int n = Random.Range(fairyRingMinMushrooms, fairyRingMaxMushrooms + 1);
            Color ringColor = RandomColor();
            float rootFreq = PentatonicRoots[Random.Range(0, PentatonicRoots.Length)];

            for (int i = 0; i < n; i++)
            {
                float angle = (float)i / n * Mathf.PI * 2f;
                // わずかに半径を揺らして自然な輪に
                float jitter = Random.Range(-0.15f, 0.15f);
                Vector3 pos = center + new Vector3(
                    Mathf.Sin(angle) * (ringR + jitter),
                    0f,
                    Mathf.Cos(angle) * (ringR + jitter));
                float ratio = ChordRatios[i % ChordRatios.Length];
                SpawnDeco(pos, Random.Range(0.28f, 0.65f), ringColor, rootFreq * ratio);
                spawned++;
            }
        }
        return spawned;
    }

    void Awake()
    {
        // Play開始時にも地面を保証（スポーンし直さなくても落下しない）
        if (autoScaleGround) EnsureGround();
    }

    /// <summary>
    /// 地面が無い／薄い MeshCollider で突き抜ける問題を防ぐ。
    /// Plane の見た目は残し、衝突は厚い BoxCollider に切り替える。
    /// </summary>
    [ContextMenu("Ensure Ground")]
    public void EnsureGround()
    {
        var ground = GameObject.Find("Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            Debug.Log("[MushroomForest] Ground が無かったので新規作成しました");
        }

        // [バグ修正] FootstepSystem.terrainSoundsが"Ground"タグを参照しているが、
        // このタグが実在せず地面にも付いていなかったため、足音が常にUntagged(デフォルト)扱いになっていた
        if (ground.CompareTag("Untagged")) ground.tag = "Ground";

        ground.SetActive(true);
        ground.transform.position = Vector3.zero;
        ground.transform.rotation = Quaternion.identity;

        // Plane は scale 1 で 10x10（半辺 5）。森＋余白を覆う
        float needed = Mathf.Max(5f, (forestRadius + 15f) / 5f);
        var s = ground.transform.localScale;
        if (s.x < needed || s.z < needed)
            ground.transform.localScale = new Vector3(needed, 1f, needed);

        ApplyGroundMaterial(ground, ground.transform.localScale.x);

        // 薄い MeshCollider は CharacterController が突き抜けやすい → BoxCollider に置換
        var meshCol = ground.GetComponent<MeshCollider>();
        if (meshCol != null)
        {
            if (Application.isPlaying) Destroy(meshCol);
            else DestroyImmediate(meshCol);
        }

        var box = ground.GetComponent<BoxCollider>();
        if (box == null) box = ground.AddComponent<BoxCollider>();
        // Plane ローカルはだいたい XZ 10x10、厚みを付けて足元を安定させる
        box.center = new Vector3(0f, -0.05f, 0f);
        box.size   = new Vector3(10f, 0.1f, 10f);
        box.enabled = true;

        Debug.Log($"[MushroomForest] Ground を保証しました（scale={ground.transform.localScale.x:F1}, BoxCollider）");
    }

    private Material groundMaterialCache;

    /// <summary>地面を単色PlaneからPoly Haven(CC0)の実写テクスチャに置き換える。
    /// scaleXに応じてタイル数を調整し、1タイルがおよそ4m四方になるようにする。</summary>
    void ApplyGroundMaterial(GameObject ground, float scaleX)
    {
        var renderer = ground.GetComponent<Renderer>();
        if (renderer == null) return;

        if (groundMaterialCache == null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var diff = Resources.Load<Texture2D>("PolyHaven/forest_floor/forest_floor_diff_1k");
            var nor  = Resources.Load<Texture2D>("PolyHaven/forest_floor/forest_floor_nor_gl_1k");
            var ao   = Resources.Load<Texture2D>("PolyHaven/forest_floor/forest_floor_ao_1k");

            if (diff != null) mat.SetTexture("_BaseMap", diff);
            else mat.color = new Color(0.08f, 0.22f, 0.08f); // テクスチャ未導入時のフォールバック

            if (nor != null)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ao != null) mat.SetTexture("_OcclusionMap", ao);
            mat.SetFloat("_Smoothness", 0.15f);
            mat.enableInstancing = true;

            groundMaterialCache = mat;
        }

        // Plane(既定10x10)をタイル張りする。1タイルがおよそ4m四方になるよう枚数を調整
        float worldSize = scaleX * 10f;
        float tiles = Mathf.Max(1f, worldSize / 4f);
        var tileScale = new Vector2(tiles, tiles);
        groundMaterialCache.SetTextureScale("_BaseMap", tileScale);
        groundMaterialCache.SetTextureScale("_BumpMap", tileScale);
        groundMaterialCache.SetTextureScale("_OcclusionMap", tileScale);

        renderer.sharedMaterial = groundMaterialCache;
    }

    [ContextMenu("Clear Deco Mushrooms")]
    public void ClearDeco()
    {
        var all = FindObjectsOfType<DecoMushroomAnim>();
        foreach (var o in all) DestroyImmediate(o.gameObject);
        Debug.Log("[MushroomForest] 装飾キノコを削除しました");
    }

    /// <param name="outerBias">小さいほど外縁寄り（0.5〜0.8推奨）</param>
    Vector3 RandomPos(float outerBias = 0.6f)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float r = Random.Range(innerClearRadius, forestRadius);
        r = Mathf.Pow(r / forestRadius, outerBias) * forestRadius;
        return new Vector3(Mathf.Sin(angle) * r, 0f, Mathf.Cos(angle) * r);
    }

    private static readonly float[] PentatonicRoots = {
        130.81f, 146.83f, 164.81f, 196.00f, 220.00f,
        261.63f, 293.66f, 329.63f, 392.00f, 440.00f,
        523.25f
    };

    private static readonly float[] ChordRatios = {
        1.00f, 1.25f, 1.50f, 1.75f, 2.00f, 1.125f, 0.75f,
    };

    Color RandomColor() => Palette[Random.Range(0, Palette.Length)];

    void SpawnDeco(Vector3 pos, float scale, Color? fixedColor = null, float frequency = 0f, bool forceWideCap = false)
    {
        Color color = fixedColor ?? RandomColor();
        CapShape shape = forceWideCap
            ? CapShape.Wide
            : (CapShape)Random.Range(0, System.Enum.GetValues(typeof(CapShape)).Length);
        int spotCount = scale >= giantMinScale ? Random.Range(4, 9) : Random.Range(0, 5);
        bool hasRing = scale >= giantMinScale || Random.value > 0.55f;

        var root = new GameObject(scale >= giantMinScale ? "GiantMushroom" : "DecoMushroom");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        // ── 茎 ──
        var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stem.name = "Stem";
        stem.transform.SetParent(root.transform);
        stem.transform.localPosition = new Vector3(0f, 0.5f * scale, 0f);
        float stemW = scale >= giantMinScale
            ? Random.Range(0.22f, 0.32f)
            : Random.Range(0.15f, 0.28f);
        stem.transform.localScale = new Vector3(stemW * scale, 0.5f * scale, stemW * scale);
        DestroyImmediate(stem.GetComponent<Collider>());
        ApplyMat(stem, Color.Lerp(Color.white, color, 0.15f), color * 0.15f);

        // ── 傘 ──
        var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cap.name = "Cap";
        cap.transform.SetParent(root.transform);
        DestroyImmediate(cap.GetComponent<Collider>());

        float capY = 1.0f * scale;
        float capW, capH;
        switch (shape)
        {
            case CapShape.Wide:   capW = 1.25f; capH = 0.32f; capY = 0.85f * scale; break;
            case CapShape.Bell:   capW = 0.55f;  capH = 0.70f; capY = 1.10f * scale; break;
            case CapShape.Pointy: capW = 0.50f;  capH = 1.00f; capY = 1.15f * scale; break;
            case CapShape.Wavy:   capW = 0.90f;  capH = 0.38f; capY = 0.88f * scale; break;
            default:              capW = 0.72f;  capH = 0.45f; break;
        }
        cap.transform.localPosition = new Vector3(0f, capY, 0f);
        cap.transform.localScale    = new Vector3(capW * scale, capH * scale, capW * scale);
        float emitMul = scale >= giantMinScale ? glowBaseIntensity * 1.4f : glowBaseIntensity * 0.8f;
        ApplyMat(cap, color, color * emitMul);

        // ── 水玉 ──
        for (int s = 0; s < spotCount; s++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Spot_" + s;
            spot.transform.SetParent(root.transform);
            float sx = Random.Range(-capW * 0.5f, capW * 0.5f) * scale;
            float sz = Random.Range(-capW * 0.5f, capW * 0.5f) * scale;
            spot.transform.localPosition = new Vector3(sx, capY + capH * scale * 0.25f, sz);
            spot.transform.localScale = Vector3.one * Random.Range(0.04f, 0.12f) * scale;
            DestroyImmediate(spot.GetComponent<Collider>());
            ApplyMat(spot, Color.white, Color.white * 1.5f);
        }

        // ── ひだリング ──
        if (hasRing)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Ring";
            ring.transform.SetParent(root.transform);
            ring.transform.localPosition = new Vector3(0f, 0.75f * scale, 0f);
            ring.transform.localScale = new Vector3((capW + 0.15f) * scale, 0.02f * scale, (capW + 0.15f) * scale);
            DestroyImmediate(ring.GetComponent<Collider>());
            ApplyMat(ring, Color.Lerp(color, Color.white, 0.4f), color * 0.5f);
        }

        // ── ライト予算 [💻 FE / 🔬 QA]
        // 巨大: 常時・強め / 大: 確率 / 中以下: 無し（エミッションで光る）
        bool isGiant = scale >= giantMinScale;
        bool addLight = isGiant || (scale >= 1.2f && Random.value < largeLightChance);
        if (addLight)
        {
            var lightObj = new GameObject("GlowLight");
            lightObj.transform.SetParent(root.transform);
            lightObj.transform.localPosition = new Vector3(0f, capY, 0f);
            var pl = lightObj.AddComponent<Light>();
            pl.type  = LightType.Point;
            pl.color = color;
            if (isGiant)
            {
                pl.intensity = giantLightIntensity;
                pl.range     = scale * giantLightRangeMul;
            }
            else
            {
                pl.intensity = Mathf.Lerp(0.4f, 1.6f, (scale - 1.2f) / 1.2f);
                pl.range     = scale * 3.2f;
            }
        }

        var anim = root.AddComponent<DecoMushroomAnim>();
        if (frequency > 0f) anim.frequency = frequency;
        else anim.frequency = PentatonicRoots[Random.Range(0, PentatonicRoots.Length)];

        // 巨大ランドマークはForestCullingManagerの距離カリング対象から除外する（遠景の灯台として常時見せたい）
        anim.isGiant = isGiant;

        // 巨大はトリガーも広め
        if (isGiant) anim.triggerRadius = Mathf.Max(anim.triggerRadius, scale * 0.9f);

        // 風で自然に揺れるように（NeuroBurst リアリティUP施策・自動付与）
        var sway = root.AddComponent<MushroomWindSway>();
        sway.swayAmount = Mathf.Lerp(1.5f, 4f, Mathf.InverseLerp(0.2f, 2.4f, scale));
    }

    // [パフォーマンス] 森は数千パーツ規模のため、パーツごとに new Material() すると
    // GCとバッチング破壊の原因になる。色の組み合わせごとにマテリアルを使い回す。
    private readonly Dictionary<(Color, Color), Material> materialCache = new Dictionary<(Color, Color), Material>();

    Material GetOrCreateMaterial(Color col, Color emission)
    {
        var key = (col, emission);
        if (materialCache.TryGetValue(key, out var cached)) return cached;

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = col;
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", emission);
        materialCache[key] = mat;
        return mat;
    }

    void ApplyMat(GameObject go, Color col, Color emission)
    {
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = GetOrCreateMaterial(col, emission);
    }
}
