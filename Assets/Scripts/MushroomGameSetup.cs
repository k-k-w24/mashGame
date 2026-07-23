using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// キノコ音楽ゲームのシーン自動セットアップ
/// 空のGameObjectにこのスクリプトをアタッチして
/// Inspector の [Setup Scene] ボタンを押すだけでシーンが完成します
/// </summary>
public class MushroomGameSetup : MonoBehaviour
{
    [Header("Scene Generation")]
    public int mushroomCount = 8;
    public float forestRadius = 12f;

    // Note colors (rainbow style)
    private static readonly Color[] NoteColors = {
        new Color(1f, 0.2f, 0.2f),   // C - 赤
        new Color(1f, 0.6f, 0.1f),   // D - オレンジ
        new Color(1f, 1f, 0.1f),     // E - 黄
        new Color(0.2f, 1f, 0.2f),   // F - 緑
        new Color(0.1f, 0.8f, 1f),   // G - 水色
        new Color(0.2f, 0.2f, 1f),   // A - 青
        new Color(0.7f, 0.1f, 1f),   // B - 紫
        new Color(1f, 0.2f, 0.8f),   // C2 - ピンク
    };

    private static readonly string[] NoteNames = { "ド", "レ", "ミ", "ファ", "ソ", "ラ", "シ", "ド♪" };

    [ContextMenu("Setup Mushroom Scene")]
    public void SetupScene()
    {
        // Clean up existing generated objects
        foreach (var go in GameObject.FindGameObjectsWithTag("Mushroom"))
            DestroyImmediate(go);

        CreateGround();
        CreateLighting();
        CreateMushrooms();
        CreatePlayer();
        CreateCamera();
        CreateParticles();
        CreateAmbientSound();

        Debug.Log("[MushroomGame] シーンのセットアップが完了しました！Play ボタンを押してゲームを開始してください。");
    }

    [ContextMenu("Setup Melody Challenge")]
    public void SetupMelodyChallenge()
    {
        // --- MelodyChallenge + MushroomManager ---
        var existing = FindObjectOfType<MelodyChallenge>();
        if (existing != null) DestroyImmediate(existing.gameObject);

        var gameLogic = new GameObject("GameLogic");
        gameLogic.AddComponent<MelodyChallenge>();
        gameLogic.AddComponent<MushroomManager>();

        // --- Canvas + GameUI ---
        var existingCanvas = FindObjectOfType<Canvas>();
        GameObject canvasObj = existingCanvas != null
            ? existingCanvas.gameObject
            : new GameObject("GameCanvas");

        var canvas = canvasObj.GetComponent<Canvas>() ?? canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        if (canvasObj.GetComponent<UnityEngine.UI.CanvasScaler>() == null)
            canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        if (canvasObj.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null)
            canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // フラッシュオーバーレイ（全画面半透明パネル）
        var flashObj = new GameObject("FlashOverlay");
        flashObj.transform.SetParent(canvasObj.transform, false);
        var flashImg = flashObj.AddComponent<UnityEngine.UI.Image>();
        flashImg.color = new Color(0, 0, 0, 0);
        var flashRect = flashObj.GetComponent<RectTransform>();
        flashRect.anchorMin = Vector2.zero;
        flashRect.anchorMax = Vector2.one;
        flashRect.offsetMin = Vector2.zero;
        flashRect.offsetMax = Vector2.zero;
        flashImg.raycastTarget = false;

        // GameUI をアタッチ
        var gameUI = canvasObj.GetComponent<GameUI>() ?? canvasObj.AddComponent<GameUI>();
        gameUI.flashOverlay = flashImg;

        // --- MelodyVisualizer（下部中央、キノコ色ブロック列）---
        var vizObj = new GameObject("MelodyVisualizer");
        vizObj.transform.SetParent(canvasObj.transform, false);
        var vizRect = vizObj.AddComponent<RectTransform>();
        vizRect.anchorMin = new Vector2(0.5f, 0f);
        vizRect.anchorMax = new Vector2(0.5f, 0f);
        vizRect.pivot     = new Vector2(0.5f, 0f);
        vizRect.anchoredPosition = new Vector2(0f, 20f);
        vizRect.sizeDelta = new Vector2(600f, 60f);
        vizObj.AddComponent<MelodyVisualizer>();

        // --- NoteCompass（中央下部に矢印アイコン）---
        var compassParent = new GameObject("NoteCompass");
        compassParent.transform.SetParent(canvasObj.transform, false);
        var compassParentRect = compassParent.AddComponent<RectTransform>();
        compassParentRect.anchorMin = new Vector2(0.5f, 0.5f);
        compassParentRect.anchorMax = new Vector2(0.5f, 0.5f);
        compassParentRect.anchoredPosition = new Vector2(0f, -120f);
        compassParentRect.sizeDelta = new Vector2(80f, 80f);
        var compass = compassParent.AddComponent<NoteCompass>();

        // 矢印 Image（三角形をプリミティブで代用）
        var arrowObj = new GameObject("Arrow");
        arrowObj.transform.SetParent(compassParent.transform, false);
        var arrowRect2 = arrowObj.AddComponent<RectTransform>();
        arrowRect2.sizeDelta = new Vector2(50f, 50f);
        arrowRect2.anchoredPosition = Vector2.zero;
        var arrowImg = arrowObj.AddComponent<UnityEngine.UI.Image>();
        arrowImg.color = Color.white;
        compass.arrowRect = arrowRect2;
        compass.arrowImage = arrowImg;

        Debug.Log("[MushroomGame] メロディチャレンジ + ビジュアライザー + コンパスのセットアップ完了！▶ Play を押してください。");

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(canvasObj);
        UnityEditor.EditorUtility.SetDirty(gameLogic);
#endif
    }

