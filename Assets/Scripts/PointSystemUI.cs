using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

/// <summary>
/// [ui-ux-engineer] EP・レベル・レベルアップ演出のHUD
/// TitleScreen.cs のコード生成パターン（RuntimeInitializeOnLoadMethod + BuildUI）に倣い、
/// Unity Editorでの手動Canvas配置に頼らず、Play時に自動でUIを構築する。
/// PointSystem 側にも epText/levelText/levelUpBanner フィールドがあるが、
/// GameSystemsBootstrap経由の自動生成では手動でTMP参照を割り当てられないため、
/// このスクリプトが自分でUIを生成してPointSystemに接続する。
/// </summary>
public class PointSystemUI : MonoBehaviour
{
    private TextMeshProUGUI epText;
    private TextMeshProUGUI levelText;
    private Image levelBarFill;
    private GameObject levelUpBanner;
    private TextMeshProUGUI levelUpBannerText;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        if (Object.FindAnyObjectByType<PointSystemUI>() != null) return;
        var go = new GameObject("[PointSystemUI]");
        go.AddComponent<PointSystemUI>();
    }

    void Start()
    {
        BuildUI();
        StartCoroutine(BindPointSystem());
    }

    IEnumerator BindPointSystem()
    {
        float waited = 0f;
        while (PointSystem.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }
        if (PointSystem.Instance == null) yield break;

        var ps = PointSystem.Instance;
        // PointSystem自体にもUI参照フィールドがあるため、こちらのTMPを渡して二重管理を避ける
        ps.epText = epText;
        ps.levelText = levelText;

        ps.OnEPGained += _ => RefreshBar(ps);
        ps.OnLevelUp  += lvl => StartCoroutine(ShowLevelUpBanner(lvl, ps));

        RefreshBar(ps);
    }

    void RefreshBar(PointSystem ps)
    {
        if (levelBarFill != null)
            levelBarFill.fillAmount = ps.LevelProgress();
    }

    IEnumerator ShowLevelUpBanner(int newLevel, PointSystem ps)
    {
        if (levelUpBanner == null) yield break;
        Color unlockColor = ps.GetLevelColor();
        string title = PointSystem.GetLevelTitle(newLevel);
        levelUpBannerText.text = $"🌟 Level Up! Lv {newLevel} ― {title}\nキノコの新色をアンロック！";
        levelUpBannerText.color = unlockColor;
        levelUpBanner.SetActive(true);
        yield return new WaitForSeconds(3f);
        levelUpBanner.SetActive(false);
    }

    void BuildUI()
    {
        EnsureEventSystem();

        var canvasObj = new GameObject("PointSystemCanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200; // TitleCanvas(500)より下、通常HUDより上

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        canvasObj.AddComponent<GraphicRaycaster>();

        // ── 左上 HUD: EP + レベルバー ──
        var hud = CreateUIObject("EPHud", canvasObj.transform);
        var hudRt = hud.GetComponent<RectTransform>();
        hudRt.anchorMin = hudRt.anchorMax = new Vector2(0f, 1f);
        hudRt.pivot = new Vector2(0f, 1f);
        hudRt.anchoredPosition = new Vector2(24f, -24f);
        hudRt.sizeDelta = new Vector2(320f, 90f);

        epText = CreateTMP("EPText", hud.transform, "✨ EP: 0  (Lv 1)", 24,
            new Vector2(160f, 68f), new Vector2(300f, 32f),
            new Color(0.9f, 1f, 0.9f), TextAlignmentOptions.TopLeft);

        levelText = CreateTMP("LevelText", hud.transform, "Lv 1  [0%]", 18,
            new Vector2(160f, 40f), new Vector2(300f, 26f),
            new Color(0.8f, 0.9f, 0.8f, 0.9f), TextAlignmentOptions.TopLeft);

        var barBg = CreateUIObject("LevelBarBg", hud.transform);
        var barBgRt = barBg.GetComponent<RectTransform>();
        barBgRt.anchorMin = barBgRt.anchorMax = new Vector2(0f, 1f);
        barBgRt.pivot = new Vector2(0f, 1f);
        barBgRt.anchoredPosition = new Vector2(0f, 16f);
        barBgRt.sizeDelta = new Vector2(300f, 10f);
        var barBgImg = barBg.AddComponent<Image>();
        barBgImg.color = new Color(1f, 1f, 1f, 0.15f);
        barBgImg.raycastTarget = false; // 装飾のみ。タッチUIのボタンを奪わないようにする

        var barFillObj = CreateUIObject("LevelBarFill", barBg.transform);
        var barFillRt = barFillObj.GetComponent<RectTransform>();
        barFillRt.anchorMin = new Vector2(0f, 0f);
        barFillRt.anchorMax = new Vector2(1f, 1f);
        barFillRt.offsetMin = Vector2.zero;
        barFillRt.offsetMax = Vector2.zero;
        levelBarFill = barFillObj.AddComponent<Image>();
        levelBarFill.color = new Color(0.4f, 0.9f, 0.5f, 0.9f);
        levelBarFill.type = Image.Type.Filled;
        levelBarFill.fillMethod = Image.FillMethod.Horizontal;
        levelBarFill.fillAmount = 0f;
        levelBarFill.raycastTarget = false;

        // ── 画面中央: レベルアップバナー（通常は非表示） ──
        levelUpBanner = CreateUIObject("LevelUpBanner", canvasObj.transform);
        var bannerRt = levelUpBanner.GetComponent<RectTransform>();
        bannerRt.anchorMin = bannerRt.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRt.anchoredPosition = new Vector2(0f, 200f);
        bannerRt.sizeDelta = new Vector2(600f, 120f);
        var bannerBg = levelUpBanner.AddComponent<Image>();
        bannerBg.color = new Color(0.05f, 0.1f, 0.08f, 0.85f);
        bannerBg.raycastTarget = false; // 装飾のみ。タッチUIのボタンを奪わないようにする

        levelUpBannerText = CreateTMP("BannerText", levelUpBanner.transform,
            "", 30, Vector2.zero, new Vector2(560f, 100f),
            Color.white, TextAlignmentOptions.Center);

        levelUpBanner.SetActive(false);

        Debug.Log("[PointSystemUI] EP/レベルHUDを生成しました");
    }

    // ── TitleScreen.cs と同じ生成ヘルパー ──

    static GameObject CreateUIObject(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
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

    static TextMeshProUGUI CreateTMP(string name, Transform parent, string text, float size,
        Vector2 pos, Vector2 sizeDelta, Color color, TextAlignmentOptions alignment)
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
        tmp.alignment = alignment;
        tmp.raycastTarget = false;
        return tmp;
    }

    static void EnsureEventSystem()
    {
        // [バグ監査] 「無ければ作る」だけだとAssignDefaultActions()が呼ばれないまま
        // EventSystemが確定してしまうケースがあり、その場合タッチ/クリックが一切効かなくなる。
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
}
