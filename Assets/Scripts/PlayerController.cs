using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// シンプルな三人称(見下ろし)プレイヤーコントローラー
/// キノコ音楽ゲーム用 - New Input System 対応
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 5f;
    public float rotateSpeed = 8f;

    [Header("Camera")]
    public Transform cameraTarget;

    private CharacterController cc;
    private Vector3 velocity;
    private float gravity = -15f;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        FixCharacterController();
        DisableExtraColliders();
    }

    void Start()
    {
        // 見た目が素のカプセルのままなら顔を付ける
        EnsureFace();
        SnapToGround();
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

        // center.y=0 だとカプセル下半分が地面より下に食い込み、突き抜けやすい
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

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) h -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) h += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) v -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)   v += 1f;
        }

        Vector3 dir = new Vector3(h, 0, v).normalized;

        if (dir.magnitude > 0.1f)
        {
            float targetAngle = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            float angle = Mathf.LerpAngle(transform.eulerAngles.y, targetAngle, rotateSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0, angle, 0);

            cc.Move(dir * moveSpeed * Time.deltaTime);
        }

        if (cc.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        velocity.y += gravity * Time.deltaTime;
        cc.Move(velocity * Time.deltaTime);
    }
}
