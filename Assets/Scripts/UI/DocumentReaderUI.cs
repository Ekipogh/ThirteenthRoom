using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class DocumentReaderUI
{
    readonly RectTransform _root;
    readonly Image _image;
    readonly ScrollRect _scroll;
    readonly TextMeshProUGUI _title, _body;
    readonly Button _read, _close;
    readonly TextMeshProUGUI _toggleLabel;

    public DocumentReaderUI(Transform parent, Action close)
    {
        _root = Rect("DocumentReader", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var canvas = _root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 25;
        var scaler = _root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        _root.gameObject.AddComponent<GraphicRaycaster>();
        _root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, .35f);

        var panel = Rect("DocumentPanel", _root, new Vector2(.18f, .10f), new Vector2(.82f, .90f),
            Vector2.zero, Vector2.zero);
        panel.gameObject.AddComponent<Image>().color = new Color(.055f, .06f, .055f, .97f);
        _title = Label(Rect("Title", panel, new Vector2(0, 1), Vector2.one,
            new Vector2(32, -76), new Vector2(-32, -20)), 36, TextAlignmentOptions.MidlineLeft);

        var content = Rect("Content", panel, Vector2.zero, Vector2.one,
            new Vector2(32, 90), new Vector2(-32, -92));
        _image = Rect("Image", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero)
            .gameObject.AddComponent<Image>();
        _image.preserveAspect = true;
        _image.raycastTarget = false;

        var viewport = Rect("TextViewport", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        _scroll = viewport.gameObject.AddComponent<ScrollRect>();
        var bodyRect = Rect("Text", viewport, new Vector2(0, 1), Vector2.one,
            new Vector2(12, 0), new Vector2(-12, 0));
        bodyRect.pivot = new Vector2(.5f, 1f);
        _body = Label(bodyRect, 30, TextAlignmentOptions.TopLeft);
        _body.textWrappingMode = TextWrappingModes.Normal;
        var fitter = bodyRect.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        _scroll.viewport = viewport;
        _scroll.content = bodyRect;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 36;

        _read = CreateButton(panel, "Read", new Vector2(-330, 24), new Vector2(-194, 70), out _toggleLabel);
        _close = CreateButton(panel, "Close", new Vector2(-168, 24), new Vector2(-32, 70), out _);
        _read.onClick.AddListener(() => ShowText(!_scroll.gameObject.activeSelf));
        _close.onClick.AddListener(() => close());
        _root.gameObject.SetActive(false);
    }

    public void Show(DocumentDefinition document, string textOverride)
    {
        InventoryUI.EnsureEventSystem();
        _title.text = string.IsNullOrWhiteSpace(document.DocumentTitle) ? document.DisplayName : document.DocumentTitle;
        _body.text = textOverride ?? document.DocumentContent ?? string.Empty;
        _image.sprite = document.DocumentImage;
        bool hasImage = _image.sprite != null;
        _read.gameObject.SetActive(hasImage);
        _root.gameObject.SetActive(true);
        ShowText(!hasImage);
        EventSystem.current?.SetSelectedGameObject((hasImage ? _read : _close).gameObject);
    }

    public void Hide()
    {
        var events = EventSystem.current;
        var selected = events != null ? events.currentSelectedGameObject : null;
        if (selected != null && selected.transform.IsChildOf(_root))
            events.SetSelectedGameObject(null);

        _root.gameObject.SetActive(false);
        _image.sprite = null;
        _body.text = string.Empty;
        _title.text = string.Empty;
    }

    void ShowText(bool show)
    {
        _image.gameObject.SetActive(!show);
        _scroll.gameObject.SetActive(show);
        _toggleLabel.text = show ? "Back" : "Read";
        if (!show) return;

        _scroll.StopMovement();
        Canvas.ForceUpdateCanvases();
        _scroll.content.anchoredPosition = Vector2.zero;
        _scroll.verticalNormalizedPosition = 1f;
    }

    static Button CreateButton(Transform parent, string name, Vector2 min, Vector2 max, out TextMeshProUGUI label)
    {
        var rect = Rect(name, parent, Vector2.right, Vector2.right, min, max);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.22f, .21f, .17f);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        label = Label(Rect("Label", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero),
            23, TextAlignmentOptions.Center);
        label.text = name;
        return button;
    }

    static TextMeshProUGUI Label(RectTransform rect, float size, TextAlignmentOptions alignment)
    {
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = size;
        label.alignment = alignment;
        label.color = InventoryUI.TextColor;
        label.richText = false;
        label.raycastTarget = false;
        return label;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return rect;
    }
}
