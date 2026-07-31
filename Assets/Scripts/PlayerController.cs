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

    [Header("Jump / Landing (リアリティUP)")]
    public float jumpHeight = 1.4f;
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
            jumpPressed  = keyboard.spaceKey.wasPressedThisFrame;
        }

        Vector3 inputDir = new Vector3(h, 0, v).normalized;

        // 走り/歩き切り替え（Shift・リアリティUP）
        isRunning = shiftHeld && inputDir.magnitude > 0.1f;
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

        // ジャンプ
        if (jumpPressed && cc.isGrounded)
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);

        // 重力
        if (cc.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        cc.Move(velocity * Time.deltaTime);

        // 着地アニメーション（スクワット・リアリティUP）
        if (cc.isGrounded && !wasGroundedLastFrame)
            StartCoroutine(LandingSquat());
        wasGroundedLastFrame = cc.isGrounded;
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
