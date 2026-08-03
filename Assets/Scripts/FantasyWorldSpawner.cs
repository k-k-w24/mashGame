using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 森に「行ってみたい場所」を作る軽量なファンタジー装飾。
/// 外部アセットなしで、遺跡・水晶・ランタン・浮遊ルーンを自動配置する。
/// すべて装飾専用（Colliderなし）のため、プレイヤーやメロディの導線を塞がない。
/// </summary>
public class FantasyWorldSpawner : MonoBehaviour
{
    private readonly List<Transform> floatingRunes = new List<Transform>();
    private readonly List<Vector3> runeBasePositions = new List<Vector3>();
    private Material crystalMaterial;
    private Material runeMaterial;
    private Material stoneMaterial;
    private Material lanternMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (Object.FindAnyObjectByType<FantasyWorldSpawner>() != null) return;
        new GameObject("[FantasyWorld]").AddComponent<FantasyWorldSpawner>();
    }

    void Start()
    {
        if (!TryCreateMaterials())
        {
            Debug.LogError("[FantasyWorld] Setup failed: URP/Lit shader was not found. Fantasy props were not spawned.");
            enabled = false;
            return;
        }
        SpawnCrystalGardens();
        SpawnAncientGateways();
        SpawnLanternTrail();
        SpawnFloatingRunes();
        Debug.Log("[FantasyWorld] Setup succeeded: crystal gardens=4, gateways=3, lanterns=6, floating runes=6.");
    }

    void Update()
    {
        for (int i = 0; i < floatingRunes.Count; i++)
        {
            var rune = floatingRunes[i];
            if (rune == null) continue;
            float phase = i * 0.83f;
            rune.localPosition = runeBasePositions[i] + Vector3.up * Mathf.Sin(Time.time * 1.4f + phase) * 0.22f;
            rune.Rotate(0f, 32f * Time.deltaTime, 0f, Space.Self);
        }
    }

    /// <summary>必要なシェーダーを検証してからマテリアルを生成する。</summary>
    bool TryCreateMaterials()
    {
        if (Shader.Find("Universal Render Pipeline/Lit") == null) return false;

        crystalMaterial = CreateEmissiveMaterial("Fantasy_Crystal", new Color(0.2f, 0.9f, 1f), 2.2f);
        runeMaterial = CreateEmissiveMaterial("Fantasy_Rune", new Color(0.75f, 0.35f, 1f), 1.7f);
        lanternMaterial = CreateEmissiveMaterial("Fantasy_Lantern", new Color(1f, 0.58f, 0.12f), 2.5f);

        stoneMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        stoneMaterial.name = "Fantasy_AncientStone";
        stoneMaterial.color = new Color(0.20f, 0.28f, 0.27f);
        stoneMaterial.SetFloat("_Smoothness", 0.2f);
        return true;
    }

    Material CreateEmissiveMaterial(string materialName, Color color, float intensity)
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = materialName;
        material.color = color;
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", color * intensity);
        return material;
    }

    void SpawnCrystalGardens()
    {
        Vector3[] centers = {
            new Vector3(-22f, 0f, 15f), new Vector3(23f, 0f, 13f),
            new Vector3(-19f, 0f, -20f), new Vector3(20f, 0f, -21f)
        };

        for (int i = 0; i < centers.Length; i++)
        {
            var garden = new GameObject("CrystalGarden_" + i).transform;
            garden.SetParent(transform);
            garden.position = centers[i];

            for (int j = 0; j < 5; j++)
            {
                float angle = j * 72f + i * 19f;
                float radius = j == 0 ? 0f : 1.2f;
                var crystal = CreatePrimitive(PrimitiveType.Cylinder, "CrystalShard", garden, crystalMaterial);
                crystal.localPosition = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius + Vector3.up * (0.75f + j * 0.07f);
                crystal.localRotation = Quaternion.Euler(8f + j * 4f, angle, 0f);
                float height = j == 0 ? 2.8f : 1.35f + (j % 2) * 0.35f;
                crystal.localScale = new Vector3(0.32f, height, 0.32f);
            }

            AddGlowLight(garden, new Color(0.25f, 0.85f, 1f), 2.1f, 5.5f);
        }
    }

    void SpawnAncientGateways()
    {
        Vector3[] locations = { new Vector3(-27f, 0f, 0f), new Vector3(27f, 0f, 2f), new Vector3(0f, 0f, 28f) };
        for (int i = 0; i < locations.Length; i++)
        {
            var gate = new GameObject("AncientGateway_" + i).transform;
            gate.SetParent(transform);
            gate.position = locations[i];
            gate.rotation = Quaternion.Euler(0f, i == 2 ? 0f : 90f, 0f);

            for (int side = -1; side <= 1; side += 2)
            {
                var pillar = CreatePrimitive(PrimitiveType.Cube, "RunePillar", gate, stoneMaterial);
                pillar.localPosition = new Vector3(side * 2.1f, 2f, 0f);
                pillar.localScale = new Vector3(0.72f, 4f, 0.72f);
            }
            var lintel = CreatePrimitive(PrimitiveType.Cube, "StoneLintel", gate, stoneMaterial);
            lintel.localPosition = new Vector3(0f, 4f, 0f);
            lintel.localScale = new Vector3(4.9f, 0.7f, 0.78f);

            var rune = CreatePrimitive(PrimitiveType.Sphere, "GatewayRune", gate, runeMaterial);
            rune.localPosition = new Vector3(0f, 3.95f, -0.48f);
            rune.localScale = Vector3.one * 0.38f;
            AddGlowLight(gate, new Color(0.7f, 0.35f, 1f), 1.15f, 3.5f);
        }
    }

    void SpawnLanternTrail()
    {
        Vector3[] positions = {
            new Vector3(-11f, 0f, -11f), new Vector3(-6f, 0f, -17f), new Vector3(1f, 0f, -20f),
            new Vector3(9f, 0f, -17f), new Vector3(15f, 0f, -11f), new Vector3(18f, 0f, -4f)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            var post = new GameObject("MoonLantern_" + i).transform;
            post.SetParent(transform);
            post.position = positions[i];

            var pole = CreatePrimitive(PrimitiveType.Cylinder, "Post", post, stoneMaterial);
            pole.localPosition = new Vector3(0f, 1.05f, 0f);
            pole.localScale = new Vector3(0.10f, 1.05f, 0.10f);
            var lamp = CreatePrimitive(PrimitiveType.Sphere, "Glow", post, lanternMaterial);
            lamp.localPosition = new Vector3(0f, 2.2f, 0f);
            lamp.localScale = Vector3.one * 0.34f;
            AddGlowLight(post, new Color(1f, 0.55f, 0.16f), 0.8f, 3.2f);
        }
    }

    void SpawnFloatingRunes()
    {
        Vector3[] positions = {
            new Vector3(-14f, 2.8f, 9f), new Vector3(-7f, 3.6f, 21f), new Vector3(8f, 3.1f, 22f),
            new Vector3(17f, 2.7f, 10f), new Vector3(22f, 3.4f, -8f), new Vector3(-20f, 3f, -9f)
        };
        for (int i = 0; i < positions.Length; i++)
        {
            var rune = CreatePrimitive(PrimitiveType.Cube, "FloatingRune_" + i, transform, runeMaterial);
            rune.position = positions[i];
            rune.localScale = new Vector3(0.42f, 0.75f, 0.13f);
            rune.rotation = Quaternion.Euler(12f, i * 53f, -12f);
            floatingRunes.Add(rune);
            runeBasePositions.Add(rune.localPosition);
        }
    }

    Transform CreatePrimitive(PrimitiveType type, string objectName, Transform parent, Material material)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = objectName;
        obj.transform.SetParent(parent, false);
        var collider = obj.GetComponent<Collider>();
        if (collider != null)
        {
            collider.enabled = false;
            Destroy(collider);
        }
        obj.GetComponent<Renderer>().sharedMaterial = material;
        return obj.transform;
    }

    void AddGlowLight(Transform parent, Color color, float intensity, float range)
    {
        var lightObject = new GameObject("GlowLight");
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.range = range;
    }
}
