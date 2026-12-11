using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace GridTwin.Runtime.UI
{
    public static class UiFactory
    {
        #region State

        private static Font font;

        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        #endregion

        #region Public API

        public static Canvas ScreenCanvas(string name, Transform parent, int sortingOrder)
        {
            var canvas = CreateCanvas(name, parent);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static Canvas WorldCanvas(string name, Transform parent, Vector2 sizePixels, float metersPerPixel)
        {
            var canvas = CreateCanvas(name, parent);
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)canvas.transform;
            rect.sizeDelta = sizePixels;
            rect.localScale = Vector3.one * metersPerPixel;
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;

            canvas.gameObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            canvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            return canvas;
        }

        public static RectTransform Panel(string name, Transform parent, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            panel.GetComponent<Image>().color = color;
            return (RectTransform)panel.transform;
        }

        public static VerticalLayoutGroup VerticalLayout(RectTransform target, int padding, float spacing)
        {
            var layout = target.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return layout;
        }

        public static Text Label(string name, Transform parent, int fontSize, FontStyle style, Color color, TextAnchor alignment = TextAnchor.UpperLeft)
        {
            var labelObject = new GameObject(name, typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(parent, false);
            var text = labelObject.GetComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button Button(string name, Transform parent, string label, int fontSize, UnityAction onClick)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            buttonObject.transform.SetParent(parent, false);
            buttonObject.GetComponent<Image>().color = new Color(0.2f, 0.26f, 0.33f, 1f);
            buttonObject.GetComponent<LayoutElement>().preferredHeight = fontSize * 2.4f;

            var button = buttonObject.GetComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(0.55f, 0.75f, 1f, 1f);
            colors.pressedColor = new Color(0.35f, 0.55f, 0.85f, 1f);
            button.colors = colors;
            button.onClick.AddListener(onClick);

            var text = Label("Label", buttonObject.transform, fontSize, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            text.text = label;
            Stretch((RectTransform)text.transform);
            return button;
        }

        public static RectTransform Row(string name, Transform parent, float spacing)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(parent, false);
            var layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return (RectTransform)row.transform;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        #endregion

        #region Private Methods

        private static Canvas CreateCanvas(string name, Transform parent)
        {
            var canvasObject = new GameObject(name, typeof(RectTransform), typeof(Canvas));
            canvasObject.transform.SetParent(parent, false);
            return canvasObject.GetComponent<Canvas>();
        }

        #endregion
    }
}
