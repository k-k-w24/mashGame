using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using System.Collections;
using TMPro;

/// <summary>
/// ゲームUI管理 - スコア・コンボ・ステータス・フラッシュエフェクト・結果画面・音量
/// 手動でSceneに配置しなくても、PointSystemUI.cs / TitleScreen.cs と同じパターンで
/// 自動的にCanvas/TMPを生成する（Inspectorでの手動配線が不要）
/// </summary>
public class GameUI : MonoBehaviour
{
    [Header("Text References (未設定なら自動生成)")]
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI comboText;
    public TextMeshProUGUI statusText;
    public TextMeshProUGUI melodyTitleText;

    [Header("Flash Overlay")]
    public Image flashOverlay; // 全画面に重ねる半透明パネル

    [Header("Feedback Colors")]
    public Color correctColor = new Color(0.2f, 1f, 0.4f, 0.4f);   // 緑（正解）
    public Color mistakeColor = new Color(1f, 0.15f, 0.15f, 0.5f); // 赤（ミス）
    public Color clearColor   = new Color(1f, 0.9f, 0.2f, 0.4f);   // 金（クリア）

    [Header("Audio Feedback")]
    public AudioSource uiAudio;

    [Header("Volume（簡易設定・[ - ] / [ = ] キーで調整）")]
    [Range(0f, 1f)] public float defaultVolume = 0.8f;
    private const string KEY_VOLUME = "MushroomGame_Volume";
    private TextMeshProUGUI volumeText;

    private GameObject resultPanel;
    private TextMeshProUGUI resultText;
    private Button resumeButton;
    private Button quitButton;
    private TextMeshProUGUI storyPopupText; // StoneTablet.cs の storyFragments 表示用（全石碑で共有）
    private GameObject storyPopupBg;
    private Coroutine pauseMemoCoroutine;

    // [ユーモア注入] 結果画面の一言にバリエーションを持たせる
    private static readonly string[] GameOverLines = {
        "😢 ゲームオーバー\nもう一度挑戦しよう",
        "😵 森の音がバラバラに…\nもう一度、耳を澄まして",
        "🍄 キノコたちも苦笑い\nもう一度いこう！",
    };
    private static readonly string[] AllClearLines = {
        "🏆 全曲クリア！\nおめでとう！",
        "🏆 森が目を覚ました！\n見事な演奏でした",
        "🏆 パーフェクト！\n森中のキノコが拍手している（比喩です）",
    };
    private static readonly string[] ForestKeeperMemos = {
        "森の管理人のメモ: 苔は踏んでも怒らない。たぶん。",
        "森の管理人のメモ: 迷ったらキノコの光る方へ歩くといい。",
        "森の管理人のメモ: キノコの傘の模様は、実は一つ一つ手作業です。",
        "森の管理人のメモ: 音を外しても、森は気にしていない（気がする）。",
    };

    static string RandomLine(string[] lines) => lines[Random.Range(0, lines.Length)];

    /// <summary>StoneTabletが石碑解読時のストーリーテキストを表示するために使う共有ラベル</summary>
    public TextMeshProUGUI GetStoryPopupText() => storyPopupText;

    /// <summary>石碑を読んでいない間は背景パネルごと隠す（常時表示される見た目のバグを防ぐ）</summary>
    public void SetStoryPopupVisible(bool visible) => storyPopupBg?.SetActive(visible);

    private AudioClip correctSound;
    private AudioClip mistakeSound;
    private AudioClip mistakeSoundFunny; // [ユーモア注入] たまに混じるズッコケ音
    private AudioClip clearSound;

    void Start()
    {
        BuildUIIfNeeded();

        // サイン波でUIサウンドを生成（Yuiデザイン）
        correctSound      = GenerateTone(880f, 0.15f);  // チリン（高め）
        mistakeSound      = GenerateTone(220f, 0.2f);   // ポコン（低め）
        mistakeSoundFunny = GenerateSlideDown(520f, 140f, 0.35f); // トロンボーン風「ズコー」
        clearSound        = GenerateFanfare();           // ファンファーレ

        if (uiAudio == null)
        {
            uiAudio = gameObject.AddComponent<AudioSource>();
            uiAudio.spatialBlend = 0f; // 2D sound (UI)
            uiAudio.volume = 0.6f;
        }

        // フラッシュ初期化
        if (flashOverlay != null)
            flashOverlay.color = Color.clear;

        ApplySavedVolume();

        // MelodyChallenge / GameManager のイベントを購読
        StartCoroutine(BindEvents());
        StartCoroutine(BindGameManagerEvents());
    }

