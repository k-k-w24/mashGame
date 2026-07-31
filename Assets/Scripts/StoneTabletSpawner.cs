using UnityEngine;
using TMPro;

/// <summary>
/// [mushroom-systems-engineer] 石碑（StoneTablet）の自動配置
/// StoneTablet.cs はコンポーネントとしては実装済みだったが、それをアタッチする
/// 石碑オブジェクト自体がシーンに1つも存在しなかった（=完全に死んでいる機能だった）。
/// MushroomForestSpawner / GrassSpawner と同様のプロシージャル配置方式で、
/// storyFragments の数（5個）に合わせて簡易な石碑オブジェクトを森に配置する。
/// </summary>
[ExecuteAlways]
public class StoneTabletSpawner : MonoBehaviour
{
    [Header("Placement")]
    public int   tabletCount  = 5;
    public float spawnRadius  = 30f;
    public float minRadius    = 12f;

    [Header("Tablet Look")]
    public Vector3 tabletScale = new Vector3(1.4f, 2.0f, 0.35f);
    public Color   tabletBaseColor = new Color(0.12f, 0.12f, 0.1f);

    void Start()
    {
        if (Application.isPlaying) SpawnTablets();
    }

    [ContextMenu("Spawn Stone Tablets")]
    public void SpawnTablets()
    {
        if (FindObjectOfType<StoneTablet>() != null) return; // 既にあれば二重生成しない

        for (int i = 0; i < tabletCount; i++)
        {
            float angle = (360f / tabletCount) * i + Random.Range(-15f, 15f);
            float radius = Random.Range(minRadius, spawnRadius);
            Vector3 pos = new Vector3(
                Mathf.Cos(angle * Mathf.Deg2Rad) * radius,
                50f,
                Mathf.Sin(angle * Mathf.Deg2Rad) * radius);

            BuildTablet(i, pos);
        }

        Debug.Log($"[StoneTabletSpawner] 石碑を{tabletCount}個配置しました");
    }

    void BuildTablet(int index, Vector3 spawnPos)
    {
        var tabletObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tabletObj.name = $"StoneTablet_{index}";
        tabletObj.transform.SetParent(transform);
        tabletObj.transform.localScale = tabletScale;

        // 地面にレイキャストして接地させる（PlayerController.SnapToGroundと同じ考え方）
        Vector3 origin = new Vector3(spawnPos.x, 80f, spawnPos.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 200f))
            tabletObj.transform.position = hit.point + new Vector3(0f, tabletScale.y * 0.5f, 0f);
        else
            tabletObj.transform.position = new Vector3(spawnPos.x, tabletScale.y * 0.5f, spawnPos.z);

        tabletObj.transform.Rotate(0f, Random.Range(0f, 360f), 0f);

        var renderer = tabletObj.GetComponent<Renderer>();
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = tabletBaseColor;
        mat.EnableKeyword("_EMISSION");
        renderer.material = mat;

        // ルーン文字表示用のワールドスペース TextMeshPro
        var runeObj = new GameObject("RuneText");
        runeObj.transform.SetParent(tabletObj.transform, false);
        runeObj.transform.localPosition = new Vector3(0f, 0f, 0.51f);
        runeObj.transform.localRotation = Quaternion.identity;
        var runeText = runeObj.AddComponent<TextMeshPro>();
        runeText.alignment = TextAlignmentOptions.Center;
        runeText.fontSize  = 2.5f;
        runeText.rectTransform.sizeDelta = new Vector2(2f, 3f);

        // 解読時に光る簡易ライト
        var lightObj = new GameObject("RuneLight");
        lightObj.transform.SetParent(tabletObj.transform, false);
        lightObj.transform.localPosition = new Vector3(0f, 0f, 0.6f);
        var light = lightObj.AddComponent<Light>();
        light.type  = LightType.Point;
        light.range = 4f;
        light.intensity = 0f;

        // 解読時の胞子/光粒子（任意演出、シンプルなデフォルト設定）
        var particles = tabletObj.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.loop = false;
        main.startLifetime = 1.5f;
        main.startSpeed = 0.6f;
        main.startSize = 0.08f;
        main.startColor = new Color(0.6f, 1f, 0.8f);
        particles.Stop();

        var tablet = tabletObj.AddComponent<StoneTablet>();
        tablet.tabletIndex     = index;
        tablet.runeText        = runeText;
        tablet.tabletRenderer  = renderer;
        tablet.runeParticles   = particles;
        tablet.runeLight       = light;
        // storyText (UI Canvas TMP) は任意項目のため未配線 — ui-ux-engineer が
        // ワールドスペース以外のUI表示を追加したい場合はここに接続する
    }
}
