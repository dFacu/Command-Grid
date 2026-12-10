using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Actualiza la barra mundial de vida, escudo y badges tácticos configurados en el prefab de la unidad.
/// </summary>
public class UnitWorldHUD : MonoBehaviour
{
    [SerializeField] private Unit unit;
    [SerializeField] private Transform hudRoot;
    [SerializeField] private Image hpFillImage;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private GameObject shieldBadge;
    [SerializeField] private TextMeshProUGUI shieldText;

    [Header("Indicadores tácticos (Fase 2.3)")]
    [SerializeField] private Image frameBorderImage;
    [SerializeField] private Image elementBadgeBg;
    [SerializeField] private TextMeshProUGUI elementText;
    [SerializeField] private Image moveDotImage;
    [SerializeField] private GameObject petrifiedBadge;
    [SerializeField] private TextMeshProUGUI petrifiedText;

    private Camera mainCamera;

    private void Awake()
    {
        if (unit == null)
            unit = GetComponent<Unit>();

        mainCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (unit == null)
            return;

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (hudRoot != null && mainCamera != null)
        {
            hudRoot.rotation = mainCamera.transform.rotation;
        }

        UpdateHealthAndShield();
        UpdateTacticalBadges();
    }

    private void UpdateHealthAndShield()
    {
        bool isPlayer = unit.owner == null || unit.owner.ownerType == Owner.Player;

        if (hpFillImage != null && unit.maxHealth > 0)
        {
            hpFillImage.fillAmount = Mathf.Clamp01((float)unit.health / unit.maxHealth);
            hpFillImage.color = isPlayer
                ? new Color(0.25f, 0.84f, 0.48f, 1f)
                : new Color(0.88f, 0.31f, 0.37f, 1f);
        }

        if (frameBorderImage != null)
        {
            frameBorderImage.color = isPlayer
                ? new Color(0.32f, 0.78f, 0.56f, 0.95f)
                : new Color(0.86f, 0.32f, 0.36f, 0.95f);
        }

        if (hpText != null)
        {
            hpText.text = unit.health.ToString();
        }

        if (shieldBadge != null)
        {
            bool hasShield = unit.shield > 0;
            shieldBadge.SetActive(hasShield);
            if (hasShield && shieldText != null)
                shieldText.text = unit.shield.ToString();
        }
    }

    private void UpdateTacticalBadges()
    {
        if (elementBadgeBg != null && elementText != null)
        {
            GetElementStyle(unit.HasElement, out string symbol, out Color bgColor);
            elementBadgeBg.color = bgColor;
            elementText.text = symbol;
        }

        if (moveDotImage != null)
        {
            bool canMove = !unit.hasMovedThisTurn && unit.CanAct();
            moveDotImage.color = canMove
                ? new Color(0.28f, 0.92f, 0.62f, 1f)
                : new Color(0.34f, 0.36f, 0.40f, 0.80f);
        }

        if (petrifiedBadge != null)
        {
            Image badgeBg = petrifiedBadge.GetComponent<Image>();

            if (unit.isBulwarkProtected)
            {
                petrifiedBadge.SetActive(true);
                if (badgeBg != null) badgeBg.color = new Color(0.72f, 0.58f, 0.24f, 0.96f);
                if (petrifiedText != null) petrifiedText.text = $"B{Mathf.Max(1, unit.bulwarkTurnsRemaining)}";
            }
            else if (unit.isPetrified)
            {
                petrifiedBadge.SetActive(true);
                if (badgeBg != null) badgeBg.color = new Color(0.32f, 0.36f, 0.42f, 0.96f);
                if (petrifiedText != null) petrifiedText.text = $"P{Mathf.Max(1, unit.petrifiedTurns)}";
            }
            else if (unit.hasAscension)
            {
                petrifiedBadge.SetActive(true);
                if (badgeBg != null) badgeBg.color = new Color(0.76f, 0.26f, 0.16f, 0.96f);
                if (petrifiedText != null) petrifiedText.text = $"+{unit.GetAscensionDamageBonus()}";
            }
            else
            {
                petrifiedBadge.SetActive(false);
            }
        }
    }

    private static void GetElementStyle(Element element, out string symbol, out Color color)
    {
        switch (element)
        {
            case Element.Fire:
                symbol = "F";
                color = new Color(0.85f, 0.31f, 0.21f, 0.96f);
                break;
            case Element.Water:
                symbol = "A";
                color = new Color(0.22f, 0.55f, 0.89f, 0.96f);
                break;
            case Element.Earth:
                symbol = "T";
                color = new Color(0.72f, 0.54f, 0.25f, 0.96f);
                break;
            case Element.Air:
                symbol = "V";
                color = new Color(0.26f, 0.72f, 0.66f, 0.96f);
                break;
            case Element.All:
                symbol = "*";
                color = new Color(0.84f, 0.66f, 0.24f, 0.96f);
                break;
            default:
                symbol = "-";
                color = new Color(0.38f, 0.38f, 0.42f, 0.92f);
                break;
        }
    }
}