    IEnumerator BindGameManagerEvents()
    {
        // GameManagerとGameUIは別々のRuntimeInitializeOnLoadMethodから生成されるため、
        // Start()時点で生成順序が保証されない（[バグ監査] Round3で発見）。
        // 一度きりのnullチェックではなくポーリングで確実に購読する。
        float waited = 0f;
        while (GameManager.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        if (GameManager.Instance == null)
        {
            Debug.LogWarning("[GameUI] GameManagerが見つからず、状態変化/カウントダウン表示を購読できませんでした");
            yield break;
        }

        GameManager.Instance.OnStateChanged  += HandleGameStateChanged;
        GameManager.Instance.OnCountdownTick += HandleCountdownTick;
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged  -= HandleGameStateChanged;
            GameManager.Instance.OnCountdownTick -= HandleCountdownTick;
        }
    }

    IEnumerator BindEvents()
    {
        // MelodyChallenge が生成されるまでポーリングで待つ（固定0.1秒待ちだと
        // 生成タイミングによっては間に合わずイベント購読が永久に失敗していた）
        float waited = 0f;
        while (MelodyChallenge.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }

        var mc = MelodyChallenge.Instance;
        if (mc == null)
        {
            Debug.LogWarning("[GameUI] MelodyChallenge が見つからず、HUDイベントを購読できませんでした");
            yield break;
        }

        mc.OnCorrectNote    += HandleCorrect;
        mc.OnMistake        += HandleMistake;
        mc.OnMelodyComplete += HandleClear;

        // MelodyChallenge自身が持つステータス表示もこのHUDに集約する（二重Canvas回避）
        if (mc.statusText == null) mc.statusText = statusText;
        if (mc.titleText == null)  mc.titleText  = melodyTitleText;
    }

    void Update()
    {
        HandleVolumeHotkeys();
    }

