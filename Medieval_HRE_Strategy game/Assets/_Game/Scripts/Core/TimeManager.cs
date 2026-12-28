using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance { get; private set; }

    [Header("Scene References")]
    [Tooltip("Drag your scene's Directional Light here.")]
    [SerializeField] private Light sunLight;
    [Tooltip("Optional later: assign a TextMeshPro UI label on your HUD.")]
    [SerializeField] private TMP_Text hudDateTimeText;

    [Header("Starting Historical Date")]
    [SerializeField] private int year = 1350;
    [SerializeField] private int month = 4; // 1 = Jan, 4 = Apr
    [SerializeField] private int day = 1;
    [Range(0f, 1f)]
    [SerializeField] private float timeOfDay = 0.35f; // 0.25 = 06:00, 0.50 = 12:00, 0.75 = 18:00

    [Header("Cycle & Speed Settings")]
    [Tooltip("Real-world seconds for one full 24-hour day at 1x speed.")]
    [SerializeField] private float dayLengthSecondsAt1x = 90f;
    [SerializeField] private float[] speedPresets = { 1f, 3f, 8f };
    [SerializeField] private bool startPaused = false;

    [Header("Sun & Atmosphere")]
    [SerializeField] private float sunAzimuthY = -35f;
    [SerializeField] private float maxSunIntensity = 1.35f;
    [SerializeField] private bool controlFogColor = true;
    [SerializeField] private Gradient sunColorGradient;
    [SerializeField] private Gradient ambientColorGradient;
    [SerializeField] private Gradient fogColorGradient;

    [Header("Temporary Corner Clock")]
    [SerializeField] private bool showTemporaryClock = true;

    public bool IsPaused { get; private set; }
    public int SpeedIndex { get; private set; }
    public float CurrentSpeedMultiplier => IsPaused ? 0f : speedPresets[SpeedIndex];
    public float TimeOfDay => timeOfDay;

    private static readonly int[] DaysInMonth = { 31, 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31 };
    private static readonly string[] MonthNames = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

    private void Reset()
    {
        SetupDefaultGradients();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Safety fallback if added before Reset populated the gradients
        if (sunColorGradient == null || sunColorGradient.colorKeys.Length < 2)
            SetupDefaultGradients();

        if (sunLight == null)
            sunLight = FindFirstObjectByType<Light>();

        IsPaused = startPaused;
        SpeedIndex = 0;
    }

    private void Start()
    {
        UpdateLighting();
        UpdateClockText();
    }

    private void Update()
    {
        HandleSpeedHotkeys();

        if (!IsPaused && dayLengthSecondsAt1x > 0.01f)
        {
            float delta = (Time.unscaledDeltaTime * speedPresets[SpeedIndex]) / dayLengthSecondsAt1x;
            timeOfDay += delta;

            while (timeOfDay >= 1f)
            {
                timeOfDay -= 1f;
                AdvanceOneDay();
            }
        }

        UpdateLighting();
        UpdateClockText();
    }

    private void HandleSpeedHotkeys()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.spaceKey.wasPressedThisFrame)
            IsPaused = !IsPaused;

        if (kb.digit1Key.wasPressedThisFrame && speedPresets.Length >= 1) { IsPaused = false; SpeedIndex = 0; }
        if (kb.digit2Key.wasPressedThisFrame && speedPresets.Length >= 2) { IsPaused = false; SpeedIndex = 1; }
        if (kb.digit3Key.wasPressedThisFrame && speedPresets.Length >= 3) { IsPaused = false; SpeedIndex = 2; }
    }

    private void AdvanceOneDay()
    {
        day++;
        int maxDays = DaysInMonth[month - 1];
        if (month == 2 && year % 4 == 0) maxDays = 29; // Julian leap year rule for 1350s

        if (day > maxDays)
        {
            day = 1;
            month++;
            if (month > 12)
            {
                month = 1;
                year++;
            }
        }
    }

    private void UpdateLighting()
    {
        // 0.25 (06:00) -> 0 deg horizon, 0.50 (12:00) -> 90 deg overhead, 0.75 (18:00) -> 180 deg horizon
        float sunPitch = (timeOfDay * 360f) - 90f;
        float elevationDeg = Mathf.Sin((timeOfDay - 0.25f) * Mathf.PI * 2f) * 90f;
        float daylightFactor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-8f, 16f, elevationDeg));

        if (sunLight != null)
        {
            sunLight.transform.rotation = Quaternion.Euler(sunPitch, sunAzimuthY, 0f);
            sunLight.color = sunColorGradient.Evaluate(timeOfDay);
            sunLight.intensity = daylightFactor * maxSunIntensity;
        }

        RenderSettings.ambientLight = ambientColorGradient.Evaluate(timeOfDay);

        if (controlFogColor && RenderSettings.fog)
            RenderSettings.fogColor = fogColorGradient.Evaluate(timeOfDay);
    }

    private void UpdateClockText()
    {
        if (hudDateTimeText == null) return;
        hudDateTimeText.text = FormatClockString();
    }

    private string FormatClockString()
    {
        int totalMinutes = Mathf.FloorToInt(timeOfDay * 24f * 60f);
        int hour = (totalMinutes / 60) % 24;
        int minute = totalMinutes % 60;
        string speedLabel = IsPaused ? "PAUSED" : $"{speedPresets[SpeedIndex]:0}x";
        return $"{day} {MonthNames[month - 1]} {year}  |  {hour:00}:{minute:00}  |  {speedLabel}";
    }

    private void OnGUI()
    {
        if (!showTemporaryClock) return;

        GUIStyle boxStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 14,
            alignment = TextAnchor.MiddleCenter
        };
        boxStyle.normal.textColor = new Color(0.96f, 0.91f, 0.78f);

        float width = 270f;
        float height = 44f;
        Rect rect = new Rect(Screen.width - width - 16f, 16f, width, height);
        GUI.Box(rect, $"{FormatClockString()}\nSpace: Pause   1 / 2 / 3: Speed", boxStyle);
    }

    private void SetupDefaultGradients()
    {
        sunColorGradient = new Gradient();
        sunColorGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.35f, 0.42f, 0.65f), 0.00f), // midnight
                new GradientColorKey(new Color(1.00f, 0.58f, 0.32f), 0.25f), // dawn
                new GradientColorKey(new Color(1.00f, 0.96f, 0.88f), 0.50f), // noon
                new GradientColorKey(new Color(1.00f, 0.52f, 0.28f), 0.75f), // dusk
                new GradientColorKey(new Color(0.35f, 0.42f, 0.65f), 1.00f)  // midnight
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );

        // Kept soft blue at night so villages and mountains always stay readable
        ambientColorGradient = new Gradient();
        ambientColorGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.24f, 0.31f, 0.44f), 0.00f),
                new GradientColorKey(new Color(0.55f, 0.44f, 0.42f), 0.25f),
                new GradientColorKey(new Color(0.68f, 0.72f, 0.76f), 0.50f),
                new GradientColorKey(new Color(0.52f, 0.40f, 0.40f), 0.75f),
                new GradientColorKey(new Color(0.24f, 0.31f, 0.44f), 1.00f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );

        fogColorGradient = new Gradient();
        fogColorGradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.14f, 0.19f, 0.28f), 0.00f),
                new GradientColorKey(new Color(0.76f, 0.60f, 0.48f), 0.25f),
                new GradientColorKey(new Color(0.74f, 0.78f, 0.82f), 0.50f),
                new GradientColorKey(new Color(0.68f, 0.48f, 0.42f), 0.75f),
                new GradientColorKey(new Color(0.14f, 0.19f, 0.28f), 1.00f)
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
        );
    }
}
