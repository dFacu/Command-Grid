using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adapta automáticamente el CanvasScaler, paneles centrales y márgenes SafeArea entre PC (16:9)
/// y celulares panorámicos (18:9–21:9), manteniendo elementos más grandes y legibles en móvil.
/// </summary>
[ExecuteAlways]
public class ResponsiveCanvasAdapter : MonoBehaviour
{
    [Header("Escalado por relación de aspecto")]
    [SerializeField] private CanvasScaler canvasScaler;
    [SerializeField] private float desktopMatch = 0.50f;
    [SerializeField] private float mobileWideMatch = 0.35f;
    [SerializeField] private float mobileAspectThreshold = 1.86f;

    [Header("Paneles centrados autoajustables")]
    [SerializeField] private List<RectTransform> autoFitPanels = new List<RectTransform>();
    [SerializeField] private float maxPanelHeightOccupancy = 0.94f;
    [SerializeField] private float maxPanelWidthOccupancy = 0.96f;

    [Header("Ajuste opcional para notch / SafeArea")]
    [SerializeField] private List<RectTransform> safeAreaEdgePanels = new List<RectTransform>();

    private readonly Dictionary<RectTransform, Vector2> baseAnchoredPositions = new Dictionary<RectTransform, Vector2>();
    private int lastScreenW = -1;
    private int lastScreenH = -1;
    private Rect lastSafeArea = Rect.zero;
    private RectTransform canvasRect;

    private void Awake()
    {
        CacheDependencies();
        ApplyResponsiveLayout(force: true);
    }

    private void OnEnable()
    {
        CacheDependencies();
        ApplyResponsiveLayout(force: true);
    }

    private void Update()
    {
        if (Screen.width != lastScreenW ||
            Screen.height != lastScreenH ||
            Screen.safeArea != lastSafeArea)
        {
            ApplyResponsiveLayout(force: false);
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        ApplyResponsiveLayout(force: false);
    }

    public void RegisterBasePositions()
    {
        baseAnchoredPositions.Clear();
        for (int i = 0; i < safeAreaEdgePanels.Count; i++)
        {
            RectTransform rt = safeAreaEdgePanels[i];
            if (rt != null)
                baseAnchoredPositions[rt] = rt.anchoredPosition;
        }
    }

    private void CacheDependencies()
    {
        if (canvasScaler == null)
            canvasScaler = GetComponent<CanvasScaler>();

        if (canvasRect == null)
            canvasRect = GetComponent<RectTransform>();
    }

    public void ApplyResponsiveLayout(bool force)
    {
        CacheDependencies();
        if (canvasScaler == null || Screen.width <= 0 || Screen.height <= 0)
            return;

        if (!force && Screen.width == lastScreenW && Screen.height == lastScreenH && Screen.safeArea == lastSafeArea)
            return;

        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        lastSafeArea = Screen.safeArea;

        float aspect = (float)Screen.width / Screen.height;
        float targetMatch = desktopMatch;

        if (aspect < 1.70f)
            targetMatch = 0f;
        else if (aspect >= mobileAspectThreshold || Application.isMobilePlatform)
            targetMatch = mobileWideMatch;

        canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasScaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        canvasScaler.matchWidthOrHeight = targetMatch;

        Canvas.ForceUpdateCanvases();

        float virtualW = canvasRect != null && canvasRect.rect.width > 10f
            ? canvasRect.rect.width
            : 1920f;
        float virtualH = canvasRect != null && canvasRect.rect.height > 10f
            ? canvasRect.rect.height
            : 1080f;

        FitCenterPanels(virtualW, virtualH);
        ApplySafeAreaOffsets(virtualW, virtualH);
    }

    private void FitCenterPanels(float virtualW, float virtualH)
    {
        float availW = virtualW * maxPanelWidthOccupancy;
        float availH = virtualH * maxPanelHeightOccupancy;

        for (int i = 0; i < autoFitPanels.Count; i++)
        {
            RectTransform panel = autoFitPanels[i];
            if (panel == null)
                continue;

            Vector2 size = panel.rect.size;
            if (size.x <= 1f || size.y <= 1f)
                size = panel.sizeDelta;

            if (size.x <= 1f || size.y <= 1f)
                continue;

            float scaleX = availW / size.x;
            float scaleY = availH / size.y;
            float fit = Mathf.Clamp(Mathf.Min(1f, Mathf.Min(scaleX, scaleY)), 0.65f, 1f);
            panel.localScale = new Vector3(fit, fit, 1f);
        }
    }

    private void ApplySafeAreaOffsets(float virtualW, float virtualH)
    {
        if (!Application.isPlaying || safeAreaEdgePanels.Count == 0)
            return;

        if (baseAnchoredPositions.Count == 0)
            RegisterBasePositions();

        Rect safe = Screen.safeArea;
        float leftInset = (safe.xMin / Screen.width) * virtualW;
        float rightInset = ((Screen.width - safe.xMax) / Screen.width) * virtualW;
        float bottomInset = (safe.yMin / Screen.height) * virtualH;
        float topInset = ((Screen.height - safe.yMax) / Screen.height) * virtualH;

        for (int i = 0; i < safeAreaEdgePanels.Count; i++)
        {
            RectTransform rt = safeAreaEdgePanels[i];
            if (rt == null || !baseAnchoredPositions.TryGetValue(rt, out Vector2 basePos))
                continue;

            Vector2 offset = Vector2.zero;
            if (rt.anchorMin.x <= 0.1f && rt.anchorMax.x <= 0.1f)
                offset.x += leftInset;
            else if (rt.anchorMin.x >= 0.9f && rt.anchorMax.x >= 0.9f)
                offset.x -= rightInset;

            if (rt.anchorMin.y <= 0.1f && rt.anchorMax.y <= 0.1f)
                offset.y += bottomInset;
            else if (rt.anchorMin.y >= 0.9f && rt.anchorMax.y >= 0.9f)
                offset.y -= topInset;

            rt.anchoredPosition = basePos + offset;
        }
    }
}
