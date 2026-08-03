using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

/// <summary>
/// シンプルな三人称(見下ろし)プレイヤーコントローラー
/// キノコ音楽ゲーム用 - New Input System 対応
/// v2: 慣性（加速・減速）追加でよりリアルな動きに（NeuroBurst リアリティUP施策）
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float rotateSpeed = 8f;

    [Header("Inertia (リアリティUP)")]
    [Tooltip("加速の速さ（大きいほど即レスポンス）")]
    public float acceleration = 10f;

    [Tooltip("減速の速さ（大きいほどすぐ止まる）")]
    public float deceleration = 14f;

    [Header("Run (Shift・リアリティUP)")]
    [Tooltip("Shift押下時の速度倍率")]
    public float runMultiplier = 1.6f;
    [Tooltip("仮想スティックをこの割合以上倒すと走る（Shiftキーの無いタッチ操作用）")]
    [Range(0.5f, 1f)] public float runStickThreshold = 0.85f;

    [Header("Jump / Landing (リアリティUP)")]
    public float jumpHeight = 1.4f;
    [Tooltip("地面を離れた直後もジャンプを受け付ける猶予時間（コヨーテタイム）")]
    public float coyoteTime = 0.12f;
    [Tooltip("着地前に押したジャンプ入力を憶えておく猶予時間（入力バッファ）")]
    public float jumpBufferTime = 0.12f;
    [Tooltip("着地スクワットの潰れ具合（1に近いほど控えめ）")]
    [Range(0.5f, 1f)] public float landingSquatScale = 0.75f;
    public float landingSquatDuration = 0.18f;

    [Header("Camera")]
    public Transform cameraTarget;

    private CharacterController cc;
    private Vector3 velocity;
    private Vector3 currentMoveVelocity = Vector3.zero; // 慣性用
    private float gravity = -15f;
    private bool wasGroundedLastFrame = true;
    private bool isRunning = false;
    private FootstepSystem footstepSystem;
    private Vector3 baseLocalScale = Vector3.one;
    private Coroutine landingSquatCoroutine;
    private const float FallRecoveryY = -25f; // これより下に落ちたら地面に復帰させる（ソフトロック防止）
    private float lastGroundedTime = -999f;
    private float lastJumpPressedTime = -999f;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        FixCharacterController();
        DisableExtraColliders();
    }

    void Start()
    {
        EnsureFace();
        SnapToGround();
        baseLocalScale = transform.localScale;
        footstepSystem = GetComponent<FootstepSystem>();
        SetupSoftShadows();
    }

    /// <summary>影のリアル化: シーンのDirectional Lightをソフトシャドウに設定（リアリティUP）</summary>
    void SetupSoftShadows()
    {
        foreach (var light in FindObjectsOfType<Light>())
        {
            if (light.type == LightType.Directional)
            {
                light.shadows = LightShadows.Soft;
                light.shadowNormalBias = Mathf.Min(light.shadowNormalBias, 0.4f);
            }
        }
    }

    void EnsureFace()
    {
        bool hasFace = false;
        for (int i = 0; i < transform.childCount; i++)
        {
            string n = transform.GetChild(i).name;
            if (n.StartsWith("Visual_") || n == "MushroomHat" || n == "HelmetMesh")
            {
                hasFace = true;
                break;
            }
        }
        if (!hasFace)
            PlayerFaceBuilder.BuildFace(gameObject, PlayerFaceBuilder.FaceStyle.MushroomKid);
    }

    void FixCharacterController()
    {
        if (cc == null) return;
        if (Mathf.Abs(cc.center.y) < 0.01f && cc.height > 0.5f)
            cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
        cc.skinWidth = Mathf.Max(cc.skinWidth, 0.08f);
        cc.minMoveDistance = 0f;
    }

    void DisableExtraColliders()
    {
        foreach (var col in GetComponents<Collider>())
        {
            if (col != null && !(col is CharacterController))
                col.enabled = false;
        }
    }

    void SnapToGround()
    {
        var spawner = FindObjectOfType<MushroomForestSpawner>();
        if (spawner != null) spawner.EnsureGround();

        Vector3 origin = new Vector3(transform.position.x, 80f, transform.position.z);
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 200f))
        {
            bool wasEnabled = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;

            float pivotY = hit.point.y + (cc != null ? cc.center.y + cc.skinWidth : 1f);
            transform.position = new Vector3(hit.point.x, pivotY, hit.point.z);

            if (cc != null) cc.enabled = wasEnabled;
            velocity = Vector3.zero;
        }
        else
        {
            bool wasEnabled = cc != null && cc.enabled;
            if (cc != null) cc.enabled = false;
            transform.position = new Vector3(0f, 2f, 0f);
            if (cc != null) cc.enabled = wasEnabled;
            velocity = Vector3.zero;
            Debug.LogWarning("[PlayerController] 地面にレイキャストできませんでした。y=2 に退避します。");
        }
    }

    /// <summary>Xキー攻撃用に、一番近いCuteForestEnemyを返す（見つからなければnull）</summary>
    CuteForestEnemy GetNearestEnemy(Vector3 position)
    {
        CuteForestEnemy nearest = null;
        float nearestDist = float.MaxValue;
        foreach (var e in CuteForestEnemy.ActiveEnemies)
        {
            if (e == null) continue;
            float d = Vector3.Distance(position, e.transform.position);
            if (d < nearestDist)
            {
                nearestDist = d;
                nearest = e;
            }
        }
        return nearest;
    }

    void Update()
    {
        float h = 0f;
        float v = 0f;
        bool shiftHeld = false;
        bool jumpPressed = false;

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) h -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) h += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) v -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)   v += 1f;
            shiftHeld    = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            // Cキーもジャンプの追加バインドとして受け付ける（Spaceと併用可）
            jumpPressed  = keyboard.spaceKey.wasPressedThisFrame || keyboard.cKey.wasPressedThisFrame;

            // Xキー(「攻撃」) = 一番近いキノコ・一番近い敵のうち、より近い方だけ反応させる
            // （[バグ修正] 以前は両方が射程内だと同時に発動し、音とEP加算が重なって混乱していた）
            if (keyboard.xKey.wasPressedThisFrame)
            {
                var nearestMushroom = MushroomManager.Instance?.GetNearestMushroom(transform.position);
                var nearestEnemy = GetNearestEnemy(transform.position);

                float mushroomDist = nearestMushroom != null ? Vector3.Distance(transform.position, nearestMushroom.transform.position) : float.MaxValue;
                float enemyDist = nearestEnemy != null ? Vector3.Distance(transform.position, nearestEnemy.transform.position) : float.MaxValue;

                if (mushroomDist <= enemyDist)
                    nearestMushroom?.TryManualActivate(transform.position);
                else
                    nearestEnemy?.TryManualActivate(transform.position);
            }
        }

        // タッチ操作を合算する（キーボードを置き換えるのではなく加算。PC/Editorの挙動は変えない）
        Vector2 stick = TouchControlsUI.MoveInput;
        h += stick.x;
        v += stick.y;
        if (TouchControlsUI.ConsumeJumpPressed()) jumpPressed = true;

        // normalizeだとスティックの倒し量(歩き↔走りの中間)が全て最大速に潰れるため、ClampMagnitudeにする
        // （キーボードのみの場合は(±1,0,±1)なのでクランプ後も従来のnormalizedと実質同じ結果になる）
        Vector3 inputDir = Vector3.ClampMagnitude(new Vector3(h, 0f, v), 1f);
        if (inputDir.sqrMagnitude < 0.0225f) inputDir = Vector3.zero; // 指ブレ吸収のデッドゾーン(0.15)

        // 走り/歩き切り替え（Shiftキー、またはスティックを深く倒した場合・リアリティUP）
        bool stickRun = stick.magnitude >= runStickThreshold;
        isRunning = (shiftHeld || stickRun) && inputDir.magnitude > 0.1f;
        float targetSpeed = moveSpeed * (isRunning ? runMultiplier : 1f);
        footstepSystem?.SetRunning(isRunning);

        // 慣性: 目標速度に向かってスムーズに加速・減速
        Vector3 targetVelocity = inputDir * targetSpeed;
        float rate = inputDir.magnitude > 0.1f ? acceleration : deceleration;
        currentMoveVelocity = Vector3.MoveTowards(currentMoveVelocity, targetVelocity, rate * Time.deltaTime);

        // 向きを移動方向に合わせる
        if (currentMoveVelocity.magnitude > 0.2f)
        {
            float targetAngle = Mathf.Atan2(currentMoveVelocity.x, currentMoveVelocity.z) * Mathf.Rad2Deg;
            float angle = Mathf.LerpAngle(transform.eulerAngles.y, targetAngle, rotateSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, angle, 0);
        }

        cc.Move(currentMoveVelocity * Time.deltaTime);

        // ジャンプ（コヨーテタイム＋入力バッファ）
        if (cc.isGrounded) lastGroundedTime = Time.time;
        if (jumpPressed) lastJumpPressedTime = Time.time;

        bool withinCoyoteTime = Time.time - lastGroundedTime <= coyoteTime;
        bool withinJumpBuffer = Time.time - lastJumpPressedTime <= jumpBufferTime;
        if (withinJumpBuffer && withinCoyoteTime)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            lastJumpPressedTime = -999f; // 同じ入力で連続ジャンプしないよう消費する
            lastGroundedTime = -999f;
        }

        // 重力
        if (cc.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        cc.Move(velocity * Time.deltaTime);

        // 着地アニメーション（スクワット・リアリティUP）
        if (cc.isGrounded && !wasGroundedLastFrame)
        {
            if (landingSquatCoroutine != null) StopCoroutine(landingSquatCoroutine);
            landingSquatCoroutine = StartCoroutine(LandingSquat());
        }
        wasGroundedLastFrame = cc.isGrounded;

        // マップ外へ落下し続けるソフトロックを防止（地面の外周には境界がないため）
        if (transform.position.y < FallRecoveryY)
        {
            SnapToGround();
            currentMoveVelocity = Vector3.zero;
        }
    }

    IEnumerator LandingSquat()
    {
        float t = 0f;
        while (t < landingSquatDuration)
        {
            t += Time.deltaTime;
            float phase = t / landingSquatDuration;
            float squat = phase < 0.5f
                ? Mathf.Lerp(1f, landingSquatScale, phase * 2f)
                : Mathf.Lerp(landingSquatScale, 1f, (phase - 0.5f) * 2f);
            transform.localScale = new Vector3(baseLocalScale.x, baseLocalScale.y * squat, baseLocalScale.z);
            yield return null;
        }
        transform.localScale = baseLocalScale;
    }
}
