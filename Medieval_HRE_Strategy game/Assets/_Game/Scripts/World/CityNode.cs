using UnityEngine;

public class CityNode : MonoBehaviour
{
    public enum GovernmentType
    {
        FreeImperialCity,
        RoyalCapital,
        DucalSeat,
        PrinceBishopric,
        ElectoralArchbishopric,
        MargravialStronghold,
        RoyalFrontierTown,
        DucalFortress,
        ImperialRiverCity,
        TradeCrossroads,
    }

    [Header("Independent City Identity")]
    public string cityName = "Nuremberg";
    public GovernmentType governmentType = GovernmentType.FreeImperialCity;
    public Color borderColor = new Color(0.78f, 0.59f, 0.26f);
    public bool isPlayable = true;

    [Header("Starting Stats")]
    public int population = 3200;
    public int goldTreasury = 750;
    [Range(1, 10)] public int royalStatus = 7;
    [Tooltip("Starts at 1 (Core City). Grows as you expand borders via Superiority, Royal Decree, or Land Purchase.")]
    public int borderTier = 1;
    public string[] localResources = { "Guild Tools", "Iron", "Grain", "Weapons" };

    [Header("Lore & Balance Notes (Optional)")]
    [TextArea(2, 3)] public string proSummary = "Elite guild crafting and central trade crossroads.";
    [TextArea(2, 3)] public string conSummary = "Surrounded by ambitious rivals; needs raw metal imports.";

    [Header("Selection Visual")]
    [SerializeField] private float selectedScaleBoost = 1.15f;

    private Vector3 originalScale;
    private Renderer cityRenderer;
    private MaterialPropertyBlock propBlock;
    private Color originalColor = Color.white;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        originalScale = transform.localScale;
        cityRenderer = GetComponentInChildren<Renderer>();
        propBlock = new MaterialPropertyBlock();

        if (cityRenderer != null &&
            cityRenderer.sharedMaterial != null &&
            cityRenderer.sharedMaterial.HasProperty(BaseColorId))
        {
            originalColor = cityRenderer.sharedMaterial.GetColor(BaseColorId);
        }
    }

    public void SetSelected(bool selected)
    {
        transform.localScale = selected ? originalScale * selectedScaleBoost : originalScale;

        if (cityRenderer != null)
        {
            cityRenderer.GetPropertyBlock(propBlock);
            Color tint = selected ? Color.Lerp(originalColor, Color.white, 0.35f) : originalColor;
            propBlock.SetColor(BaseColorId, tint);
            cityRenderer.SetPropertyBlock(propBlock);
        }
    }

    public string FormatGovernmentTitle()
    {
        return governmentType switch
        {
            GovernmentType.FreeImperialCity => "Free Imperial City",
            GovernmentType.RoyalCapital => "Royal Capital",
            GovernmentType.DucalSeat => "Ducal Seat",
            GovernmentType.DucalFortress => "Ducal Fortress",
            GovernmentType.PrinceBishopric => "Prince-Bishopric",
            GovernmentType.ElectoralArchbishopric => "Electoral Archbishopric",
            GovernmentType.MargravialStronghold => "Margravial Stronghold",
            GovernmentType.RoyalFrontierTown => "Royal Frontier Town",
            GovernmentType.ImperialRiverCity => "Imperial River City",
            GovernmentType.TradeCrossroads => "Trade Crossroads",
            _ => governmentType.ToString()
        };
    }
}