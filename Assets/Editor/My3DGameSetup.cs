using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// My3DGame 自動セットアップ（Editorのみ）
/// メニュー: Tools > 🍄 My3DGame Setup
/// プロジェクトを開いたとき自動実行もされます
/// </summary>
[InitializeOnLoad]
public static class My3DGameSetup
{
    static My3DGameSetup()
    {
        // Editor起動直後はシーンが未ロードなので、遅延実行
        EditorApplication.delayCall += AutoSetupOnLoad;
    }

    static void AutoSetupOnLoad()
    {
        // このEditorスクリプトはプロジェクト内のどのUnityシーンでも動くが、
        // My3DGameのメインシーンが開いているときだけ実行する
        var scene = EditorSceneManager.GetActiveScene();
        if (!scene.IsValid()) return;

        // SampleScene / MainScene など My3DGame 由来のシーンか確認
        // シーン名にはどんな名前もあり得るので、Spawner があるかどうかで判定
        bool hasSpawner = Object.FindObjectOfType<MushroomForestSpawner>() != null;
        bool hasPlayer  = GameObject.FindWithTag("Player") != null;

        // どちらもすでに存在していたら二重実行しない
        if (hasSpawner && hasPlayer) return;

        Debug.Log("[My3DGameSetup] 初期セットアップを検出しました。自動セットアップを開始します...");
        RunFullSetup();
    }

    // ────────────────────────────────────────────
    //  メニューアイテム
    // ────────────────────────────────────────────

    [MenuItem("Tools/🍄 My3DGame Setup/▶ Full Setup (Mushrooms + Player)")]
    public static void MenuFullSetup()
    {
        RunFullSetup();
    }

    [MenuItem("Tools/🍄 My3DGame Setup/Spawn Mushroom Forest Only")]
    public static void MenuSpawnMushrooms()
    {
        SpawnMushrooms();
    }

    [MenuItem("Tools/🍄 My3DGame Setup/Create Helmet Player Only")]
    public static void MenuCreatePlayer()
    {
        CreateHelmetPlayer();
    }

    [MenuItem("Tools/🍄 My3DGame Setup/Clear Mushrooms")]
    public static void MenuClearMushrooms()
    {
        var all = Object.FindObjectsOfType<DecoMushroomAnim>();
        int count = all.Length;
        foreach (var m in all) Object.DestroyImmediate(m.gameObject);
        Debug.Log($"[My3DGameSetup] {count} 本のキノコを削除しました");
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Tools/🍄 My3DGame Setup/Ensure Ground (落下対策)")]
    public static void MenuEnsureGround()
    {
        var spawner = Object.FindObjectOfType<MushroomForestSpawner>();
        if (spawner == null)
        {
            var go = new GameObject("MushroomForestSpawner");
            spawner = go.AddComponent<MushroomForestSpawner>();
        }
        spawner.EnsureGround();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[My3DGameSetup] Ground を保証しました（BoxCollider付き）");
    }

    [MenuItem("Tools/🍄 My3DGame Setup/Create Title Screen (Start / Exit)")]
    public static void MenuCreateTitleScreen()
    {
        var existing = Object.FindObjectOfType<TitleScreen>();
        if (existing == null)
        {
            var go = new GameObject("TitleScreen");
            existing = go.AddComponent<TitleScreen>();
        }
        existing.BuildUI();

        if (Object.FindObjectOfType<GameManager>() == null)
        {
            var gm = new GameObject("GameManager");
            gm.AddComponent<GameManager>();
            gm.AddComponent<HighScoreManager>();
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[My3DGameSetup] タイトル画面（はじめる / やめる）を作成しました");
    }

    [MenuItem("Tools/🍄 My3DGame Setup/Change Player Face (キノコっ子)")]
    public static void MenuChangePlayerFace()
    {
        var player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[My3DGameSetup] Player タグのオブジェクトがありません。先にプレイヤーを作ってください。");
            return;
        }

        PlayerFaceBuilder.BuildFace(player, PlayerFaceBuilder.FaceStyle.MushroomKid);
        var builder = player.GetComponent<PlayerFaceBuilder>();
        if (builder == null) builder = player.AddComponent<PlayerFaceBuilder>();
        builder.style = PlayerFaceBuilder.FaceStyle.MushroomKid;

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[My3DGameSetup] プレイヤーの顔をキノコっ子に変更しました！");
    }

    // ────────────────────────────────────────────
    //  メイン処理
    // ────────────────────────────────────────────

    static void RunFullSetup()
    {
        SpawnMushrooms();
        CreateHelmetPlayer();
        SetupFollowCamera();
        MenuCreateTitleScreen();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        bool saved = EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        Debug.Log("[My3DGameSetup] ✅ セットアップ完了！ Play ボタンで遊べます。");
    }

    static void SpawnMushrooms()
    {
        // Spawner オブジェクトを探す or 作成
        var spawnerGO = GameObject.Find("MushroomForestSpawner");
        if (spawnerGO == null)
        {
            spawnerGO = new GameObject("MushroomForestSpawner");
            Debug.Log("[My3DGameSetup] MushroomForestSpawner GameObjectを新規作成しました");
        }

        var spawner = spawnerGO.GetComponent<MushroomForestSpawner>();
        if (spawner == null)
            spawner = spawnerGO.AddComponent<MushroomForestSpawner>();

        // パラメーター確認・上書き
        spawner.smallCount   = 250;
        spawner.mediumCount  = 150;
        spawner.largeCount   = 60;
        spawner.forestRadius = 36f;

        // スポーン実行
        spawner.SpawnForest();
        Debug.Log("[My3DGameSetup] 🍄 キノコ 460本 + 35クラスターを配置しました！");
    }

    static void CreateHelmetPlayer()
    {
        // 既存の Player を確認
        var existing = GameObject.FindWithTag("Player");
        if (existing != null)
        {
            Debug.Log($"[My3DGameSetup] Playerタグのオブジェクト '{existing.name}' が既に存在します。スキップします。");
            return;
        }

        // HornedHelmetPlayer セットアップ
        var setupGO = new GameObject("HornedHelmetSetup");
        var setup   = setupGO.AddComponent<HornedHelmetPlayerSetup>();

        // セットアップ実行（helmetMesh未設定 → Capsuleフォールバック）
        setup.SetupPlayer();

        // セットアップコンポーネント自体は不要になるので削除
        Object.DestroyImmediate(setup);
        // GameObjectはSetupPlayer内でHornedHelmetPlayerに名前変更済み

        Debug.Log("[My3DGameSetup] 🪖 HornedHelmetPlayer を作成しました（Capsuleフォールバック）。OBJをインポートしたら meshを差し替えてください。");
    }

    static void SetupFollowCamera()
    {
        // Main Camera に FollowCamera がなければ追加
        var mainCam = Camera.main;
        if (mainCam == null)
        {
            Debug.LogWarning("[My3DGameSetup] Main Camera が見つかりません。手動でFollowCameraをアタッチしてください。");
            return;
        }

        var fc = mainCam.GetComponent<FollowCamera>();
        if (fc == null)
        {
            mainCam.gameObject.AddComponent<FollowCamera>();
            Debug.Log("[My3DGameSetup] 📷 Main Camera に FollowCamera を追加しました");
        }
        else
        {
            Debug.Log("[My3DGameSetup] 📷 Main Camera に FollowCamera は既に存在します");
        }
    }
}
