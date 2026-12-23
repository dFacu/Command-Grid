using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Construye el panel selector de modos clonando exactamente los sprites, marcos, colores y fuente del Menú Principal.
/// </summary>
public static class ModeSelectorSetupTool
{
    private static readonly Color ScrimColor = new Color(0.03f, 0.02f, 0.04f, 0.84f);
    private static readonly Color ModalBgColor = new Color(0.08f, 0.07f, 0.09f, 0.96f);
    private static readonly Color GoldFrameColor = new Color(0.86f, 0.71f, 0.42f, 1f);
    private static readonly Color BannerBgColor = new Color(0.16f, 0.12f, 0.12f, 0.98f);
    private static readonly Color BannerFrameColor = new Color(0.92f, 0.76f, 0.44f, 1f);
    private static readonly Color SectionBgColor = new Color(0.13f, 0.10f, 0.11f, 0.96f);
    private static readonly Color GoldTitleColor = new Color(0.96f, 0.83f, 0.48f, 1f);
    private static readonly Color CreamSubtitleColor = new Color(0.84f, 0.78f, 0.66f, 0.95f);
    private static readonly Color ButtonTextColor = new Color(0.97f, 0.93f, 0.84f, 1f);
    private static readonly Color ButtonFrameColor = new Color(0.90f, 0.78f, 0.52f, 0.95f);

    private static readonly Color CrimsonButtonColor = new Color(0.66f, 0.25f, 0.20f, 1f);
    private static readonly Color SteelBlueButtonColor = new Color(0.24f, 0.34f, 0.48f, 1f);
    private static readonly Color SlateButtonColor = new Color(0.22f, 0.18f, 0.19f, 1f);

