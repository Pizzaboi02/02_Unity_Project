using UnityEngine;
using UnityEngine.InputSystem;

public class CameraController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to auto-detect the active Terrain.")]
    [SerializeField] private Terrain targetTerrain;
    [Tooltip("Leave empty to auto-detect the child Main Camera.")]
    [SerializeField] private Transform cameraTransform;

    [Header("Panning")]
    [SerializeField] private float panSpeed = 160f;
    [SerializeField] private float sprintMultiplier = 2.2f;
    [SerializeField] private float panSmoothing = 10f;
    [SerializeField] private float dragPanSpeed = 0.85f;
    [SerializeField] private bool enableEdgeScroll = false;
    [SerializeField] private float edgeScrollMargin = 18f;
    [SerializeField] private float edgePadding = 40f;

    [Header("Rotation")]
    [SerializeField] private float keyRotateSpeed = 80f;
    [SerializeField] private float mouseRotateSpeed = 0.22f;
    [SerializeField] private float rotateSmoothing = 12f;

    [Header("Zoom & Tilt (Rooftop View -> Strategic Map)")]
    [SerializeField] private AnimationCurve pitchCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private float closeLookHeightOffset = 8f;
    [SerializeField] private float minZoomDistance = 55f;
    [SerializeField] private float maxZoomDistance = 1250f;
    [SerializeField] private float startingZoomDistance = 240f;
    [SerializeField] private float zoomStepSpeed = 55f;
    [SerializeField] private float zoomSmoothing = 10f;
    [SerializeField] private float minPitchDegrees = 38f;
    [SerializeField] private float maxPitchDegrees = 78f;

    [Header("Terrain Clearance")]
    [SerializeField] private float minGroundClearance = 15f;

    // Ready for your political color map fade-in later (0 = close, 1 = zoomed out)
    public float NormalizedZoom => Mathf.InverseLerp(minZoomDistance, maxZoomDistance, currentZoom);

    private Vector3 targetPosition;
    private float targetYaw;
    private float currentYaw;
    private float targetZoom;
    private float currentZoom;

    private void Start()
    {
        if (targetTerrain == null)
            targetTerrain = Terrain.activeTerrain;

        if (cameraTransform == null)
        {
            Camera childCam = GetComponentInChildren<Camera>();
            if (childCam != null)
                cameraTransform = childCam.transform;
        }

        targetPosition = transform.position;
        targetYaw = transform.eulerAngles.y;
        currentYaw = targetYaw;
        targetZoom = Mathf.Clamp(startingZoomDistance, minZoomDistance, maxZoomDistance);
        currentZoom = targetZoom;

        ClampTargetToTerrain();
        UpdateGroundHeight();
        transform.position = targetPosition;
        ApplyCameraOffset();
    }

    private void Update()
    {
        HandleKeyboardMovement();
        HandleMouseInput();
        HandleRotationKeys();

        ClampTargetToTerrain();
        UpdateGroundHeight();

        transform.position = Vector3.Lerp(transform.position, targetPosition, Time.unscaledDeltaTime * panSmoothing);
        currentYaw = Mathf.LerpAngle(currentYaw, targetYaw, Time.unscaledDeltaTime * rotateSmoothing);
        transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);

        currentZoom = Mathf.Lerp(currentZoom, targetZoom, Time.unscaledDeltaTime * zoomSmoothing);
        ApplyCameraOffset();
    }

    private void HandleKeyboardMovement()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        Vector2 moveInput = Vector2.zero;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;

        if (enableEdgeScroll && Application.isFocused && Mouse.current != null)
        {
            Vector2 mousePos = Mouse.current.position.ReadValue();
            if (mousePos.x >= 0f && mousePos.x <= Screen.width &&
                mousePos.y >= 0f && mousePos.y <= Screen.height)
            {
                if (mousePos.x <= edgeScrollMargin) moveInput.x -= 1f;
                else if (mousePos.x >= Screen.width - edgeScrollMargin) moveInput.x += 1f;

                if (mousePos.y <= edgeScrollMargin) moveInput.y -= 1f;
                else if (mousePos.y >= Screen.height - edgeScrollMargin) moveInput.y += 1f;
            }
        }

        if (moveInput.sqrMagnitude > 0.001f)
        {
            moveInput.Normalize();
            float speed = panSpeed * (kb.leftShiftKey.isPressed ? sprintMultiplier : 1f);
            float zoomScale = Mathf.Lerp(0.45f, 1.85f, NormalizedZoom);

            Vector3 forward = Quaternion.Euler(0f, currentYaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, currentYaw, 0f) * Vector3.right;
            targetPosition += (forward * moveInput.y + right * moveInput.x) * (speed * zoomScale * Time.unscaledDeltaTime);
        }
    }

    private void HandleRotationKeys()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        float turn = 0f;
        if (kb.qKey.isPressed) turn += 1f;
        if (kb.eKey.isPressed) turn -= 1f;

        targetYaw += turn * keyRotateSpeed * Time.unscaledDeltaTime;
    }

    private void HandleMouseInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        // Handles both Windows scroll-wheel clicks and smoother Mac trackpad deltas
        float rawScroll = mouse.scroll.ReadValue().y;
        if (Mathf.Abs(rawScroll) > 0.01f)
        {
            float normalizedScroll = Mathf.Abs(rawScroll) > 10f ? rawScroll / 120f : rawScroll * 0.25f;
            targetZoom = Mathf.Clamp(targetZoom - normalizedScroll * zoomStepSpeed, minZoomDistance, maxZoomDistance);
        }

        // Middle-mouse drag to pan (Mac trackpad users can just use WASD / Arrow keys)
        if (mouse.middleButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            float zoomScale = Mathf.Lerp(0.5f, 2.2f, NormalizedZoom);
            Vector3 forward = Quaternion.Euler(0f, currentYaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, currentYaw, 0f) * Vector3.right;
            targetPosition -= (right * delta.x + forward * delta.y) * (dragPanSpeed * zoomScale);
        }

        // Right-mouse drag to rotate (or Q / E on a Mac trackpad)
        if (mouse.rightButton.isPressed)
        {
            Vector2 delta = mouse.delta.ReadValue();
            targetYaw += delta.x * mouseRotateSpeed;
        }
    }

    private void ClampTargetToTerrain()
    {
        if (targetTerrain == null) return;

        Vector3 tPos = targetTerrain.transform.position;
        Vector3 tSize = targetTerrain.terrainData.size;

        targetPosition.x = Mathf.Clamp(targetPosition.x, tPos.x + edgePadding, tPos.x + tSize.x - edgePadding);
        targetPosition.z = Mathf.Clamp(targetPosition.z, tPos.z + edgePadding, tPos.z + tSize.z - edgePadding);
    }

    private void UpdateGroundHeight()
    {
        if (targetTerrain == null) return;
        targetPosition.y = targetTerrain.SampleHeight(targetPosition) + targetTerrain.transform.position.y;
    }

    private void ApplyCameraOffset()
    {
        if (cameraTransform == null) return;

        // Use the curve so close-up stays low/scenic and far-out snaps smoothly to god view
        float curvedZoom = pitchCurve.Evaluate(NormalizedZoom);
        float pitch = Mathf.Lerp(minPitchDegrees, maxPitchDegrees, curvedZoom);

        // Aims slightly above ground (rooftop level) when zoomed in so you see further out
        float lookOffsetY = Mathf.Lerp(closeLookHeightOffset, 0f, curvedZoom);

        Quaternion tilt = Quaternion.Euler(pitch, 0f, 0f);
        cameraTransform.localPosition = new Vector3(0f, lookOffsetY, 0f) + (tilt * new Vector3(0f, 0f, -currentZoom));
        cameraTransform.localRotation = tilt;

        if (targetTerrain != null)
        {
            float camGroundY = targetTerrain.SampleHeight(cameraTransform.position) + targetTerrain.transform.position.y;
            if (cameraTransform.position.y < camGroundY + minGroundClearance)
            {
            Vector3 safePos = cameraTransform.position;
            safePos.y = camGroundY + minGroundClearance;
            cameraTransform.position = safePos;
            }
        }
    }
}