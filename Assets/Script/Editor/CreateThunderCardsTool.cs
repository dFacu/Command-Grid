using UnityEditor;
using UnityEngine;

/// <summary>
/// Herramienta de Editor para generar o actualizar las 10 cartas del elemento Trueno.
/// </summary>
public static class CreateThunderCardsTool
{
    /// <summary>Crea los 10 assets CardSO de Trueno en Assets/Resources/Cards/Trueno.</summary>
    [MenuItem("Tools/Command Grid/Crear Cartas de Trueno")]
    public static void CreateAll()
    {
        const string folder = "Assets/Resources/Cards/Trueno";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder("Assets/Resources/Cards", "Trueno");

        CreateCard(folder, "Disparo Preciso", CardType.Ability, EffectType.Damage, 1, 2, 4, 0,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Común",
            "Hace 2 de daño a un objetivo. Si el objetivo está en el mismo eje (fila o columna) que tu unidad, hace +1 de daño.");

        CreateCard(folder, "Sobrecarga", CardType.Ability, EffectType.Buff, 1, 2, 1, 1,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Común",
            "Tu próxima carta de Flecha o Trueno este turno hace +2 de daño y robas 1 carta.");

        CreateCard(folder, "Flecha Voltaica", CardType.Ability, EffectType.Damage, 2, 2, 4, 0,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Común",
            "Hace 2 de daño al objetivo y aplica Cargado (el próximo golpe de Trueno que reciba hace +2 de daño).");

        CreateCard(folder, "Flecha Perforante", CardType.Ability, EffectType.DamageArea, 3, 2, 4, 0,
            AreaShape.Line3, 1, ZoneEffectType.None, ZoneEffectType.None, "Rara",
            "Línea de 1x4: atraviesa unidades haciendo 2 de daño a todas las unidades enemigas en línea recta (ignora muros de Tierra).");

        CreateCard(folder, "Bobina Oculta", CardType.Tactic, EffectType.Trap, 3, 3, 4, 1,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Rara",
            "Oculta en una casilla vacía. Cuando un rival la pisa, recibe 3 de daño y pierde 1 PC en su próximo turno.");

        CreateCard(folder, "Relámpago Encadenado", CardType.Ability, EffectType.Damage, 3, 3, 3, 0,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Rara",
            "Hace 3 de daño a un objetivo y salta hasta a 2 enemigos cercanos (a 1 o 2 casillas), haciéndoles 2 de daño a cada uno.");

        CreateCard(folder, "Lluvia de Flechas", CardType.Tactic, EffectType.DamageArea, 4, 3, 5, 1,
            AreaShape.Square, 1, ZoneEffectType.None, ZoneEffectType.DamageOnMove, "Épica",
            "Área 2x2: hace 3 de daño a todas las unidades en el área y deja púas por 1 turno (1 de daño extra al moverse ahí).");

        CreateCard(folder, "Disparo de Pararrayos", CardType.Ability, EffectType.Damage, 5, 4, 6, 0,
            AreaShape.Cross, 1, ZoneEffectType.None, ZoneEffectType.None, "Épica",
            "Hace 4 de daño directo al objetivo y al final del turno cae un rayo que hace 2 de daño en cruz (4 casillas adyacentes).");

        CreateCard(folder, "Sentencia del Cielo", CardType.Ability, EffectType.Damage, 6, 6, 99, 1,
            AreaShape.Single, 0, ZoneEffectType.None, ZoneEffectType.None, "Épica",
            "Cualquier casilla: hace 6 de daño a un objetivo. Si estaba Cargado o mojado en Agua, lo deja Aturdido 1 turno.");

        CreateCard(folder, "Tormenta de Arcos", CardType.Ability, EffectType.DamageArea, 8, 4, 99, 0,
            AreaShape.Square, 10, ZoneEffectType.None, ZoneEffectType.None, "Legendaria",
            "Todo el tablero: hace 4 de daño a todos los enemigos y 6 de daño a los que estén en bordes/esquinas o con estado Cargado.");

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("10 cartas de Trueno creadas en " + folder);
    }

    private static void CreateCard(
        string folder, string cardName, CardType type, EffectType effectType,
        int cost, int value, int distance, int duration,
        AreaShape areaShape, int areaSize,
        ZoneEffectType favoredEffect, ZoneEffectType otherEffect,
        string rarity, string description)
    {
        string path = $"{folder}/{cardName}.asset";
        CardSO card = AssetDatabase.LoadAssetAtPath<CardSO>(path);
        if (card == null)
        {
            card = ScriptableObject.CreateInstance<CardSO>();
            AssetDatabase.CreateAsset(card, path);
        }

        card.cardName = cardName;
        card.type = type;
        card.effectType = effectType;
        card.elements = Element.Thunder;
        card.cost = cost;
        card.value = value;
        card.distance = distance;
        card.duration = duration;
        card.areaShape = areaShape;
        card.areaSize = areaSize;
        card.effectForFavoredElement = favoredEffect;
        card.favoredElement = Element.Thunder;
        card.effectForOtherElements = otherEffect;
        card.excludedElement = Element.Thunder;
        card.rarity = rarity;
        card.description = description;

        EditorUtility.SetDirty(card);
    }
}