    /// <summary>Genera y conecta el panel ModeSelectorPanel en la escena del Menú Principal.</summary>
    [MenuItem("Tools/Command Grid/Configurar Selector de Modos")]
    public static void Setup()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[ModeSelectorSetupTool] No se encontró un Canvas en la escena activa.");
            return;
        }

        Transform mainMenuTransform = canvas.transform.Find("MainMenuPanel");
        GameObject mainMenuPanel = mainMenuTransform != null ? mainMenuTransform.gameObject : null;
        MainMenuController mainMenuController = Object.FindFirstObjectByType<MainMenuController>();

        // Extraer los sprites y la fuente exactos del menú principal.
        Sprite bigBgSprite = GetSprite(canvas.transform, "MainMenuPanel");
        Sprite bigFrameSprite = GetSprite(canvas.transform, "MainMenuPanel/Frame");
        Sprite midBgSprite = GetSprite(canvas.transform, "MainMenuPanel/TitleBanner");
        Sprite midFrameSprite = GetSprite(canvas.transform, "MainMenuPanel/TitleBanner/Frame");
        Sprite btnSprite = GetSprite(canvas.transform, "MainMenuPanel/PlayButton");
        Sprite btnFrameSprite = GetSprite(canvas.transform, "MainMenuPanel/PlayButton/Frame");

        TMP_FontAsset menuFont = null;
        Transform playTextTr = canvas.transform.Find("MainMenuPanel/PlayButton/Text (TMP)");
        if (playTextTr != null && playTextTr.GetComponent<TMP_Text>() != null)
            menuFont = playTextTr.GetComponent<TMP_Text>().font;

        // Eliminar versión anterior del panel si existe.
        Transform existing = canvas.transform.Find("ModeSelectorPanel");
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);

        // 1. Fondo oscurecido a pantalla completa.
        GameObject panel = new GameObject("ModeSelectorPanel", typeof(RectTransform), typeof(Image), typeof(ModeSelectorUI));
        panel.transform.SetParent(canvas.transform, false);
        StretchFull(panel.GetComponent<RectTransform>());
        panel.GetComponent<Image>().color = ScrimColor;

        // Asegurar que quede por encima del menú pero debajo del FadeOverlay si existe.
        Transform fadeOverlay = canvas.transform.Find("FadeOverlay");
        if (fadeOverlay != null)
            panel.transform.SetSiblingIndex(fadeOverlay.GetSiblingIndex());

        // 2. Caja central grande para celular con el fondo y marco dorado del menú.
        GameObject modalBox = new GameObject("ModalBox", typeof(RectTransform), typeof(Image));
        modalBox.transform.SetParent(panel.transform, false);
        RectTransform boxRt = modalBox.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.anchoredPosition = Vector2.zero;
        boxRt.sizeDelta = new Vector2(980f, 880f);

        Image boxImg = modalBox.GetComponent<Image>();
        boxImg.sprite = bigBgSprite;
        boxImg.color = ModalBgColor;

        CreateFrameOverlay(modalBox.transform, "BorderFrame", bigFrameSprite, GoldFrameColor);

        // Registrar ModalBox en ResponsiveCanvasAdapter para que se adapte automáticamente en celular y PC.
        ResponsiveCanvasAdapter adapter = canvas.GetComponent<ResponsiveCanvasAdapter>();
        if (adapter != null)
        {
            SerializedObject adapterSo = new SerializedObject(adapter);
            SerializedProperty autoFitProp = adapterSo.FindProperty("autoFitPanels");
            if (autoFitProp != null && autoFitProp.isArray)
            {
                // Limpiar referencias nulas previas y agregar el nuevo ModalBox.
                for (int i = autoFitProp.arraySize - 1; i >= 0; i--)
                {
                    if (autoFitProp.GetArrayElementAtIndex(i).objectReferenceValue == null)
                        autoFitProp.DeleteArrayElementAtIndex(i);
                }
                int idx = autoFitProp.arraySize;
                autoFitProp.InsertArrayElementAtIndex(idx);
                autoFitProp.GetArrayElementAtIndex(idx).objectReferenceValue = boxRt;
                adapterSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // 3. Banner superior idéntico al TitleBanner del menú principal.
        GameObject titleBanner = new GameObject("TitleBanner", typeof(RectTransform), typeof(Image));
        titleBanner.transform.SetParent(modalBox.transform, false);
        RectTransform bannerRt = titleBanner.GetComponent<RectTransform>();
        bannerRt.anchoredPosition = new Vector2(0f, 326f);
        bannerRt.sizeDelta = new Vector2(760f, 136f);
        Image bannerImg = titleBanner.GetComponent<Image>();
        bannerImg.sprite = midBgSprite;
        bannerImg.color = BannerBgColor;

        CreateFrameOverlay(titleBanner.transform, "Frame", midFrameSprite, BannerFrameColor);

        TMP_Text titleTmp = CreateStyledLabel(titleBanner.transform, "Title", "MODOS DE JUEGO", 48, GoldTitleColor, menuFont, new Vector2(0f, 15f), new Vector2(700f, 64f));
        Outline titleOutline = titleTmp.gameObject.AddComponent<Outline>();
        titleOutline.effectColor = new Color(0.05f, 0.03f, 0.02f, 0.90f);
        titleOutline.effectDistance = new Vector2(2f, -2f);

        CreateStyledLabel(titleBanner.transform, "Subtitle", "SELECCIONÁ TU BATALLA", 21, CreamSubtitleColor, menuFont, new Vector2(0f, -34f), new Vector2(680f, 30f));

        // 4. Sección destacada: Batalla en la Torre + 4 botones táctiles de dificultad.
        GameObject towerSection = new GameObject("TowerSection", typeof(RectTransform), typeof(Image));
        towerSection.transform.SetParent(modalBox.transform, false);
        RectTransform towerSecRt = towerSection.GetComponent<RectTransform>();
        towerSecRt.anchoredPosition = new Vector2(0f, 52f);
        towerSecRt.sizeDelta = new Vector2(850f, 356f);
        Image towerSecImg = towerSection.GetComponent<Image>();
        towerSecImg.sprite = midBgSprite;
        towerSecImg.color = SectionBgColor;

        CreateFrameOverlay(towerSection.transform, "Frame", midFrameSprite, new Color(0.86f, 0.71f, 0.42f, 0.85f));

        CreateStyledLabel(towerSection.transform, "SectionTitle", "BATALLA EN LA TORRE", 32, GoldTitleColor, menuFont, new Vector2(0f, 130f), new Vector2(760f, 44f));
        TMP_Text bestText = CreateStyledLabel(towerSection.transform, "BestFloorText", "Mejor marca en Fácil: Piso 0", 23, CreamSubtitleColor, menuFont, new Vector2(0f, 88f), new Vector2(760f, 34f));

        // Fila de 4 botones táctiles grandes para elegir dificultad cómodamente en celular.
        string[] diffNames = { "Fácil", "Medio", "Difícil", "Hardcore" };
        Button[] diffButtons = new Button[4];
        Image[] diffFrames = new Image[4];
        float startX = -285f;
        float stepX = 190f;

        for (int i = 0; i < 4; i++)
        {
            Color bg = i == 0 ? new Color(0.55f, 0.22f, 0.18f, 1f) : new Color(0.16f, 0.13f, 0.15f, 1f);
            Color fr = i == 0 ? new Color(1f, 0.86f, 0.42f, 1f) : new Color(0.58f, 0.48f, 0.34f, 0.72f);
            diffButtons[i] = CreateMenuButton(
                towerSection.transform,
                $"DifficultyBtn_{i}",
                diffNames[i],
                new Vector2(startX + i * stepX, 14f),
                new Vector2(176f, 76f),
                26,
                bg,
                fr,
                btnSprite,
                btnFrameSprite,
                menuFont,
                out diffFrames[i]);
        }

        Button towerBtn = CreateMenuButton(
            towerSection.transform,
            "TowerButton",
            "Entrar a la Torre",
            new Vector2(0f, -104f),
            new Vector2(540f, 104f),
            38,
            CrimsonButtonColor,
            ButtonFrameColor,
            btnSprite,
            btnFrameSprite,
            menuFont,
            out _);

        // 5. Botón de Partida Rápida con el mismo estilo azul acero de los botones del menú.
        Button quickBtn = CreateMenuButton(
            modalBox.transform,
            "QuickMatchButton",
            "Partida Rápida",
            new Vector2(0f, -206f),
            new Vector2(540f, 104f),
            38,
            SteelBlueButtonColor,
            ButtonFrameColor,
            btnSprite,
            btnFrameSprite,
            menuFont,
            out _);

        // 6. Botón Volver con el mismo estilo oscuro del botón Salir/Cerrar del menú.
        Button closeBtn = CreateMenuButton(
            modalBox.transform,
            "CloseButton",
            "Volver",
            new Vector2(0f, -338f),
            new Vector2(340f, 86f),
            32,
            SlateButtonColor,
            ButtonFrameColor,
            btnSprite,
            btnFrameSprite,
            menuFont,
            out _);

        // 7. Serializar referencias en ModeSelectorUI.
        ModeSelectorUI ui = panel.GetComponent<ModeSelectorUI>();
        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("panelRoot").objectReferenceValue = panel;
        so.FindProperty("mainMenuPanel").objectReferenceValue = mainMenuPanel;
        so.FindProperty("mainMenuController").objectReferenceValue = mainMenuController;
        so.FindProperty("gameSceneName").stringValue = "SampleScene";
        so.FindProperty("quickMatchButton").objectReferenceValue = quickBtn;
        so.FindProperty("towerButton").objectReferenceValue = towerBtn;
        so.FindProperty("closeButton").objectReferenceValue = closeBtn;
        so.FindProperty("bestFloorText").objectReferenceValue = bestText;

        SerializedProperty diffBtnsProp = so.FindProperty("difficultyButtons");
        diffBtnsProp.ClearArray();
        for (int i = 0; i < diffButtons.Length; i++)
        {
            diffBtnsProp.InsertArrayElementAtIndex(i);
            diffBtnsProp.GetArrayElementAtIndex(i).objectReferenceValue = diffButtons[i];
        }

        SerializedProperty diffFramesProp = so.FindProperty("difficultyFrames");
        diffFramesProp.ClearArray();
        for (int i = 0; i < diffFrames.Length; i++)
        {
            diffFramesProp.InsertArrayElementAtIndex(i);
            diffFramesProp.GetArrayElementAtIndex(i).objectReferenceValue = diffFrames[i];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        panel.SetActive(false);

        // 8. Conectar PlayButton ("Jugar Partida") al selector de modos.
        Transform playBtnTr = canvas.transform.Find("MainMenuPanel/PlayButton");
        if (playBtnTr != null && playBtnTr.GetComponent<Button>() != null)
        {
            Button playBtn = playBtnTr.GetComponent<Button>();
            while (playBtn.onClick.GetPersistentEventCount() > 0)
                UnityEventTools.RemovePersistentListener(playBtn.onClick, 0);

            UnityEventTools.AddPersistentListener(playBtn.onClick, ui.Open);
            EditorUtility.SetDirty(playBtn);
        }

        // Asegurar que el botón de mazo diga "Crear Mazo".
        Transform chooseTxtTr = canvas.transform.Find("MainMenuPanel/ChooseDeckButton/Text (TMP)");
        if (chooseTxtTr != null && chooseTxtTr.GetComponent<TMP_Text>() != null)
        {
            TMP_Text chooseTmp = chooseTxtTr.GetComponent<TMP_Text>();
            if (chooseTmp.text != "Crear Mazo")
            {
                chooseTmp.text = "Crear Mazo";
                EditorUtility.SetDirty(chooseTmp);
            }
        }

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        EditorSceneManager.SaveOpenScenes();
        Debug.Log("[ModeSelectorSetupTool] Selector de modos creado con el estilo nativo del Menú Principal y escena guardada.");
    }

    /// <summary>Obtiene el Sprite del componente Image en la ruta relativa indicada.</summary>
    private static Sprite GetSprite(Transform root, string relativePath)
    {
        Transform t = root.Find(relativePath);
        if (t == null) return null;
        Image img = t.GetComponent<Image>();
        return img != null ? img.sprite : null;
    }

    /// <summary>Estira un RectTransform para cubrir todo su contenedor padre.</summary>
    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    /// <summary>Crea un marco decorativo superpuesto igual a los Frame del menú principal.</summary>
    private static Image CreateFrameOverlay(Transform parent, string name, Sprite frameSprite, Color color)
    {
        GameObject frame = new GameObject(name, typeof(RectTransform), typeof(Image));
        frame.transform.SetParent(parent, false);
        StretchFull(frame.GetComponent<RectTransform>());
        Image img = frame.GetComponent<Image>();
        img.sprite = frameSprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    /// <summary>Crea un texto TMP con la tipografía y estilo en negrita del menú principal.</summary>
    private static TMP_Text CreateStyledLabel(Transform parent, string name, string text, float fontSize, Color color, TMP_FontAsset font, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        if (font != null) tmp.font = font;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.raycastTarget = false;
        return tmp;
    }

    /// <summary>Crea un botón completo con fondo button_ready_on, marco dorado button_frame y texto centrado.</summary>
    private static Button CreateMenuButton(
        Transform parent,
        string name,
        string label,
        Vector2 pos,
        Vector2 size,
        float fontSize,
        Color bgColor,
        Color frameColor,
        Sprite btnSprite,
        Sprite btnFrameSprite,
        TMP_FontAsset font,
        out Image frameImg)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.sprite = btnSprite;
        img.color = bgColor;

        frameImg = CreateFrameOverlay(go.transform, "Frame", btnFrameSprite, frameColor);

        GameObject txtGo = new GameObject("Text (TMP)", typeof(RectTransform), typeof(TextMeshProUGUI));
        txtGo.transform.SetParent(go.transform, false);
        RectTransform trt = txtGo.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12f, 4f);
        trt.offsetMax = new Vector2(-12f, -4f);

        TextMeshProUGUI tmp = txtGo.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        if (font != null) tmp.font = font;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = ButtonTextColor;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 18f;
        tmp.fontSizeMax = fontSize;
        tmp.raycastTarget = false;

        Button btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        return btn;
    }
}
