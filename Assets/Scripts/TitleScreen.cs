using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using System.Collections;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// スタートゲーム画面（自動UI生成）
/// - Start でゲーム開始
/// - Exit で終了（Editorでは Play 停止）
/// </summary>
public class TitleScreen : MonoBehaviour
{
    [Header("Generated UI")]
    public GameObject titlePanel;
    public Button startButton;
    public Button exitButton;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subTitleText;
    public TextMeshProUGUI hintText;

    [Header("Animation")]
    public float pulseSpeed = 1.5f;

    private AudioSource audioSource;
    private bool canStart;
    private static bool bootstrapped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        bootstrapped = false;
        if (Object.FindAnyObjectByType<TitleScreen>() != null) return;
        var go = new GameObject("TitleScreen");
        go.AddComponent<TitleScreen>();
    }

    void Awake()
    {
        EnsureGameManager();
        BuildUI();
    }

    void Start()
    {
        WireButtons();

        audioSource = gameObject.GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.spatialBlend = 0f;
        audioSource.volume = 0.4f;
        StartCoroutine(PlayTitleJingle());

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= OnStateChanged;
            GameManager.Instance.OnStateChanged += OnStateChanged;
            GameManager.Instance.ChangeState(GameManager.GameState.Title);
        }
        else
        {
            Time.timeScale = 0f;
        }

        ShowTitle(true);
        canStart = true;
        bootstrapped = true;
        Debug.Log("[TitleScreen] スタート画面を表示しました");
    }

    void WireButtons()
    {
        if (startButton != null)
        {
            startButton.onClick.RemoveAllListeners();
            startButton.onClick.AddListener(OnStartClicked);
        }
        if (exitButton != null)
        {
            exitButton.onClick.RemoveAllListeners();
            exitButton.onClick.AddListener(OnExitClicked);
        }
    }

    void Update()
    {
        if (hintText != null && titlePanel != null && titlePanel.activeSelf)
        {
            float alpha = (Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI) + 1f) * 0.5f;
            hintText.color = new Color(1f, 1f, 0.85f, Mathf.Lerp(0.35f, 1f, alpha));
        }

        // やめるは QuitHotkey が常時監視（タイトル非表示後も Esc/Q 可）
        // スタートはタイトル表示中だけ
        if (!canStart || titlePanel == null || !titlePanel.activeSelf) return;

        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
            OnStartClicked();
    }

    void EnsureGameManager()
    {
        if (GameManager.Instance != null) return;
        if (Object.FindAnyObjectByType<GameManager>() != null) return;
        var go = new GameObject("GameManager");
        go.AddComponent<GameManager>();
        go.AddComponent<HighScoreManager>();
    }

    [ContextMenu("Rebuild Title UI")]
    public void BuildUI()
    {
        EnsureEventSystem();

        // 壊れた TitleCanvas が残っていると MissingComponentException になるので毎回作り直す
        DestroyByName("TitleCanvas");

        var canvasObj = new GameObject("TitleCanvas");
        // Canvas は RectTransform が必要なので先に付ける
        canvasObj.AddComponent<RectTransform>();
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        canvas.pixelPerfect = false;

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // 全画面パネル
        titlePanel = CreateUIObject("TitlePanel", canvasObj.transform);
        var panelImg = titlePanel.AddComponent<Image>();
        panelImg.color = new Color(0.02f, 0.05f, 0.12f, 0.92f);
        panelImg.raycastTarget = true;
        StretchFull(titlePanel.GetComponent<RectTransform>());

        // 中央カード
        var card = CreateUIObject("Card", titlePanel.transform);
        var cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(640f, 520f);
        cardRt.anchoredPosition = Vector2.zero;
        var cardImg = card.AddComponent<Image>();
        cardImg.color = new Color(0.06f, 0.14f, 0.10f, 0.95f);

        titleText = CreateTMP("Title", card.transform,
            "光るキノコの\n音楽会", 64,
            new Vector2(0f, 150f), new Vector2(560f, 160f),
            new Color(0.7f, 1f, 0.75f));

        // [バグ修正] タッチ実機ではWASD/Space等のキーが存在せず誤案内になっていたため、
        // GameUI.cs等と同じApplication.isMobilePlatform分岐に合わせる
        string controlsHint = Application.isMobilePlatform
            ? "左下スティック:移動　右下ボタン:ジャンプ"
            : "WASD/矢印:移動　Shift:走る　Space/C:ジャンプ　X:キノコに反応";
        subTitleText = CreateTMP("Subtitle", card.transform,
            "キノコに近づいてメロディを奏でよう\n" +
            $"<size=70%>{controlsHint}</size>", 28,
            new Vector2(0f, 30f), new Vector2(560f, 100f),
            new Color(0.85f, 0.95f, 0.9f));

        startButton = CreateButton(card.transform, "StartButton", "はじめる",
            new Vector2(0f, -60f), new Vector2(280f, 72f),
            new Color(0.25f, 0.75f, 0.45f), Color.white);

        exitButton = CreateButton(card.transform, "ExitButton", "やめる",
            new Vector2(0f, -150f), new Vector2(280f, 64f),
            new Color(0.45f, 0.22f, 0.28f), new Color(1f, 0.9f, 0.9f));

        hintText = CreateTMP("Hint", card.transform,
            Application.isMobilePlatform ? "画面をタップしてスタート" : "スペース / Enter でもスタート", 22,
            new Vector2(0f, -230f), new Vector2(500f, 40f),
            new Color(1f, 1f, 0.85f, 0.8f));

        // 絵文字がフォントに無い環境でも見えるよう先頭にキノコは付けない（タイトル側）
        // 代わりに装飾ドット
        var deco = CreateUIObject("DecoMushroom", card.transform);
        var decoRt = deco.GetComponent<RectTransform>();
        decoRt.anchorMin = decoRt.anchorMax = new Vector2(0.5f, 0.5f);
        decoRt.anchoredPosition = new Vector2(0f, 230f);
        decoRt.sizeDelta = new Vector2(48f, 48f);
        var decoImg = deco.AddComponent<Image>();
        decoImg.color = new Color(1f, 0.3f, 0.4f, 1f);
        decoImg.raycastTarget = false;

        WireButtons();
        ShowTitle(true);

        Debug.Log("[TitleScreen] UI 生成完了 (TitleCanvas sortingOrder=500)");
    }

    static void DestroyByName(string name)
    {
        // 即時削除（Destroy だと同フレームで同名が残って再発する）
        while (true)
        {
            var found = GameObject.Find(name);
            if (found == null) break;
            Object.DestroyImmediate(found);
        }
    }

    static void EnsureEventSystem()
    {
        var es = Object.FindAnyObjectByType<EventSystem>();
        InputSystemUIInputModule uiModule = null;

        if (es != null)
        {
            uiModule = es.GetComponent<InputSystemUIInputModule>();
            if (uiModule == null)
            {
                var old = es.GetComponent<StandaloneInputModule>();
                if (old != null)
                {
                    if (Application.isPlaying) Object.Destroy(old);
                    else Object.DestroyImmediate(old);
                }
                uiModule = es.gameObject.AddComponent<InputSystemUIInputModule>();
            }
        }
        else
        {
            var go = new GameObject("EventSystem");
            es = go.AddComponent<EventSystem>();
            uiModule = go.AddComponent<InputSystemUIInputModule>();
        }

        // これがないとボタンクリックが届かないことがある
        if (uiModule != null)
        {
            uiModule.AssignDefaultActions();
            uiModule.enabled = true;
        }
        if (es != null) es.enabled = true;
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
        catch (System.Exception)
        {
            // TMP Essentials 未インポートでも落とさない
        }
        return Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
    }

    static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size,
        Vector2 pos, Vector2 sizeDelta, Color color)
    {
        var go = CreateUIObject(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        var font = ResolveFont();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Button CreateButton(Transform parent, string name, string label,
        Vector2 pos, Vector2 size, Color bg, Color textColor)
    {
        var go = CreateUIObject(name, parent);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var img = go.AddComponent<Image>();
        img.color = bg;
        img.raycastTarget = true;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.interactable = true;
        btn.transition = Selectable.Transition.ColorTint;
        var colors = btn.colors;
        colors.normalColor = Color.white; // Image.color をベースに乗算
        colors.highlightedColor = new Color(0.85f, 0.85f, 0.85f);
        colors.pressedColor = new Color(0.65f, 0.65f, 0.65f);
        colors.selectedColor = new Color(0.85f, 0.85f, 0.85f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        btn.colors = colors;

        var labelGo = CreateUIObject("Label", go.transform);
        StretchFull(labelGo.GetComponent<RectTransform>());
        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        var font = ResolveFont();
        if (font != null) tmp.font = font;
        tmp.text = label;
        tmp.fontSize = 36;
        tmp.color = textColor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;

        return btn;
    }

    void OnStartClicked()
    {
        if (!canStart) return;
        canStart = false;
        StartCoroutine(StartWithFade());
    }

    void OnExitClicked()
    {
        Debug.Log("[TitleScreen] やめるボタン → 終了");
        QuitHotkey.QuitNow();
    }

    IEnumerator StartWithFade()
    {
        if (hintText != null) hintText.text = "はじまるよ！";
        if (startButton != null) startButton.interactable = false;
        if (exitButton != null) exitButton.interactable = false;

        yield return new WaitForSecondsRealtime(0.5f);

        if (GameManager.Instance != null)
            GameManager.Instance.StartGame();
        else
            Time.timeScale = 1f;

        ShowTitle(false);
    }

    void ShowTitle(bool show)
    {
        if (titlePanel != null) titlePanel.SetActive(show);

        // Canvas ごと出し入れ（確実に前面表示）
        var canvas = GameObject.Find("TitleCanvas");
        if (canvas != null) canvas.SetActive(show);

        if (show)
        {
            canStart = true;
            if (startButton != null) startButton.interactable = true;
            if (exitButton != null) exitButton.interactable = true;
            if (hintText != null) hintText.text = Application.isMobilePlatform ? "画面をタップしてスタート" : "スペース / Enter でもスタート";
        }
    }

    void OnStateChanged(GameManager.GameState state)
    {
        if (state == GameManager.GameState.Title)
            ShowTitle(true);
        else if (state == GameManager.GameState.Countdown || state == GameManager.GameState.Playing)
            ShowTitle(false);
    }

    IEnumerator PlayTitleJingle()
    {
        yield return new WaitForSecondsRealtime(0.4f);
        float[] freqs = { 261.63f, 329.63f, 392f, 523.25f };
        foreach (float freq in freqs)
        {
            PlayTone(freq, 0.28f);
            yield return new WaitForSecondsRealtime(0.3f);
        }
    }

    void PlayTone(float frequency, float duration)
    {
        int sr = 44100;
        int n = Mathf.RoundToInt(sr * duration);
        float[] data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / sr;
            float env = i < sr * 0.02f ? t / 0.02f :
                        t > duration - 0.1f ? (duration - t) / 0.1f : 1f;
            data[i] = (
                Mathf.Sin(2 * Mathf.PI * frequency * t) * 0.6f +
                Mathf.Sin(2 * Mathf.PI * frequency * 2f * t) * 0.25f
            ) * Mathf.Clamp01(env) * 0.4f;
        }
        var clip = AudioClip.Create("Jingle", n, 1, sr, false);
        clip.SetData(data, 0);
        if (audioSource != null) audioSource.PlayOneShot(clip);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= OnStateChanged;
    }
}