    void HandleVolumeHotkeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        float delta = 0f;
        if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) delta = -0.1f;
        else if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) delta = 0.1f;
        if (delta == 0f) return;

        ChangeVolume(delta);
    }

    /// <summary>音量を変更する（キーボードの[-]/[=]とタッチUIの音量ボタンの両方から呼ばれる）</summary>
    public void ChangeVolume(float delta)
    {
        float vol = Mathf.Clamp01(AudioListener.volume + delta);
        AudioListener.volume = vol;
        PlayerPrefs.SetFloat(KEY_VOLUME, vol);
        PlayerPrefs.Save();
        RefreshVolumeText(vol);
    }

    void ApplySavedVolume()
    {
        float vol = PlayerPrefs.GetFloat(KEY_VOLUME, defaultVolume);
        AudioListener.volume = vol;
        RefreshVolumeText(vol);
    }

    void RefreshVolumeText(float vol)
    {
        if (volumeText == null) return;
        // 実機(モバイル)にはキーボードが無いため、存在しないキー操作を案内しない
        string hint = Application.isMobilePlatform ? "" : "  ( [-]/[=] で調整 )";
        int pct = Mathf.RoundToInt(vol * 100);

        // [ユーモア注入] 音量0%/100%だけの小さなイースターエッグ
        string icon = pct <= 0 ? "🔇 森の音が消えた…（0%）" : pct >= 100 ? "📢 森が全力で鳴っている！(100%)" : $"🔊 {pct}%";
        volumeText.text = $"{icon}{hint}";
    }

    void HandleCorrect(int noteIndex)
    {
        if (uiAudio != null) uiAudio.PlayOneShot(correctSound);
        StartCoroutine(Flash(correctColor, 0.15f));
        UpdateScore();
    }

    void HandleMistake()
    {
        // [ユーモア注入] 4回に1回くらい、トロンボーン風の「ズコー」に差し替える
        if (uiAudio != null)
            uiAudio.PlayOneShot(Random.value < 0.25f ? mistakeSoundFunny : mistakeSound);
        StartCoroutine(Flash(mistakeColor, 0.3f));
        if (comboText != null) comboText.text = "";
    }

    void HandleClear(int finalScore)
    {
        if (uiAudio != null) uiAudio.PlayOneShot(clearSound);
        StartCoroutine(Flash(clearColor, 1.0f));
        if (statusText != null)
            StartCoroutine(ShowClearText(finalScore));
    }

    IEnumerator ShowClearText(int finalScore)
    {
        statusText.text = $"🎉 クリア！  {finalScore} 点";
        statusText.fontSize = 48;
        yield return new WaitForSeconds(3f);
        statusText.fontSize = 28;
        statusText.text = ""; // クリア表示が消えずに残り続けるバグを修正
    }

    // [ユーモア注入] カウントダウンの数字の下にちょっとした一言を添える
    private static readonly string[] CountdownFlavors = { "深呼吸して…", "耳を澄まして…", "キノコも準備中…" };

    void HandleCountdownTick(int n)
    {
        if (statusText == null) return;
        statusText.fontSize = 64;
        if (n > 0)
        {
            string flavor = n == 3 ? RandomLine(CountdownFlavors) : "";
            statusText.text = string.IsNullOrEmpty(flavor) ? n.ToString() : $"{n}\n<size=35%>{flavor}</size>";
        }
        else
        {
            statusText.text = "スタート！";
        }
        if (n == 0) StartCoroutine(ClearStatusAfter(0.8f));
    }

    IEnumerator ClearStatusAfter(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (statusText != null)
        {
            statusText.text = "";
            statusText.fontSize = 28;
        }
    }

    void HandleGameStateChanged(GameManager.GameState state)
    {
        if (resultPanel == null) return;

        bool isPaused = state == GameManager.GameState.Paused;
        bool isAllClear = state == GameManager.GameState.AllClear;

        if (pauseMemoCoroutine != null)
        {
            StopCoroutine(pauseMemoCoroutine);
            pauseMemoCoroutine = null;
        }

        if (isAllClear)
            ShowResult(RandomLine(AllClearLines));
        else if (state == GameManager.GameState.GameOver)
            ShowResult(RandomLine(GameOverLines));
        else if (isPaused)
            pauseMemoCoroutine = StartCoroutine(RotatePauseMemo());
        else
            resultPanel.SetActive(false);

        // Escキーの無いタッチ操作向けに、ポーズ中は「再開」を、ポーズ/全クリア後は「やめる」を出す
        if (resumeButton != null) resumeButton.gameObject.SetActive(isPaused);
        if (quitButton != null)   quitButton.gameObject.SetActive(isPaused || isAllClear);
    }

    void ShowResult(string message)
    {
        int score = GameManager.Instance != null ? GameManager.Instance.GetTotalScore() : 0;
        if (resultText != null)
            resultText.text = $"{message}\n\nスコア: {score}";
        resultPanel.SetActive(true);
    }

    /// <summary>[ユーモア注入] ポーズ中、数秒おきに「森の管理人のメモ」を差し替える。
    /// Time.timeScale=0のためWaitForSecondsRealtimeを使う。</summary>
    IEnumerator RotatePauseMemo()
    {
        resultPanel.SetActive(true);
        string baseMsg = Application.isMobilePlatform ? "⏸ ポーズ中" : "⏸ ポーズ中\nEsc でもう一度押すと再開";
        int score = GameManager.Instance != null ? GameManager.Instance.GetTotalScore() : 0;

        while (true)
        {
            if (resultText != null)
            {
                string memo = RandomLine(ForestKeeperMemos);
                resultText.text = $"{baseMsg}\n\nスコア: {score}\n\n<size=70%><i>{memo}</i></size>";
            }
            yield return new WaitForSecondsRealtime(4f);
        }
    }

    void UpdateScore()
    {
        var mc = MelodyChallenge.Instance;
        if (mc == null) return;

        if (scoreText != null)
            scoreText.text = $"⭐ {mc.GetCurrentScore()}";

        if (comboText != null)
        {
            int combo = mc.GetCurrentCombo();
            // [ユーモア注入] コンボが伸びるほど一言が大げさになる
            string suffix = combo >= 8 ? "\n異次元の耳では？" : combo >= 5 ? "\nもう森の一部ですね" : "";
            comboText.text = combo > 1 ? $"🔥 {combo} コンボ！{suffix}" : "";
        }

        if (melodyTitleText != null)
            melodyTitleText.text = $"♪ {mc.GetCurrentMelodyTitle()}";
    }

    IEnumerator Flash(Color color, float duration)
    {
        if (flashOverlay == null) yield break;

        flashOverlay.color = color;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Lerp(color.a, 0f, t / duration);
            flashOverlay.color = new Color(color.r, color.g, color.b, alpha);
            yield return null;
        }
        flashOverlay.color = Color.clear;
    }

    // ── UI 自動生成（PointSystemUI.cs / TitleScreen.cs と同じパターン） ──

    void BuildUIIfNeeded()
    {
        if (scoreText != null && comboText != null && statusText != null &&
            melodyTitleText != null && flashOverlay != null)
            return; // すでに手動でSceneに配置済みならそちらを尊重する

        EnsureEventSystem();

        var canvasObj = new GameObject("GameUICanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // TitleCanvas(500) / PointSystemCanvas(200) より下

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // フラッシュ全画面オーバーレイ
        var flashObj = CreateUIObject("FlashOverlay", canvasObj.transform);
        StretchFull(flashObj.GetComponent<RectTransform>());
        flashOverlay = flashObj.AddComponent<Image>();
        flashOverlay.color = Color.clear;
        flashOverlay.raycastTarget = false;

        // 右上: スコア・コンボ
        scoreText = CreateTMP(canvasObj.transform, "ScoreText", "⭐ 0", 32,
            new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(320f, 44f),
            new Color(1f, 0.95f, 0.6f), TextAlignmentOptions.TopRight);

        comboText = CreateTMP(canvasObj.transform, "ComboText", "", 26,
            new Vector2(1f, 1f), new Vector2(-24f, -72f), new Vector2(320f, 36f),
            new Color(1f, 0.6f, 0.3f), TextAlignmentOptions.TopRight);

        // 上部中央: 曲名
        melodyTitleText = CreateTMP(canvasObj.transform, "MelodyTitleText", "", 24,
            new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(600f, 36f),
            new Color(0.85f, 0.95f, 0.9f), TextAlignmentOptions.Top);

        // 中央: ステータス（お題プロンプト・カウントダウン・クリア表示を兼ねる）
        // PointSystemUIのLevelUpBanner（中央y=200・高さ120）と重ならないよう、少し下に配置する
        statusText = CreateTMP(canvasObj.transform, "StatusText", "", 28,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(800f, 90f),
            Color.white, TextAlignmentOptions.Center);

        // 左下: 音量
        volumeText = CreateTMP(canvasObj.transform, "VolumeText", "", 18,
            new Vector2(0f, 0f), new Vector2(24f, 24f), new Vector2(400f, 30f),
            new Color(0.8f, 0.85f, 0.9f, 0.85f), TextAlignmentOptions.BottomLeft);

        // 下部中央: 石碑ストーリー（StoneTablet.cs が解読時に使う。半透明の背景付きで読みやすくする）
        storyPopupBg = CreateUIObject("StoryPopupBg", canvasObj.transform);
        var storyBgRt = storyPopupBg.GetComponent<RectTransform>();
        storyBgRt.anchorMin = storyBgRt.anchorMax = new Vector2(0.5f, 0f);
        storyBgRt.pivot = new Vector2(0.5f, 0f);
        storyBgRt.anchoredPosition = new Vector2(0f, 60f);
        storyBgRt.sizeDelta = new Vector2(960f, 180f);
        var storyBgImg = storyPopupBg.AddComponent<Image>();
        storyBgImg.color = new Color(0.02f, 0.05f, 0.03f, 0.55f);
        storyBgImg.raycastTarget = false;

        storyPopupText = CreateTMP(storyPopupBg.transform, "StoryPopupText", "", 24,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 150f),
            new Color(0.85f, 1f, 0.9f), TextAlignmentOptions.Center);
        storyPopupText.alpha = 0f; // StoneTablet側でフェードイン制御する

        // [バグ修正] 背景の箱がSetActiveされておらず、石碑を読んでいなくても常に画面下部に
        // 半透明パネルが表示されっぱなしになっていた（「警告文みたいなのが出て何も読めない」の原因）。
        storyPopupBg.SetActive(false);

        // 結果パネル（ゲームオーバー / 全クリア / ポーズ）: 通常は非表示
        resultPanel = CreateUIObject("ResultPanel", canvasObj.transform);
        StretchFull(resultPanel.GetComponent<RectTransform>());
        var resultBg = resultPanel.AddComponent<Image>();
        resultBg.color = new Color(0.02f, 0.03f, 0.05f, 0.85f);
        resultText = CreateTMPCentered(resultPanel.transform, "ResultText", "", 40, Color.white);

        // 実機(モバイル)にはEscキーが無くポーズを解除する手段が無いため、ボタンで代替する
        resumeButton = CreateResultButton(resultPanel.transform, "ResumeButton", "▶ 再開",
            new Vector2(0f, -120f), new Color(0.25f, 0.75f, 0.45f));
        resumeButton.onClick.AddListener(() => GameManager.Instance?.ChangeState(GameManager.GameState.Playing));
        resumeButton.gameObject.SetActive(false);

        quitButton = CreateResultButton(resultPanel.transform, "QuitButton", "やめる",
            new Vector2(0f, -210f), new Color(0.45f, 0.22f, 0.28f));
        quitButton.onClick.AddListener(() => QuitHotkey.QuitNow());
        quitButton.gameObject.SetActive(false);

        resultPanel.SetActive(false);

        Debug.Log("[GameUI] HUDを自動生成しました（スコア/コンボ/曲名/ステータス/音量/結果パネル）");
    }

    static Button CreateResultButton(Transform parent, string name, string label, Vector2 anchoredPos, Color bg)
    {
        var go = CreateUIObject(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(280f, 72f);

        var img = go.AddComponent<Image>();
        img.color = bg;
        img.raycastTarget = true;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        var labelGo = CreateUIObject("Label", go.transform);
        StretchFull(labelGo.GetComponent<RectTransform>());
        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        var font = ResolveFont();
        if (font != null) tmp.font = font;
        tmp.text = label;
        tmp.fontSize = 32;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return btn;
    }

    static GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TMP_FontAsset ResolveFont()
    {
        try
        {
            var font = TMP_Settings.defaultFontAsset;
            if (font != null) return font;
        }
        catch (System.Exception) { }
        return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
    }

    static TextMeshProUGUI CreateTMP(Transform parent, string name, string text, float size,
        Vector2 anchor, Vector2 anchoredPos, Vector2 sizeDelta, Color color, TextAlignmentOptions alignment)
    {
        var go = CreateUIObject(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = anchor;
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        var font = ResolveFont();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    static TextMeshProUGUI CreateTMPCentered(Transform parent, string name, string text, float size, Color color)
    {
        var go = CreateUIObject(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(900f, 300f);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        var font = ResolveFont();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void EnsureEventSystem()
    {
        // [バグ監査] 単に「無ければ作る」だけだと、他のEnsureEventSystem実装(PointSystemUI等)が
        // 先にAssignDefaultActions()を呼ばないままEventSystemを作ってしまった場合、
        // ここで早期returnして誰もアクションを割り当てないまま＝タッチ/クリックが一切効かなくなる。
        // TitleScreen.EnsureEventSystem()と同じく、既存でも必ずAssignDefaultActions()を呼び直す。
        var es = Object.FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>();
        UnityEngine.InputSystem.UI.InputSystemUIInputModule uiModule;
        if (es != null)
        {
            uiModule = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (uiModule == null) uiModule = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        else
        {
            var go = new GameObject("EventSystem");
            es = go.AddComponent<UnityEngine.EventSystems.EventSystem>();
            uiModule = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        uiModule.AssignDefaultActions();
        uiModule.enabled = true;
        es.enabled = true;
    }

    // --- サウンド生成（Yui設計） ---

    AudioClip GenerateTone(float frequency, float duration)
    {
        int sr = 44100;
        int n = Mathf.RoundToInt(sr * duration);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = 1f - (t / duration);
            data[i] = Mathf.Sin(2 * Mathf.PI * frequency * t) * env * 0.4f;
        }
        var clip = AudioClip.Create("UI_Tone", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>[ユーモア注入] 周波数を滑らかに下げていく「ズコー」風の効果音</summary>
    AudioClip GenerateSlideDown(float startFreq, float endFreq, float duration)
    {
        int sr = 44100;
        int n = Mathf.RoundToInt(sr * duration);
        float[] data = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += freq / sr;
            float env = 1f - t; // だんだん小さくなる
            data[i] = Mathf.Sin(2 * Mathf.PI * phase) * env * 0.45f;
        }
        var clip = AudioClip.Create("UI_SlideDown", n, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip GenerateFanfare()
    {
        // ドミソ を短く連打するファンファーレ
        int sr = 44100;
        float[] freqs = { 261.63f, 329.63f, 392f, 523.25f };
        int noteLen = Mathf.RoundToInt(sr * 0.18f);
        int total = noteLen * freqs.Length;
        float[] data = new float[total];

        for (int ni = 0; ni < freqs.Length; ni++)
        {
            float freq = freqs[ni];
            for (int i = 0; i < noteLen; i++)
            {
                float t = (float)i / sr;
                float env = 1f - (float)i / noteLen;
                data[ni * noteLen + i] = Mathf.Sin(2 * Mathf.PI * freq * t) * env * 0.5f;
            }
        }
        var clip = AudioClip.Create("Fanfare", total, 1, sr, false);
        clip.SetData(data, 0);
        return clip;
    }
}
