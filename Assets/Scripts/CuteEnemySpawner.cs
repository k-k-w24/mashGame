using UnityEngine;
using System.Collections;

/// <summary>
/// かわいい森の敵(CuteForestEnemy)を森の中にランダム配置し、倒された分を補充する。
/// OrbSpawner.csと同じ「初期配置 → 一定間隔で補充」パターン。
/// </summary>
public class CuteEnemySpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    public int maxEnemies = 6;
    public float spawnRadius = 45f;
    public float innerClearRadius = 8f; // お題キノコの近くには出さない
    public float respawnInterval = 12f;

    [Header("Enemy Colors（見た目のバリエーション）")]
    public Color[] enemyColors = {
        new Color(0.55f, 0.85f, 0.45f), // 若草色
        new Color(0.95f, 0.75f, 0.35f), // からし色
        new Color(0.55f, 0.75f, 0.95f), // 水色
    };

    private int currentCount;

    void Start()
    {
        var forestSpawner = FindObjectOfType<MushroomForestSpawner>();
        if (forestSpawner != null)
        {
            spawnRadius = Mathf.Min(spawnRadius, forestSpawner.forestRadius);
            innerClearRadius = Mathf.Max(innerClearRadius, forestSpawner.innerClearRadius);
        }

        StartCoroutine(InitialSpawn());
        StartCoroutine(RespawnLoop());
    }

    IEnumerator InitialSpawn()
    {
        yield return new WaitForSeconds(1.5f);
        for (int i = 0; i < maxEnemies; i++)
        {
            SpawnEnemy();
            yield return new WaitForSeconds(0.1f);
        }
    }

    IEnumerator RespawnLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(respawnInterval);
            while (currentCount < maxEnemies)
            {
                SpawnEnemy();
                yield return new WaitForSeconds(0.2f);
            }
        }
    }

    void SpawnEnemy()
    {
        Vector3 pos = RandomGroundPosition();
        var go = new GameObject("CuteForestEnemy");
        go.transform.position = pos;
        go.tag = "Untagged";

        var enemy = go.AddComponent<CuteForestEnemy>();
        enemy.bodyColor = enemyColors[Random.Range(0, enemyColors.Length)];

        var tracker = go.AddComponent<EnemyLifecycleTracker>();
        tracker.spawner = this;

        currentCount++;
    }

    Vector3 RandomGroundPosition()
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float r = Random.Range(innerClearRadius, spawnRadius);
        Vector3 origin = new Vector3(Mathf.Sin(angle) * r, 100f, Mathf.Cos(angle) * r);

        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 200f))
            return hit.point;

        return new Vector3(origin.x, 0f, origin.z);
    }

    public void OnEnemyDefeated()
    {
        currentCount = Mathf.Max(0, currentCount - 1);
    }
}

/// <summary>敵が破棄されたときにスポナーへ通知する（OrbSpawner.OrbLifecycleTrackerと同じ役割）</summary>
internal class EnemyLifecycleTracker : MonoBehaviour
{
    public CuteEnemySpawner spawner;

    void OnDestroy()
    {
        if (spawner != null) spawner.OnEnemyDefeated();
    }
}
