using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tarjeta individual de unidad invocada (componente del Prefab SummonedUnitSlot).
/// </summary>
public class SummonedUnitSlot : MonoBehaviour
{
    [Header("Referencias visuales")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Outline outline;
    [SerializeField] private Image portraitImage;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private RectTransform hpFillRect;
    [SerializeField] private TextMeshProUGUI effectsText;

    private Unit boundUnit;

    public void Bind(Unit unit, bool isSelected)
    {
        boundUnit = unit;
        if (unit == null) return;

        string cleanName = unit.gameObject.name.Replace("(Clone)", string.Empty).Trim();

        if (backgroundImage != null)
        {
            backgroundImage.color = isSelected
                ? new Color(0.16f, 0.34f, 0.22f, 0.96f)
                : new Color(0.09f, 0.10f, 0.15f, 0.92f);
        }

        if (outline != null)
        {
            outline.effectColor = isSelected
                ? new Color(0.45f, 0.96f, 0.55f, 1f)
                : new Color(0.74f, 0.60f, 0.30f, 0.80f);
        }

        if (portraitImage != null)
        {
            Sprite sp = GetMainUnitSprite(unit);
            portraitImage.sprite = sp;
            portraitImage.color = sp != null ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.5f);
        }

        if (nameText != null)
            nameText.text = $"{cleanName}  {unit.health}/{unit.maxHealth}";

        if (hpFillRect != null)
        {
            float ratio = unit.maxHealth > 0 ? Mathf.Clamp01((float)unit.health / unit.maxHealth) : 0f;
            hpFillRect.anchorMax = new Vector2(ratio, 1f);
        }

        if (effectsText != null)
            effectsText.text = BuildEffectsSummary(unit);
    }

    // Conectado directamente en el OnClick() del Prefab SummonedUnitSlot
    public void OnSlotClicked()
    {
        if (boundUnit == null || Manager.Instance == null || Manager.Instance.player == null)
            return;

        Manager.Instance.player.SelectUnit(boundUnit);
    }

    private static Sprite GetMainUnitSprite(Unit unit)
    {
        SpriteRenderer[] renderers = unit.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null && renderers[i].sortingOrder >= 0 && renderers[i].sprite != null)
                return renderers[i].sprite;
        }
        return null;
    }

    private static string BuildEffectsSummary(Unit u)
    {
        var list = new List<string>();
        if (u.shield > 0) list.Add($"Escudo +{u.shield}");
        if (u.isPetrified) list.Add("Petrificado");
        if (u.isBulwarkProtected) list.Add("Baluarte");
        if (u.hasAscension) list.Add($"Ascenso ({u.ascensionTurnsElapsed}/{u.ascensionMaxTurns})");
        return list.Count > 0 ? string.Join(" · ", list) : "Sin efectos";
    }
}
