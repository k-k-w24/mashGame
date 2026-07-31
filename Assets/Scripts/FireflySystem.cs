using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// プロシージャル蛍システム
/// Asset Store なしでリアルな蛍を生成する
/// ForestAwakening のステージに応じて数が増える
/// </summary>
public class FireflySystem : MonoBehaviour
{
    public static FireflySystem Instance { get; private set; }

    [Header("Firefly Count")]
    public int maxFireflies = 60;
    public int initialCount = 20;

    [Header("Spawn Area")]
    public float spawnRadius   = 35f;
    public float minHeight     = 0.5f;
    public float maxHeight     = 4.0f;

    [Header("Movement")]
    public float wanderSpeed   = 0.6f;
    public float wanderRadius  = 3.0f;
    public float wanderInterval = 3.0f;

    [Header("Glow")]
    public float glowIntensity = 1.8f;
    public float pulseSpeed    = 2.0f;
    public float fireflyScale  = 0.08f;

    [Header("Colors")]
    public Color[] fireflyColors = {
        new Color(0.8f, 1.0f, 0.4f),   // 黄緑
        new Color(1.0f, 0.95f, 0.5f),  // 黄色
        new Color(0.5f, 1.0f, 0.8f),   // 水色
        new Color(0.9f, 0.7f, 1.0f),   // 薄紫
    };

    private List<GameObject> fireflies = new List<GameObject>();
    private int targetCount;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        targetCount = initialCount;
        StartCoroutine(SpawnLoop());
    }

    IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(1f);

        while (true)
        {
            // 不足分を補充
            while (fireflies.Count < targetCount)
            {
                SpawnFirefly();
                yield return new WaitForSeconds(0.1f);
            }

            // 余分を削除
            while (fireflies.Count > targetCount && fireflies.Count > 0)
            {
                var last = fireflies[fireflies.Count - 1];
                fireflies.RemoveAt(fireflies.Count - 1);
                if (last != null) StartCoroutine(FadeOutAndDestroy(last));
            }

            yield return new WaitForSeconds(0.5f);
        }
    }

    void SpawnFirefly()
    {
        // ランダム位置
        Vector2 rnd = Random.insideUnitCircle * spawnRadius;
        float y = Random.Range(minHeight, maxHeight);
        Vector3 pos = new Vector3(rnd.x, y, rnd.y);

        // 本体（極小球体）
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Firefly";
        go.transform.position   = pos;
        go.transform.localScale = Vector3.one * fireflyScale;
        go.transform.parent     = transform;

        // コライダー不要
        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        // 発光マテリアル
        Color c = fireflyColors[Random.Range(0, fireflyColors.Length)];
        var rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            var mat = new Material(
                Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * glowIntensity);
            mat.color = c;
            rend.material = mat;
        }

        // 点光源をアタッチ（小さい光の輪）
        var light = go.AddComponent<Light>();
        light.type      = LightType.Point;
        light.color     = c;
        light.intensity = 0.4f;
        light.range     = 1.2f;

        // 動きコンポーネント
        go.AddComponent<FireflyBehavior>().Init(
            wanderRadius, wanderSpeed, wanderInterval,
            pulseSpeed, glowIntensity, c);

        fireflies.Add(go);
    }

    IEnumerator FadeOutAndDestroy(GameObject go)
    {
        if (go == null) yield break;
        var rend = go.GetComponent<Renderer>();
        float t = 0f;
        while (t < 1f && go != null)
        {
            t += Time.deltaTime * 2f;
            if (rend != null)
            {
                Color c = rend.material.color;
                c.a = 1f - t;
                rend.material.color = c;
            }
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    /// <summary>ForestAwakening から呼ぶ — ステージに応じて数を増やす</summary>
    public void SetStage(int stage)
    {
        int[] counts = { 0, 20, 40, 60 };
        targetCount = stage < counts.Length ? counts[stage] : maxFireflies;
        Debug.Log($"[FireflySystem] Stage {stage} → 蛍 {targetCount} 匹");
    }
}

/// <summary>個々の蛍の動き — ふわふわ漂う + 点滅</summary>
public class FireflyBehavior : MonoBehaviour
{
    private Vector3 homePos;
    private Vector3 targetPos;
    private float wanderRadius;
    private float speed;
    private float wanderInterval;
    private float pulseSpeed;
    private float glowIntensity;
    private Color color;
    private float phaseOffset;
    private Renderer rend;
    private Light fireflyLight;
    private float wanderTimer;

    public void Init(float wr, float spd, float wi, float ps, float gi, Color c)
    {
        wanderRadius   = wr;
        speed          = spd;
        wanderInterval = wi;
        pulseSpeed     = ps;
        glowIntensity  = gi;
        color          = c;
        phaseOffset    = Random.Range(0f, Mathf.PI * 2f);
    }

    void Start()
    {
        homePos      = transform.position;
        targetPos    = RandomTarget();
        rend         = GetComponent<Renderer>();
        fireflyLight = GetComponent<Light>();
        wanderTimer  = Random.Range(0f, wanderInterval);
    }

    void Update()
    {
        // 目標点に向かってゆっくり移動
        transform.position = Vector3.MoveTowards(
            transform.position, targetPos, speed * Time.deltaTime);

        // 目標に近づいたら新しい目標
        wanderTimer += Time.deltaTime;
        if (wanderTimer >= wanderInterval ||
            Vector3.Distance(transform.position, targetPos) < 0.1f)
        {
            wanderTimer = 0f;
            targetPos   = RandomTarget();
        }

        // 点滅（パルス）
        float pulse = (Mathf.Sin(Time.time * pulseSpeed + phaseOffset) + 1f) * 0.5f;
        float intensity = glowIntensity * Mathf.Lerp(0.3f, 1.0f, pulse);

        if (rend != null)
            rend.material.SetColor("_EmissionColor", color * intensity);

        if (fireflyLight != null)
            fireflyLight.intensity = Mathf.Lerp(0.05f, 0.5f, pulse);
    }

    Vector3 RandomTarget()
    {
        Vector2 rnd = Random.insideUnitCircle * wanderRadius;
        return homePos + new Vector3(rnd.x, Random.Range(-0.5f, 0.5f), rnd.y);
    }
}
