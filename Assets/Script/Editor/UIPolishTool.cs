using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Herramienta de Editor para ajustar escalado de Canvas, aspecto de imágenes y botones de pausa.
/// </summary>
public static class UIPolishTool
{
    /// <summary>Ajusta CanvasScaler, preserveAspect de cartas y textos de botones en la escena activa.</summary>
    [MenuItem("Tools/Command Grid/Pulir UI (Escena Activa)")]
    public static void PolishCurrentScene()
    {
        int scalersFixed = 0;
        int buttonsRenamed = 0;
        int imagesFixed = 0;

        foreach (CanvasScaler scaler in Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None))
        {
            if (scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize &&
                !Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f))
            {
                scaler.matchWidthOrHeight = 0.5f;
                EditorUtility.SetDirty(scaler);
                scalersFixed++;
            }
        }

        foreach (TMP_Text tmp in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tmp.text != null && tmp.text.Trim().Equals("Elegir Mazo", System.StringComparison.OrdinalIgnoreCase))
            {
                tmp.text = "Crear Mazo";
                EditorUtility.SetDirty(tmp);
                buttonsRenamed++;
            }
        }

        foreach (Image img in Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (img.sprite != null && !img.preserveAspect &&
                (img.gameObject.name.Contains("Art") || img.gameObject.name.Contains("Imagen") || img.gameObject.name.Contains("Card")))
            {
                img.preserveAspect = true;
                EditorUtility.SetDirty(img);
                imagesFixed++;
            }
        }

        int pauseButtonsFixed = FixPauseMenuButtons();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log($"[UIPolishTool] CanvasScalers={scalersFixed}, Botones={buttonsRenamed}, Imagenes={imagesFixed}, Pausa={pauseButtonsFixed}");
    }

    /// <summary>Normaliza tamaño, centrado y fuente de los botones dentro del menú de pausa.</summary>
    [MenuItem("Tools/Command Grid/Ajustar Botones de Pausa")]
    public static int FixPauseMenuButtons()
    {
        int fixedCount = 0;
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string lower = t.name.ToLowerInvariant();
            if (!lower.Contains("pause") && !lower.Contains("pausa"))
                continue;

            VerticalLayoutGroup vlg = t.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.childAlignment = TextAnchor.MiddleCenter;
                vlg.spacing = 16f;
                vlg.childForceExpandWidth = false;
                vlg.childForceExpandHeight = false;
                EditorUtility.SetDirty(vlg);
            }

            foreach (Button btn in t.GetComponentsInChildren<Button>(true))
            {
                RectTransform rt = btn.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.localScale = Vector3.one;
                    if (rt.sizeDelta.x < 180f || rt.sizeDelta.y < 45f)
                        rt.sizeDelta = new Vector2(260f, 60f);
                    EditorUtility.SetDirty(rt);
                }

                TMP_Text label = btn.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.alignment = TextAlignmentOptions.Center;
                    label.enableAutoSizing = true;
                    label.fontSizeMin = 16f;
                    label.fontSizeMax = 30f;
                    EditorUtility.SetDirty(label);
                }
                fixedCount++;
            }
        }
        return fixedCount;
    }
}
