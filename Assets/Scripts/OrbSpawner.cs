using UnityEngine;
using System.Collections;

/// <summary>
/// 探索オーブをフィールド上にランダム配置するスポナー
/// MushroomForestSpawner の後に実行されることを想定 (Script Execution Order で調整)
/// </summary>
public class OrbSpawner : MonoBehaviour
{
    public static OrbSpawner Instance { get; private set; }

    [Header("Spawn Settings")]
    [Tooltip("同時に存在するオーブの最大数")]
    public int maxOrbs = 15;

    [Tooltip("スポーン範囲（半径）")]
    public float spawnRadius = 40f;

    [Tooltip("地面からの高さ")]
    public float orbHeight = 1.5f;

    [Tooltip("新しいオーブが補充されるまでの間隔（秒）")]
    public float respawnInterval = 8f;

    [Header("Orb Appearance")]
    public Color[] orbColors = {
        new Color(1f,   0.9f, 0.3f),  // gold
        new Color(0.4f, 0.9f, 1f),    // cyan
        new Color(1f,   0.4f, 0.9f),  // pink
        new Color(0.6f, 1f,   0.4f),  // lime
    };

    [Tooltip("オーブのプレハブ（省略時はランタイム生成）")]
    public GameObject orbPrefab;

    private int currentOrbCount = 0;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }
    }

    void Start()
    {
        StartCoroutine(InitialSpawn());
        StartCoroutine(RespawnLoop());
    }

    IEnumerator InitialSpawn()
    {
        // MushroomForestSpawner が地面を作るまで少し待つ
        yield return new WaitForSeconds(1.5f);

        // 森の半径よりオーブの散布半径が狭いと外周の豪華なエリアに何も湧かないため合わせる
        var forestSpawner = FindObjectOfType<MushroomForestSpawner>();
        if (forestSpawner != null)
            spawnRadius = Mathf.Max(spawnRadius, forestSpawner.forestRadius);

        for (int i = 0; i < maxOrbs; i++)
        {
            SpawnOrb();
            yield return new WaitForSeconds(0.05f); // 少しずつ生成してスパイクを避ける
        }
    }

    IEnumerator RespawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(respawnInterval);
            while (currentOrbCount < maxOrbs)
            {
                SpawnOrb();
                yield return new WaitForSeconds(0.1f);
            }
        }
    }

    void SpawnOrb()
    {
        // ランダム位置を決定
        Vector2 rnd = Random.insideUnitCircle * spawnRadius;
        Vector3 spawnPos = new Vector3(rnd.x, 100f, rnd.y);

        // 地面にレイキャストして高さを取得
        if (Physics.Raycast(spawnPos, Vector3.down, out RaycastHit hit, 200f))
        {
            spawnPos = hit.point + Vector3.up * orbHeight;
        }
        else
        {
            spawnPos = new Vector3(rnd.x, orbHeight, rnd.y);
        }

        // オーブ生成
        GameObject orbObj = orbPrefab != null
            ? Instantiate(orbPrefab, spawnPos, Quaternion.identity)
            : CreateDefaultOrb(spawnPos);

        // 色をランダム選択
        Color c = orbColors[Random.Range(0, orbColors.Length)];
        var orb = orbObj.GetComponent<ExplorationOrb>();
        if (orb != null) orb.orbColor = c;

        // 収集時にカウントを減らす（DestroyのイベントをMonoBehaviourで検知）
        var tracker = orbObj.AddComponent<OrbLifecycleTracker>();
        tracker.spawner = this;

        currentOrbCount++;
        orbObj.transform.parent = transform; // Spawnerの子に
    }

    /// <summary>プレハブ未設定時のデフォルト球オーブを生成</summary>
    GameObject CreateDefaultOrb(Vector3 pos)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        obj.name = "ExplorationOrb";
        obj.transform.position = pos;
        obj.transform.localScale = Vector3.one * 0.35f;

        // コライダーは ExplorationOrb の距離判定で処理するので無効化
        var col = obj.GetComponent<Collider>();
        if (col != null) col.enabled = false;

        // マテリアルを発光設定
        var renderer = obj.GetComponent<Renderer>();
        if (renderer != null)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")
                      ?? Shader.Find("Standard"));
            mat.EnableKeyword("_EMISSION");
            renderer.material = mat;
        }

        obj.AddComponent<ExplorationOrb>();
        return obj;
    }

    /// <summary>オーブが収集・破棄されたときにカウントを減らす</summary>
    public void OnOrbDestroyed()
    {
        currentOrbCount = Mathf.Max(0, currentOrbCount - 1);
    }
}

/// <summary>オーブ破棄を OrbSpawner に通知するコンポーネント</summary>
public class OrbLifecycleTracker : MonoBehaviour
{
    public OrbSpawner spawner;

    void OnDestroy()
    {
        if (spawner != null)
            spawner.OnOrbDestroyed();
    }
}
