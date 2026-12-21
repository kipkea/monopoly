using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Monopoly.Shared.UI
{
    public static class ThaiUIFactory
    {
        private static Font _thaiFont;

        public static Font GetThaiFont()
        {
            if (_thaiFont == null)
            {
                _thaiFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Leelawadee UI", "Tahoma", "Segoe UI", "TH Sarabun New", "Arial" },
                    18);
                if (_thaiFont == null)
                    _thaiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return _thaiFont;
        }

        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            EnsureEventSystem();
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static GameObject CreatePanel(Transform parent, string name, Color bgColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return go;
        }

        public static Text CreateText(Transform parent, string content, int fontSize = 18, Color? color = null, TextAnchor alignment = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = GetThaiFont();
            txt.text = content;
            txt.fontSize = fontSize;
            txt.color = color ?? Color.white;
            txt.alignment = alignment;
            txt.fontStyle = style;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            return txt;
        }

        public static Button CreateButton(Transform parent, string label, Color bgColor, UnityEngine.Events.UnityAction onClick, int fontSize = 18, float height = 42f)
        {
            var go = new GameObject($"Btn_{label}");
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.color = bgColor;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;

            if (onClick != null) btn.onClick.AddListener(onClick);

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var txt = CreateText(go.transform, label, fontSize, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(8, 2);
            trt.offsetMax = new Vector2(-8, -2);

            return btn;
        }

        public static InputField CreateInputField(Transform parent, string initialText, string placeholder, float height = 38f, InputField.ContentType contentType = InputField.ContentType.Standard)
        {
            var go = new GameObject("InputField");
            go.transform.SetParent(parent, false);

            var img = go.AddComponent<Image>();
            img.color = new Color(0.16f, 0.18f, 0.22f, 1f);

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            var input = go.AddComponent<InputField>();
            input.contentType = contentType;

            var ph = CreateText(go.transform, placeholder, 16, new Color(0.6f, 0.6f, 0.65f, 0.8f), TextAnchor.MiddleLeft, FontStyle.Italic);
            var phRt = ph.GetComponent<RectTransform>();
            phRt.anchorMin = Vector2.zero;
            phRt.anchorMax = Vector2.one;
            phRt.offsetMin = new Vector2(10, 2);
            phRt.offsetMax = new Vector2(-10, -2);

            var txt = CreateText(go.transform, initialText, 16, Color.white, TextAnchor.MiddleLeft);
            txt.supportRichText = false;
            var txtRt = txt.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(10, 2);
            txtRt.offsetMax = new Vector2(-10, -2);

            input.textComponent = txt;
            input.placeholder = ph;
            input.text = initialText ?? "";
            return input;
        }

        public static Toggle CreateToggle(Transform parent, string label, bool initialValue, UnityEngine.Events.UnityAction<bool> onChanged)
        {
            var go = new GameObject($"Toggle_{label}");
            go.transform.SetParent(parent, false);
            var hlg = go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            var le = go.AddComponent<LayoutElement>();
            le.preferredHeight = 34;

            var toggle = go.AddComponent<Toggle>();

            var bg = new GameObject("Background");
            bg.transform.SetParent(go.transform, false);
            var bgImg = bg.AddComponent<Image>();
            bgImg.color = new Color(0.22f, 0.25f, 0.30f);
            bg.GetComponent<RectTransform>().sizeDelta = new Vector2(26, 26);

            var check = new GameObject("Checkmark");
            check.transform.SetParent(bg.transform, false);
            var checkImg = check.AddComponent<Image>();
            checkImg.color = new Color(0.22f, 0.78f, 0.45f);
            var crt = check.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.18f, 0.18f);
            crt.anchorMax = new Vector2(0.82f, 0.82f);
            crt.offsetMin = Vector2.zero;
            crt.offsetMax = Vector2.zero;

            var txt = CreateText(go.transform, label, 16, Color.white, TextAnchor.MiddleLeft);
            txt.GetComponent<RectTransform>().sizeDelta = new Vector2(360, 30);

            toggle.targetGraphic = bgImg;
            toggle.graphic = checkImg;
            toggle.isOn = initialValue;
            if (onChanged != null) toggle.onValueChanged.AddListener(onChanged);
            return toggle;
        }

        public static ScrollRect CreateScrollView(Transform parent, out RectTransform content)
        {
            var root = new GameObject("ScrollView");
            root.transform.SetParent(parent, false);
            var rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var sr = root.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 35f;

            var viewport = new GameObject("Viewport");
            viewport.transform.SetParent(root.transform, false);
            var vpImg = viewport.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0.01f);
            viewport.AddComponent<Mask>().showMaskGraphic = false;
            var vpRt = viewport.GetComponent<RectTransform>();
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = Vector2.zero;
            vpRt.offsetMax = Vector2.zero;

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewport.transform, false);
            content = contentGo.AddComponent<RectTransform>();
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero;
            content.offsetMax = Vector2.zero;

            var vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandHeight = false;

            var csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = vpRt;
            sr.content = content;
            return sr;
        }
    }
}
