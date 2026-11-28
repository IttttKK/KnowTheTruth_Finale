using UnityEngine;

// กล้องตามตัวละครสำหรับเกม top-down: วางบน Main Camera แล้วใช้ได้เลย
//  - ตามผู้เล่นแบบนุ่มนวล (SmoothDamp) โดยคงมุมและระยะห่างตามที่จัดกล้องไว้ในซีน
//  - เลื่อนกล้องไปทางเมาส์เล็กน้อย (look-ahead) เพราะเกมนี้เล็งด้วยเมาส์ จะเห็นศัตรูด้านที่เล็งชัดขึ้น
//  - ซูมด้วยล้อเมาส์ (จำกัดช่วง)
//  - จำกัดขอบเขตกล้อง (ไม่บังคับ)
//  - สั่นกล้อง: CameraFollow.Shake(ความแรง, ระยะเวลา) เรียกจากที่ไหนก็ได้ ไม่มีกล้องก็ไม่ error
[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [Header("Target")]
    [Tooltip("ไม่ใส่ = หา Player ในซีนให้อัตโนมัติ")]
    [SerializeField] private Transform target;

    [Header("Position")]
    [Tooltip("เปิด = ใช้ตำแหน่ง/มุมที่จัดกล้องไว้ในซีนเป็นระยะห่างจากตัวละคร (แนะนำ)")]
    [SerializeField] private bool useSceneOffset = true;
    [Tooltip("ใช้เมื่อปิด Use Scene Offset: ระยะห่างจากตัวละคร")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 12f, -8f);
    [SerializeField, Min(0f)] private float smoothTime = 0.15f;
    [Tooltip("ถ้ากล้องห่างจากจุดที่ควรอยู่เกินระยะนี้ (เช่น ตอนเกิดใหม่ที่ checkpoint) จะวาร์ปตามทันที")]
    [SerializeField] private float snapDistance = 15f;

    [Header("Look Ahead — เลื่อนกล้องไปทางเมาส์")]
    [SerializeField] private bool enableLookAhead = true;
    [Tooltip("เมาส์อยู่ห่างจากกลางจอ (หน่วยโลก) เท่าไร กล้องเลื่อนตามกี่เปอร์เซ็นต์")]
    [SerializeField, Range(0f, 1f)] private float lookAheadFactor = 0.3f;
    [SerializeField] private float maxLookAhead = 3f;
    [SerializeField] private float lookAheadSharpness = 6f;

    [Header("Zoom (ล้อเมาส์)")]
    [SerializeField] private bool enableZoom = true;
    [SerializeField] private float zoomSpeed = 0.1f;
    [SerializeField] private float minZoom = 0.6f;   // < 1 = ซูมเข้า
    [SerializeField] private float maxZoom = 1.5f;   // > 1 = ซูมออก
    [SerializeField] private float zoomSharpness = 8f;

    [Header("Bounds (ไม่บังคับ) — จำกัดตำแหน่งกล้องแกน X/Z")]
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 boundsMin = new Vector2(-50f, -50f);
    [SerializeField] private Vector2 boundsMax = new Vector2(50f, 50f);

    private Camera cam;
    private Vector3 basePosition;   // ตำแหน่งกล้องก่อนบวกแรงสั่น (ใช้สำหรับ smoothing)
    private Vector3 velocity;
    private Vector3 lookAhead;
    private float zoom = 1f;
    private float targetZoom = 1f;
    private float baseOrthoSize;
    private bool initialized;

    // shake
    private float shakeIntensity;
    private float shakeDuration;
    private float shakeTimeLeft;

    private void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        baseOrthoSize = cam.orthographicSize;
        basePosition = transform.position;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Public API ----------

    public static void Shake(float intensity = 0.2f, float duration = 0.2f)
    {
        if (Instance != null) Instance.StartShake(intensity, duration);
    }

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        initialized = false;
    }

    // ---------- Internals ----------

    private void FindTarget()
    {
        Player player = FindFirstObjectByType<Player>();
        if (player != null) target = player.transform;
    }

    private bool EnsureInitialized()
    {
        if (target == null) FindTarget();
        if (target == null) return false;

        if (!initialized)
        {
            if (useSceneOffset) offset = transform.position - target.position;
            basePosition = transform.position;
            velocity = Vector3.zero;
            initialized = true;
        }
        return true;
    }

    private void LateUpdate()
    {
        if (!EnsureInitialized()) return;

        bool modalOpen = GameManager.Instance != null && GameManager.Instance.IsModalOpen;
        float deltaTime = Time.deltaTime;

        // --- Zoom ---
        if (enableZoom && !modalOpen)
        {
            targetZoom = Mathf.Clamp(targetZoom - Input.mouseScrollDelta.y * zoomSpeed, minZoom, maxZoom);
        }
        zoom = Mathf.Lerp(zoom, targetZoom, 1f - Mathf.Exp(-zoomSharpness * deltaTime));
        if (cam.orthographic)
        {
            cam.orthographicSize = baseOrthoSize * zoom;
        }

        // --- Look ahead ---
        Vector3 lookAheadTarget = modalOpen ? Vector3.zero : ComputeLookAheadTarget();
        lookAhead = Vector3.Lerp(lookAhead, lookAheadTarget, 1f - Mathf.Exp(-lookAheadSharpness * deltaTime));

        // --- Follow ---
        Vector3 zoomedOffset = cam.orthographic ? offset : offset * zoom;
        Vector3 desired = target.position + lookAhead + zoomedOffset;

        if (useBounds)
        {
            desired.x = Mathf.Clamp(desired.x, boundsMin.x, boundsMax.x);
            desired.z = Mathf.Clamp(desired.z, boundsMin.y, boundsMax.y);
        }

        if ((desired - basePosition).sqrMagnitude > snapDistance * snapDistance)
        {
            basePosition = desired; // ผู้เล่นถูกวาร์ป: ตามทันที ไม่ให้กล้องไหลข้ามฉาก
            velocity = Vector3.zero;
        }
        else
        {
            basePosition = Vector3.SmoothDamp(basePosition, desired, ref velocity, smoothTime);
        }

        // --- Shake (บวกทับหลัง smoothing ไม่ให้สะสม) ---
        Vector3 shakeOffset = Vector3.zero;
        if (shakeTimeLeft > 0f)
        {
            shakeTimeLeft -= deltaTime;
            float fade = Mathf.Clamp01(shakeTimeLeft / shakeDuration);
            shakeOffset = Random.insideUnitSphere * shakeIntensity * fade;
        }

        transform.position = basePosition + shakeOffset;
    }

    // วัดจาก "ตำแหน่งเมาส์เทียบกลางจอ" บนพื้น ไม่ใช่เทียบตัวผู้เล่นโดยตรง
    // เพราะถ้าวัดเทียบตัวผู้เล่น กล้องที่เลื่อนไปจะทำให้จุดใต้เมาส์ไกลขึ้นเรื่อยๆ จนกล้องไหลไปสุด
    private Vector3 ComputeLookAheadTarget()
    {
        if (!enableLookAhead) return Vector3.zero;

        Plane ground = new Plane(Vector3.up, new Vector3(0f, target.position.y, 0f));
        Ray mouseRay = cam.ScreenPointToRay(Input.mousePosition);
        Ray centerRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (!ground.Raycast(mouseRay, out float mouseEnter) || !ground.Raycast(centerRay, out float centerEnter))
        {
            return Vector3.zero;
        }

        Vector3 delta = mouseRay.GetPoint(mouseEnter) - centerRay.GetPoint(centerEnter);
        delta.y = 0f;
        return Vector3.ClampMagnitude(delta * lookAheadFactor, maxLookAhead);
    }

    private void StartShake(float intensity, float duration)
    {
        // ไม่ให้แรงสั่นเบาๆ ทับแรงสั่นที่ยังเหลืออยู่มากกว่า
        float remaining = shakeDuration > 0f ? shakeIntensity * Mathf.Clamp01(shakeTimeLeft / shakeDuration) : 0f;
        if (intensity < remaining) return;

        shakeIntensity = intensity;
        shakeDuration = Mathf.Max(0.01f, duration);
        shakeTimeLeft = shakeDuration;
    }
}
