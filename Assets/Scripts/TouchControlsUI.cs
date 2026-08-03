using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// [Round3: モバイル対応・最優先事項] Android実機(.aabビルド)向けにタッチ操作を追加する。
/// これまで移動・ジャンプ・ポーズ・音量がKeyboard.current前提でしか実装されておらず、
/// キーボードの無い実機ではタイトルの「はじめる」を押した後、一切操作できなかった。
/// PlayerController.cs / GameUI.cs はキーボード入力を優先しつつ、ここで公開するstatic値/
/// publicメソッドも合算して読むよう拡張されている（既存のPC/Editor操作は変更しない、追加のみ）。
/// GameUI.cs等と同じ「自動生成・自己配線」パターンでシーンへの手動配置を不要にする。
/// </summary>
public class TouchControlsUI : MonoBehaviour
{
    /// <summary>仮想スティックの入力ベクトル（-1〜1、押していなければゼロ）</summary>
    public static Vector2 MoveInput { get; internal set; }

    // Time.unscaledTimeによるラッチ方式。bool即時フラグだと、ボタンのPointerDownが起きた
    // フレームとPlayerController.Update()の実行順序がUnity側で保証されないため、
    // 「押されてから短時間以内なら1回だけ消費できる」形にして順序依存を無くす。
    private const float JumpLatchWindow = 0.2f;
    private static float jumpRequestedAtUnscaled = -999f;

    internal static void RequestJump() => jumpRequestedAtUnscaled = Time.unscaledTime;

    /// <summary>ジャンプ要求を1回だけ消費する（Keyboard.wasPressedThisFrame相当）</summary>
    public static bool ConsumeJumpPressed()
    {
        if (Time.unscaledTime - jumpRequestedAtUnscaled > JumpLatchWindow) return false;
        jumpRequestedAtUnscaled = -999f;
        return true;
    }

    [Header("Joystick Layout")]
    public float joystickRadius = 130f;
    [Range(0f, 0.5f)] public float deadZone = 0.12f;

    private GameObject canvasRoot;
    private VirtualJoystick joystick;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrap()
    {
        MoveInput = Vector2.zero;
        jumpRequestedAtUnscaled = -999f;
        if (Object.FindAnyObjectByType<TouchControlsUI>() != null) return;
        var go = new GameObject("[TouchControlsUI]");
        go.AddComponent<TouchControlsUI>();
    }

    void Start()
    {
        BuildUI();
        StartCoroutine(BindGameManagerEvents());
    }

    System.Collections.IEnumerator BindGameManagerEvents()
    {
        float waited = 0f;
        while (GameManager.Instance == null && waited < 5f)
        {
            waited += Time.deltaTime;
            yield return null;
        }
        if (GameManager.Instance == null) yield break;

        GameManager.Instance.OnStateChanged += HandleStateChanged;
        // 起動直後(Title等)は隠しておく
        HandleStateChanged(GameManager.Instance.currentState);
    }

