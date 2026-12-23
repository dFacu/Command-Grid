using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tarjeta individual de unidad invocada (componente del Prefab SummonedUnitSlot, para aliados y enemigos).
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

    /// <summary>Actualiza retrato, vida y estados activos de la unidad asociada a este panel lateral.</summary>
    public void Bind(Unit unit, bool isSelected)
    {
        boundUnit = unit;
        if (unit == null) return;

        bool isEnemy = unit.owner != null && unit.owner.ownerType == Owner.AI;
        string cleanName = unit.gameObject.name.Replace("(Clone)", string.Empty).Trim();

        if (backgroundImage != null)
        {
            if (isEnemy)
            {
                backgroundImage.color = new Color(0.20f, 0.09f, 0.11f, 0.94f);
            }
            else
            {
                backgroundImage.color = isSelected
                    ? new Color(0.16f, 0.34f, 0.22f, 0.96f)
                    : new Color(0.09f, 0.10f, 0.15f, 0.92f);
            }
        }

        if (outline != null)
        {
            if (isEnemy)
            {
                outline.effectColor = new Color(0.88f, 0.34f, 0.36f, 0.88f);
            }
            else
            {
                outline.effectColor = isSelected
                    ? new Color(0.45f, 0.96f, 0.55f, 1f)
                    : new Color(0.74f, 0.60f, 0.30f, 0.80f);
            }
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

            Image fillImg = hpFillRect.GetComponent<Image>();
            if (fillImg != null)
            {
                fillImg.color = isEnemy
                    ? new Color(0.88f, 0.30f, 0.34f, 1f)
                    : new Color(0.26f, 0.82f, 0.46f, 1f);
            }
        }

        if (effectsText != null)
            effectsText.text = BuildEffectsSummary(unit);
    }

    /// <summary>Conectado en el OnClick() del Prefab: selecciona aliado o inspecciona enemigo.</summary>
    public void OnSlotClicked()
    {
        if (boundUnit == null || Manager.Instance == null || Manager.Instance.player == null)
            return;

        if (boundUnit.owner != null && boundUnit.owner.ownerType == Owner.AI)
        {
            string cleanName = boundUnit.gameObject.name.Replace("(Clone)", string.Empty).Trim();
            CombatToastUI.Show($"{cleanName}: {boundUnit.health}/{boundUnit.maxHealth} HP · {BuildEffectsSummary(boundUnit)}", false);
            return;
        }

        Manager.Instance.player.SelectUnit(boundUnit);
    }

    /// <summary>Busca el sprite principal visible de la unidad ignorando su sombra del suelo.</summary>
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

    /// <summary>Construye la lista resumida de escudos, mejoras y estados alterados activos.</summary>
    private static string BuildEffectsSummary(Unit u)
    {
        var list = new List<string>();
        if (u.shield > 0) list.Add($"Escudo +{u.shield}");
        if (u.IsBurned) list.Add($"Quemado ({u.burnTurns}t)");
        if (u.isCharged) list.Add("Cargado");
        if (u.isPetrified) list.Add($"Inmóvil ({Mathf.Max(1, u.petrifiedTurns)}t)");
        if (u.isBulwarkProtected) list.Add("Baluarte");
        if (u.isAnchoredThisTurn) list.Add("Firme");
        if (u.hasAscension) list.Add($"Ascenso ({u.ascensionTurnsElapsed}/{u.ascensionMaxTurns})");
        if (u.nextAttackBonusDamage > 0) list.Add($"+{u.nextAttackBonusDamage} Atq");
        if (u.nextThunderBonusDamage > 0) list.Add($"+{u.nextThunderBonusDamage} Trueno");
        return list.Count > 0 ? string.Join(" · ", list) : "Sin efectos";
    }
}