    void CreateGround()
    {
        // 既存 Ground があれば作り直さない
        var existingGround = GameObject.Find("Ground");
        if (existingGround != null)
            DestroyImmediate(existingGround);

        // Ground plane
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(5f, 1f, 5f);

        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.08f, 0.22f, 0.08f); // dark green
        ground.GetComponent<Renderer>().material = mat;

        // CharacterController が突き抜けないよう厚い BoxCollider に置換
        var meshCol = ground.GetComponent<MeshCollider>();
        if (meshCol != null) DestroyImmediate(meshCol);
        var box = ground.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, -0.05f, 0f);
        box.size = new Vector3(10f, 0.1f, 10f);

        // Add some tree stumps for atmosphere
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 60f * Mathf.Deg2Rad;
            float r = forestRadius * 1.3f;
            var stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stump.name = "TreeStump_" + i;
            stump.transform.position = new Vector3(Mathf.Sin(angle) * r, 0.5f, Mathf.Cos(angle) * r);
            stump.transform.localScale = new Vector3(0.8f, 0.5f, 0.8f);
            var sm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            sm.color = new Color(0.3f, 0.15f, 0.05f);
            stump.GetComponent<Renderer>().material = sm;
        }
    }

    void CreateLighting()
    {
        // Remove default directional light if exists
        var existing = FindObjectOfType<Light>();
        if (existing != null && existing.type == LightType.Directional)
            DestroyImmediate(existing.gameObject);

        // Dim moonlight
        var moonLight = new GameObject("MoonLight");
        var light = moonLight.AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = new Color(0.5f, 0.6f, 0.9f); // cool blue-white
        light.intensity = 0.4f;
        moonLight.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

        // Ambient
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.03f, 0.04f, 0.08f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.02f, 0.04f, 0.1f);
        RenderSettings.fogDensity = 0.015f;
    }

    void CreateMushrooms()
    {
        int count = Mathf.Min(mushroomCount, 8);

        for (int i = 0; i < count; i++)
        {
            float angle = (float)i / count * 360f * Mathf.Deg2Rad;
            float r = forestRadius * (0.6f + Random.value * 0.4f);
            Vector3 pos = new Vector3(Mathf.Sin(angle) * r, 0f, Mathf.Cos(angle) * r);

            var mushroom = CreateMushroom(i, pos, NoteColors[i % NoteColors.Length]);
        }
    }

    GameObject CreateMushroom(int noteIndex, Vector3 position, Color color)
    {
        var root = new GameObject("Mushroom_" + NoteNames[noteIndex]);
        root.transform.position = position;
        root.tag = "Mushroom";

        // Stem
        var stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stem.name = "Stem";
        stem.transform.SetParent(root.transform);
        stem.transform.localPosition = new Vector3(0, 0.5f, 0);
        float scale = 0.8f + Random.value * 0.6f;
        stem.transform.localScale = new Vector3(0.2f * scale, 0.5f * scale, 0.2f * scale);
        var stemMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        stemMat.color = Color.Lerp(Color.white, color, 0.2f);
        stemMat.EnableKeyword("_EMISSION");
        stemMat.SetColor("_EmissionColor", Color.Lerp(Color.white, color, 0.2f) * 0.2f);
        stem.GetComponent<Renderer>().material = stemMat;

        // Cap (flattened sphere)
        var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cap.name = "Cap";
        cap.transform.SetParent(root.transform);
        cap.transform.localPosition = new Vector3(0, 1.0f * scale, 0);
        cap.transform.localScale = new Vector3(0.7f * scale, 0.4f * scale, 0.7f * scale);
        var capMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        capMat.color = color;
        capMat.EnableKeyword("_EMISSION");
        capMat.SetColor("_EmissionColor", color * 0.5f);
        cap.GetComponent<Renderer>().material = capMat;

        // Spots on cap
        for (int s = 0; s < 3; s++)
        {
            var spot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            spot.name = "Spot_" + s;
            spot.transform.SetParent(root.transform);
            float sx = Random.Range(-0.2f, 0.2f) * scale;
            float sz = Random.Range(-0.2f, 0.2f) * scale;
            spot.transform.localPosition = new Vector3(sx, 1.05f * scale, sz);
            spot.transform.localScale = Vector3.one * 0.1f * scale;
            var spotMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            spotMat.color = Color.white;
            spotMat.EnableKeyword("_EMISSION");
            spotMat.SetColor("_EmissionColor", Color.white * 1f);
            spot.GetComponent<Renderer>().material = spotMat;
            DestroyImmediate(spot.GetComponent<Collider>());
        }

        // Add the note component
        var noteComp = root.AddComponent<MushroomNote>();
        noteComp.noteIndex = noteIndex;
        noteComp.glowColor = color;
        noteComp.noteName = NoteNames[noteIndex];
        noteComp.activationDistance = 3.5f;

        // 浮遊ラベル（音名）- FloatingLabel は MushroomNote が必要なので後で追加
        root.AddComponent<FloatingLabel>();

        // Point light for local glow
        var lightObj = new GameObject("GlowLight");
        lightObj.transform.SetParent(root.transform);
        lightObj.transform.localPosition = new Vector3(0, 1f * scale, 0);
        var pLight = lightObj.AddComponent<Light>();
        pLight.type = LightType.Point;
        pLight.color = color;
        pLight.intensity = 1.5f;
        pLight.range = 4f;

        return root;
    }

    void CreatePlayer()
    {
        // Check if player already exists
        if (GameObject.FindWithTag("Player") != null) return;

        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.tag = "Player";
        player.transform.position = new Vector3(0, 1f, 0);

        // Make player semi-transparent / invisible (camera will follow)
        var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.color = new Color(0.5f, 0.8f, 1f, 0.5f);
        player.GetComponent<Renderer>().material = mat;

        // Character Controller
        var cc = player.GetComponent<CharacterController>();
        if (cc == null) cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.3f;

        // Player script
        player.AddComponent<PlayerController>();

        // 顔つきビジュアル（素のカプセルから変更）
        PlayerFaceBuilder.BuildFace(player, PlayerFaceBuilder.FaceStyle.MushroomKid);
    }

    void CreateCamera()
    {
        var camObj = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
        camObj.name = "Main Camera";
        camObj.tag = "MainCamera";

        var cam = camObj.GetComponent<Camera>();
        if (cam == null) cam = camObj.AddComponent<Camera>();
        cam.backgroundColor = new Color(0.01f, 0.02f, 0.05f);
        cam.fieldOfView = 60f;

        // Follow camera (isometric-ish angle)
        var follow = camObj.GetComponent<FollowCamera>();
        if (follow == null) follow = camObj.AddComponent<FollowCamera>();
        follow.offset = new Vector3(0, 10f, -8f);
    }

    void CreateAmbientSound()
    {
        var existing = FindObjectOfType<AmbientSoundscape>();
        if (existing != null) DestroyImmediate(existing.gameObject);

        var ambientObj = new GameObject("AmbientSoundscape");
        ambientObj.AddComponent<AmbientSoundscape>();
        Debug.Log("[MushroomGame] 環境音サウンドスケープを追加しました（風・虫の声・ドローン）");
    }

    void CreateParticles()
    {
        // Firefly-like ambient particles
        var pfx = new GameObject("Fireflies");
        pfx.transform.position = Vector3.zero;
        var ps = pfx.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.startLifetime = 4f;
        main.startSpeed = 0.5f;
        main.startSize = 0.06f;
        main.maxParticles = 80;
        main.startColor = new Color(0.6f, 1f, 0.6f, 0.8f);

        var emission = ps.emission;
        emission.rateOverTime = 20f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = forestRadius;

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 0.2f;
    }
}
