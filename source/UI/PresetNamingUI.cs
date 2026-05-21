using System;
using Manager;
using PresetMod.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PresetMod.UI;

public static class PresetNamingUI
{
    private static GameObject _overlayRoot;
    private static bool _confirmed;

    private static readonly Color RowBgColor = new Color(0.12f, 0.12f, 0.14f, 0.96f);
    private static readonly Color AccentColor = new Color(0.24f, 0.29f, 0.36f, 0.98f);
    private static readonly Color ConfirmColor = new Color(0.23f, 0.33f, 0.25f, 0.98f);
    private static readonly Color BackColor = new Color(0.24f, 0.22f, 0.24f, 0.98f);
    private static readonly Color RemoveColor = new Color(0.27f, 0.2f, 0.2f, 0.98f);
    private static readonly Color SmallBtnColor = new Color(0.25f, 0.28f, 0.33f, 0.98f);

    public static void Show(Transform parent, Action<string> onConfirm)
    {
        if (_overlayRoot != null)
            Close();

        _confirmed = false;
        var font = FindFont();
        if (font == null) return;

        var canvas = parent.GetComponentInParent<Canvas>();
        var rootParent = canvas != null ? canvas.transform : parent.root;
        var currentName = "";

        _overlayRoot = new GameObject("PresetNamingOverlay", typeof(RectTransform), typeof(Image));
        _overlayRoot.transform.SetParent(rootParent, false);
        _overlayRoot.transform.SetAsLastSibling();

        var rootRt = _overlayRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        _overlayRoot.GetComponent<Image>().color = new Color(0, 0, 0, 0.7f);
        _overlayRoot.GetComponent<Image>().raycastTarget = true;

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter), typeof(Image));
        panel.transform.SetParent(_overlayRoot.transform, false);
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.pivot = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(360, 0);
        var panelImg = panel.GetComponent<Image>();
        panelImg.color = new Color(0.08f, 0.08f, 0.1f, 0.98f);
        panelImg.raycastTarget = true;
        var panelVlg = panel.GetComponent<VerticalLayoutGroup>();
        panelVlg.childForceExpandWidth = true;
        panelVlg.childForceExpandHeight = false;
        panelVlg.childControlHeight = true;
        panelVlg.childControlWidth = true;
        panelVlg.padding = new RectOffset(12, 12, 10, 10);
        panelVlg.spacing = 4;
        var panelCsf = panel.GetComponent<ContentSizeFitter>();
        panelCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        panelCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        var titleLabel = MakeTMP(panel.transform, "SAVE AS PRESET", 16, new Color(0.9f, 0.9f, 0.5f, 1f), font);
        titleLabel.alignment = TextAlignmentOptions.Center;

        var displayRow = MakeHLRow(panel.transform, 28f, 0);
        var displayTmp = MakeTMP(displayRow.transform, "(type a name)", 16, Color.white, font);
        displayTmp.alignment = TextAlignmentOptions.Center;

        var warnRow = MakeHLRow(panel.transform, 18f, 0);
        warnRow.GetComponent<Image>().color = new Color(0, 0, 0, 0);
        var warnTmp = MakeTMP(warnRow.transform, "", 12, new Color(0.9f, 0.4f, 0.2f, 1f), font);
        warnTmp.alignment = TextAlignmentOptions.Center;

        void UpdateDisplay()
        {
            displayTmp.text = string.IsNullOrEmpty(currentName) ? "(type a name)" : currentName;
            warnTmp.text = "";
        }

        float keyW = 30f;

        void AddKey(Transform rowParent, string key, float width)
        {
            var btnGo = new GameObject("Key", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            btnGo.transform.SetParent(rowParent, false);
            btnGo.GetComponent<LayoutElement>().preferredWidth = width;
            btnGo.GetComponent<LayoutElement>().preferredHeight = 26f;
            btnGo.GetComponent<LayoutElement>().flexibleWidth = 0;
            btnGo.GetComponent<Image>().color = AccentColor;
            var btn = btnGo.GetComponent<Button>();
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var captured = key;
            btn.onClick.AddListener(() =>
            {
                currentName += captured;
                UpdateDisplay();
            });
            var tmp = MakeTMP(btnGo.transform, key, 13, Color.white, font);
            tmp.alignment = TextAlignmentOptions.Center;
        }

        // Row 1: 1 2 3 4 5 6 7 8 9 0 -
        var row1 = MakeHLRow(panel.transform, 28f, 3);
        foreach (char c in "1234567890")
            AddKey(row1.transform, c.ToString(), keyW);
        AddKeyInline(row1.transform, "-", keyW, AccentColor, () =>
        {
            currentName += "-";
            UpdateDisplay();
        }, font);

        // Row 2: Q W E R T Y U I O P BACKSPACE
        var row2 = MakeHLRow(panel.transform, 28f, 3);
        foreach (char c in "QWERTYUIOP")
            AddKey(row2.transform, c.ToString(), keyW);
        AddKeyInline(row2.transform, "BACKSPACE", 66f, SmallBtnColor, () =>
        {
            if (currentName.Length > 0)
                currentName = currentName.Substring(0, currentName.Length - 1);
            UpdateDisplay();
        }, font);

        // Row 3: A S D F G H J K L ( ) [ ] / .
        var row3 = MakeHLRow(panel.transform, 28f, 3);
        foreach (char c in "ASDFGHJKL()[]/.")
            AddKey(row3.transform, c.ToString(), keyW);

        // Row 4: Z X C V B N M Space
        var row4 = MakeHLRow(panel.transform, 28f, 3);
        foreach (char c in "ZXCVBNM")
            AddKey(row4.transform, c.ToString(), keyW);
        AddKeyInline(row4.transform, "Space", 60f, AccentColor, () =>
        {
            currentName += " ";
            UpdateDisplay();
        }, font);

        // Row 5: Clear, Confirm, Cancel
        var row5 = MakeHLRow(panel.transform, 30f, 6);
        AddKeyInline(row5.transform, "Clear", 80f, RemoveColor, () =>
        {
            currentName = "";
            UpdateDisplay();
        }, font);
        AddKeyInline(row5.transform, "Confirm", 100f, ConfirmColor, () =>
        {
            if (_confirmed) return;
            var trimmed = currentName.Trim();
            if (string.IsNullOrEmpty(trimmed))
            {
                warnTmp.text = "Name cannot be empty";
                return;
            }
            if (PresetPersistence.Presets.Exists(p => p.name == trimmed))
            {
                warnTmp.text = $"\"{trimmed}\" already exists. Use Save to overwrite.";
                return;
            }
            _confirmed = true;
            onConfirm?.Invoke(trimmed);
            Close();
        }, font);
        AddKeyInline(row5.transform, "Cancel", 80f, BackColor, () =>
        {
            Close();
        }, font);
    }

    public static void Close()
    {
        if (_overlayRoot != null)
        {
            UnityEngine.Object.Destroy(_overlayRoot);
            _overlayRoot = null;
        }
        _confirmed = false;
    }

    private static TMP_FontAsset FindFont()
    {
        foreach (var tmp in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
            if (tmp.font != null && tmp.isActiveAndEnabled)
                return tmp.font;
        return null;
    }

    private static GameObject MakeHLRow(Transform parent, float height, float spacing)
    {
        var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(Image), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        row.GetComponent<LayoutElement>().preferredHeight = height;
        row.GetComponent<Image>().color = RowBgColor;
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.spacing = spacing;
        hlg.padding = new RectOffset(4, 4, 2, 2);
        return row;
    }

    private static void AddKeyInline(Transform parent, string text, float width, Color color, UnityEngine.Events.UnityAction onClick, TMP_FontAsset font)
    {
        var btnGo = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnGo.transform.SetParent(parent, false);
        btnGo.GetComponent<LayoutElement>().preferredWidth = width;
        btnGo.GetComponent<LayoutElement>().preferredHeight = 26f;
        btnGo.GetComponent<LayoutElement>().flexibleWidth = 0;
        btnGo.GetComponent<Image>().color = color;
        var btn = btnGo.GetComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(onClick);
        var tmp = MakeTMP(btnGo.transform, text, 13, Color.white, font);
        tmp.alignment = TextAlignmentOptions.Center;
    }

    private static TextMeshProUGUI MakeTMP(Transform parent, string text, float fontSize, Color color, TMP_FontAsset font)
    {
        var go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(4, 2);
        rt.offsetMax = new Vector2(-4, -2);
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.richText = true;
        return tmp;
    }
}
