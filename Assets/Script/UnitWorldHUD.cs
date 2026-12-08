using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Actualiza la barra mundial de vida y escudo configurada en el prefab de la unidad.
/// </summary>
public class UnitWorldHUD : MonoBehaviour
{
    [SerializeField] private Unit unit;
    [SerializeField] private Transform hudRoot;
    [SerializeField] private Image hpFillImage;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private GameObject shieldBadge;
    [SerializeField] private TextMeshProUGUI shieldText;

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
    }

    private void UpdateHealthAndShield()
    {
        if (hpFillImage != null && unit.maxHealth > 0)
        {
            hpFillImage.fillAmount = Mathf.Clamp01((float)unit.health / unit.maxHealth);

            bool isPlayer = unit.owner == null || unit.owner.ownerType == Owner.Player;
            hpFillImage.color = isPlayer
                ? new Color(0.25f, 0.84f, 0.48f, 1f)
                : new Color(0.88f, 0.31f, 0.37f, 1f);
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
}
