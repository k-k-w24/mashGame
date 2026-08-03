using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// かわいい森の敵。プレイヤーには危害を与えない（接触してもミス判定にならない）。
/// 倒し方は2通り：
///  - 頭を踏む（ジャンプ = Space/Cキー）→ StompZoneトリガーで検知
///  - Xキーで攻撃（射程内なら手動発動。MushroomNote.TryManualActivateと同じ設計）
/// 倒すとポフッと消えてEPが少しもらえる。PlayerFaceBuilder.csと同じ「プリミティブ組み立て」方式。
/// </summary>
public class CuteForestEnemy : MonoBehaviour
{
    private static readonly List<CuteForestEnemy> active = new List<CuteForestEnemy>();
    public static IReadOnlyList<CuteForestEnemy> ActiveEnemies => active;

    [Header("Look")]
    public Color bodyColor = new Color(0.55f, 0.85f, 0.45f); // 森らしい若草色
    public Color eyeColor = new Color(0.1f, 0.08f, 0.1f);
    public Color cheekColor = new Color(1f, 0.6f, 0.6f);

    [Header("Wander")]
    public float wanderRadius = 3.5f;
    public float hopInterval = 1.8f;
    public float hopDuration = 0.5f;
    public float hopHeight = 0.35f;

    [Header("Combat")]
    [Tooltip("Xキー攻撃が届く距離")]
    public float attackRange = 3.5f;
    public int epReward = 15;

    private Vector3 homePosition;
    private Transform bodyRoot;
    private bool isDefeated;
    private AudioSource audioSource;
    private AudioClip popSound;

    void OnEnable()  { active.Add(this); }
    void OnDisable() { active.Remove(this); }

    void Start()
    {
        homePosition = transform.position;
        BuildBody();
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0.9f;
        audioSource.volume = 0.6f;
        popSound = GeneratePopSound();

        StartCoroutine(WanderLoop());
    }

    void BuildBody()
    {
        bodyRoot = new GameObject("Body").transform;
        bodyRoot.SetParent(transform, false);
        bodyRoot.localPosition = new Vector3(0f, 0.4f, 0f);

        var body = Prim(bodyRoot, "Blob", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.7f, 0.62f, 0.7f), bodyColor);

        // 目（大きめでかわいく）
        Prim(body.transform, "EyeL", PrimitiveType.Sphere, new Vector3(-0.28f, 0.15f, 0.55f), Vector3.one * 0.22f, Color.white);
        Prim(body.transform, "EyeR", PrimitiveType.Sphere, new Vector3(0.28f, 0.15f, 0.55f), Vector3.one * 0.22f, Color.white);
        Prim(body.transform, "PupilL", PrimitiveType.Sphere, new Vector3(-0.28f, 0.15f, 0.68f), Vector3.one * 0.11f, eyeColor);
        Prim(body.transform, "PupilR", PrimitiveType.Sphere, new Vector3(0.28f, 0.15f, 0.68f), Vector3.one * 0.11f, eyeColor);

        // ほっぺ
        Prim(body.transform, "CheekL", PrimitiveType.Sphere, new Vector3(-0.42f, -0.05f, 0.45f), Vector3.one * 0.14f, cheekColor, cheekColor * 0.3f);
        Prim(body.transform, "CheekR", PrimitiveType.Sphere, new Vector3(0.42f, -0.05f, 0.45f), Vector3.one * 0.14f, cheekColor, cheekColor * 0.3f);

        // 小さなツノ（森の生き物らしさ）
        Prim(body.transform, "HornL", PrimitiveType.Capsule, new Vector3(-0.2f, 0.55f, 0f), new Vector3(0.06f, 0.12f, 0.06f), bodyColor * 0.8f);
        Prim(body.transform, "HornR", PrimitiveType.Capsule, new Vector3(0.2f, 0.55f, 0f), new Vector3(0.06f, 0.12f, 0.06f), bodyColor * 0.8f);

        // 頭上に踏みつけ判定（プレイヤーがこの高さより上から入ってきたら「踏まれた」とみなす）
        var stompZoneObj = new GameObject("StompZone");
        stompZoneObj.transform.SetParent(transform, false);
        stompZoneObj.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        var stompCollider = stompZoneObj.AddComponent<SphereCollider>();
        stompCollider.isTrigger = true;
        stompCollider.radius = 0.45f;
        stompZoneObj.AddComponent<EnemyStompZone>().owner = this;
    }

    IEnumerator WanderLoop()
    {
        while (!isDefeated)
        {
            yield return new WaitForSeconds(hopInterval + Random.Range(-0.3f, 0.3f));
            if (isDefeated) yield break;

            Vector2 offset = Random.insideUnitCircle * wanderRadius;
            Vector3 target = homePosition + new Vector3(offset.x, 0f, offset.y);
            yield return HopTo(target);
        }
    }

    IEnumerator HopTo(Vector3 target)
    {
        Vector3 start = transform.position;
        if ((target - start).sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.LookRotation(target - start);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / hopDuration;
            float y = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * hopHeight;
            transform.position = Vector3.Lerp(start, target, Mathf.Clamp01(t)) + Vector3.up * y;
            yield return null;
        }
        transform.position = target;
    }

    /// <summary>Xキー(「攻撃」)による手動発動。PlayerController.csから呼ばれる。</summary>
    public bool TryManualActivate(Vector3 fromPosition)
    {
        if (isDefeated) return false;
        if (Vector3.Distance(transform.position, fromPosition) > attackRange) return false;

        Defeat();
        return true;
    }

    /// <summary>頭を踏まれたときにEnemyStompZoneから呼ばれる</summary>
    public void OnStomped()
    {
        if (isDefeated) return;
        Defeat();
    }

    void Defeat()
    {
        if (isDefeated) return;
        isDefeated = true;

        if (audioSource != null && popSound != null) audioSource.PlayOneShot(popSound);
        PointSystem.Instance?.AddEP(epReward, "Enemy");

        StartCoroutine(DefeatEffect());
    }

    IEnumerator DefeatEffect()
    {
        // ぷくっと一瞬膨らんでから縮んで消える、かわいい「ポフッ」演出
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.3f;
            float bulge = 1f + Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.3f; // 序盤〜中盤で膨らむ
            float shrink = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t));
            transform.localScale = Vector3.one * bulge * shrink;
            yield return null;
        }
        Destroy(gameObject);
    }

    AudioClip GeneratePopSound()
    {
        int sr = 22050;
        int n = Mathf.RoundToInt(sr * 0.25f);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float freq = Mathf.Lerp(700f, 1400f, t / 0.25f); // 上ずる「ポフッ」
            float env = 1f - t / 0.25f;
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.5f;
        }
        var clip = AudioClip.Create("EnemyPop", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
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
        if (col != null) Destroy(col);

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

/// <summary>
/// 敵の頭上トリガー。プレイヤーがここに入ってきたら「踏まれた」とみなして敵を倒す。
/// 通常の体（本体）には当たり判定を付けていないため、横からぶつかっても何も起きない
/// （ユーザー確認: 接触デメリットは今回なし＝完全に無害な存在）。
/// </summary>
internal class EnemyStompZone : MonoBehaviour
{
    public CuteForestEnemy owner;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        owner?.OnStomped();
    }
}