    void OnDestroy()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
    }

    void HandleStateChanged(GameManager.GameState state)
    {
        // Playing/Countdown以外（Title/Paused/GameOver/AllClear/LevelClear）ではタッチUIを隠す。
        // GameUIのresultPanel(ポーズ暗転)を貫通してスティック/ボタンが押せてしまうのを防ぎ、
        // 非表示になるVirtualJoystick.OnDisable()が入力残留(押しっぱなし判定)もリセットする。
        bool show = state == GameManager.GameState.Playing || state == GameManager.GameState.Countdown;
        if (canvasRoot != null) canvasRoot.SetActive(show);
    }

    void BuildUI()
    {
        EnsureEventSystem();

        var canvasObj = new GameObject("TouchControlsCanvas", typeof(RectTransform));
        canvasObj.transform.SetParent(transform, false);
        canvasRoot = canvasObj;
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90; // GameUI(100)より下＝ポーズ暗転の下に隠れる（貫通クリック防止）

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1f; // 高さ基準：横幅の異なる端末でもボタンサイズを安定させる

        canvasObj.AddComponent<GraphicRaycaster>();

        // ノッチ/ジェスチャーバー対応のセーフエリアルート。この下にボタン類を置く
        var safeAreaObj = new GameObject("SafeArea", typeof(RectTransform));
        safeAreaObj.transform.SetParent(canvasObj.transform, false);
        StretchFull(safeAreaObj.GetComponent<RectTransform>());
        safeAreaObj.AddComponent<SafeAreaFitter>();
        var root = safeAreaObj.transform;

        // ── 左半分: 仮想スティックのフローティング受け口（画面の左下領域全体をドラッグ検出に使う）──
        var touchAreaObj = new GameObject("JoystickTouchArea", typeof(RectTransform));
        touchAreaObj.transform.SetParent(root, false);
        var touchAreaRt = touchAreaObj.GetComponent<RectTransform>();
        touchAreaRt.anchorMin = new Vector2(0f, 0f);
        touchAreaRt.anchorMax = new Vector2(0.5f, 0.7f);
        touchAreaRt.offsetMin = Vector2.zero;
        touchAreaRt.offsetMax = Vector2.zero;
        var touchAreaImg = touchAreaObj.AddComponent<Image>();
        touchAreaImg.color = new Color(0f, 0f, 0f, 0f); // 透明（当たり判定のみ、alpha0でもraycastは通る）

        var ring = CreateCircle(touchAreaObj.transform, new Vector2(140f, 140f), new Color(1f, 1f, 1f, 0.18f));
        var knob = CreateCircle(ring, new Vector2(70f, 70f), new Color(1f, 1f, 1f, 0.45f));
        ring.gameObject.SetActive(false); // フローティング方式：触れるまで非表示

        joystick = touchAreaObj.AddComponent<VirtualJoystick>();
        joystick.area = touchAreaRt;
        joystick.ring = ring;
        joystick.knob = knob;
        joystick.radius = joystickRadius;
        joystick.deadZone = deadZone;

        // ── 右下: ジャンプボタン（PointerDownで即反応。Button.onClickはPointerUp発火で遅れるため使わない）──
        var jumpBtn = CreateTouchButton(root, "JumpButton", "ジャンプ",
            new Vector2(1f, 0f), new Vector2(-140f, 140f), 160f, new Color(0.3f, 0.8f, 0.5f, 0.55f));
        jumpBtn.onPress += RequestJump;

        // ── 右上: ポーズボタン ──
        var pauseBtn = CreateTouchButton(root, "PauseButton", "II",
            new Vector2(1f, 1f), new Vector2(-60f, -60f), 84f, new Color(0.2f, 0.2f, 0.25f, 0.55f));
        pauseBtn.onPress += TogglePause;

        // 音量 +/-（左上のEP HUD(PointSystemUI, 幅320・高さ90)と被らないよう十分下に離す）
        var volMinus = CreateTouchButton(root, "VolMinusButton", "-",
            new Vector2(0f, 1f), new Vector2(60f, -220f), 64f, new Color(1f, 1f, 1f, 0.25f));
        volMinus.onPress += () => FindAnyObjectByType<GameUI>()?.ChangeVolume(-0.1f);

        var volPlus = CreateTouchButton(root, "VolPlusButton", "+",
            new Vector2(0f, 1f), new Vector2(140f, -220f), 64f, new Color(1f, 1f, 1f, 0.25f));
        volPlus.onPress += () => FindAnyObjectByType<GameUI>()?.ChangeVolume(0.1f);

        canvasObj.SetActive(false); // Title等では隠す（BindGameManagerEventsが実際の状態に合わせて表示する）

        Debug.Log("[TouchControlsUI] タッチ操作UI(仮想スティック/ジャンプ/ポーズ/音量)を生成しました");
    }

    static void TogglePause()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.currentState == GameManager.GameState.Playing)
            gm.ChangeState(GameManager.GameState.Paused);
        else if (gm.currentState == GameManager.GameState.Paused)
            gm.ChangeState(GameManager.GameState.Playing);
    }

    // ── UI生成ヘルパー ──

    static RectTransform CreateCircle(Transform parent, Vector2 size, Color color)
    {
        var go = new GameObject("Circle", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false; // 当たり判定はJoystickTouchArea側で行う
        return rt;
    }

    static TouchPressButton CreateTouchButton(Transform parent, string name, string label,
        Vector2 anchor, Vector2 anchoredPos, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = new Vector2(size, size);

        var img = go.AddComponent<Image>();
        img.color = color;

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
        var tmp = labelGo.AddComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 28;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 1f, 1f, 0.9f);
        tmp.raycastTarget = false;

        return go.AddComponent<TouchPressButton>();
    }

    static void EnsureEventSystem()
    {
        // [バグ監査] 他のEnsureEventSystem実装と同じく、既存でも必ずAssignDefaultActions()を呼び直す。
        // 呼ばないままだと生成順序次第でタッチ/クリックが一切効かなくなる。
        var es = Object.FindAnyObjectByType<EventSystem>();
        UnityEngine.InputSystem.UI.InputSystemUIInputModule uiModule;
        if (es != null)
        {
            uiModule = es.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (uiModule == null) uiModule = es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        else
        {
            var go = new GameObject("EventSystem");
            es = go.AddComponent<EventSystem>();
            uiModule = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }
        uiModule.AssignDefaultActions();
        uiModule.enabled = true;
        es.enabled = true;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}

/// <summary>
/// 仮想スティックの実際のドラッグ検出。フローティング方式（触れた位置にリングが出る）で、
/// uGUIの既定ドラッグ閾値(pixelDragThreshold)を殺して最初の微小な入力から反応するようにする。
/// GameObjectが非アクティブ化された瞬間（ポーズ突入など）に入力が残留しないようOnDisableでリセットする。
/// </summary>
internal class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
{
    public RectTransform area;
    public RectTransform ring;
    public RectTransform knob;
    public float radius = 130f;
    public float deadZone = 0.12f;

    private int activePointerId = -2;

    public void OnInitializePotentialDrag(PointerEventData eventData)
    {
        eventData.useDragThreshold = false; // 既定10px程度の閾値を無効化し、触れた瞬間から反応させる
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointerId != -2) return; // 既に1本指で操作中なら無視
        activePointerId = eventData.pointerId;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out var local))
            ring.anchoredPosition = local; // フローティング：触れた位置にリングを出す
        ring.gameObject.SetActive(true);
        UpdateKnob(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId) return;
        UpdateKnob(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointerId) return;
        ResetJoystick();
    }

    void OnDisable() => ResetJoystick();

    void ResetJoystick()
    {
        activePointerId = -2;
        TouchControlsUI.MoveInput = Vector2.zero;
        if (knob != null && ring != null) knob.anchoredPosition = Vector2.zero;
        if (ring != null) ring.gameObject.SetActive(false);
    }

    void UpdateKnob(PointerEventData eventData)
    {
        if (area == null || ring == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out var local))
            return;

        Vector2 delta = local - ring.anchoredPosition;
        Vector2 clamped = Vector2.ClampMagnitude(delta, radius);
        if (knob != null) knob.anchoredPosition = clamped;

        Vector2 raw = clamped / radius;
        TouchControlsUI.MoveInput = raw.magnitude < deadZone ? Vector2.zero : raw;
    }
}

/// <summary>
/// PointerDownの瞬間に即座に反応するボタン。UnityEngine.UI.Buttonのonclickは
/// PointerUp時に発火し体感の遅延になるため、ジャンプ/ポーズ/音量ボタンにはこちらを使う。
/// </summary>
internal class TouchPressButton : MonoBehaviour, IPointerDownHandler
{
    public event System.Action onPress;
    public void OnPointerDown(PointerEventData eventData) => onPress?.Invoke();
}
