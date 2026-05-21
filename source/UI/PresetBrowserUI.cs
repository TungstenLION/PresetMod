using System;
using System.Linq;
using Manager;
using PresetMod.Data;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PresetMod.UI;

public static class PresetBrowserUI
{
    private static GameObject _overlayRoot;
    private static GameObject _confirmPanel;

    private static readonly Color RowBgColor = new Color(0.12f, 0.12f, 0.14f, 0.96f);
    private static readonly Color AccentColor = new Color(0.24f, 0.29f, 0.36f, 0.98f);
    private static readonly Color ConfirmColor = new Color(0.23f, 0.33f, 0.25f, 0.98f);
    private static readonly Color BackColor = new Color(0.24f, 0.22f, 0.24f, 0.98f);
    private static readonly Color RemoveColor = new Color(0.27f, 0.2f, 0.2f, 0.98f);

    public static void Show(Transform parent, Action<LogisticsPreset> onLoad)
    {
        if (_overlayRoot != null)
            Close();

        var font = FindFont();
        if (font == null) return;

        var canvas = parent.GetComponentInParent<Canvas>();
        var rootParent = canvas != null ? canvas.transform : parent.root;

        _overlayRoot = new GameObject("PresetBrowserOverlay", typeof(RectTransform), typeof(Image));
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
        panelRt.sizeDelta = new Vector2(420, 0);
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

        var titleLabel = MakeTMP(panel.transform, "LOAD PRESET", 16, new Color(0.9f, 0.9f, 0.5f, 1f), font);
        titleLabel.alignment = TextAlignmentOptions.Center;

        var presets = PresetPersistence.Presets;

        if (presets.Count == 0)
        {
            MakeTMP(panel.transform, "No presets saved. Add resources and modules,\nthen use Save as Preset on this tab.",
                13, new Color(0.5f, 0.5f, 0.5f, 1f), font);
        }
        else
        {
            var listContainer = new GameObject("ListContainer", typeof(RectTransform), typeof(VerticalLayoutGroup),
                typeof(ContentSizeFitter));
            listContainer.transform.SetParent(panel.transform, false);
            var listVlg = listContainer.GetComponent<VerticalLayoutGroup>();
            listVlg.childForceExpandWidth = true;
            listVlg.childForceExpandHeight = false;
            listVlg.childControlHeight = true;
            listVlg.childControlWidth = true;
            listVlg.spacing = 3;
            listVlg.padding = new RectOffset(0, 0, 0, 0);
            var listCsf = listContainer.GetComponent<ContentSizeFitter>();
            listCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            listCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            foreach (var preset in presets)
            {
                var presetCaptured = preset;
                var row = MakeHLRow(listContainer.transform, 30f, 4);

                var summary = $"\"{preset.name}\"";
                var parts = new System.Collections.Generic.List<string>();
                if (preset.resources.Count > 0)
                    parts.Add($"{preset.resources.Count} resource{(preset.resources.Count != 1 ? "s" : "")}");
                if (preset.modules.Count > 0)
                    parts.Add($"{preset.modules.Count} module{(preset.modules.Count != 1 ? "s" : "")}");
                if (parts.Count > 0)
                    summary += $" — {string.Join(", ", parts)}";

                MakeTMP(row.transform, summary, 12, new Color(0.7f, 0.7f, 0.7f, 1f), font);

                // Load button
                AddBtn(row.transform, "Load", 50f, ConfirmColor, () =>
                {
                    onLoad?.Invoke(presetCaptured);
                    Close();
                }, font);

                // Delete button
                AddBtn(row.transform, "X", 24f, RemoveColor, () =>
                {
                    ShowDeleteConfirm(presetCaptured, () =>
                    {
                        PresetPersistence.Presets.Remove(presetCaptured);
                        SavePresets();
                        Close();
                        Show(parent, onLoad);
                    }, font);
                }, font);
            }
        }

        // Back button
        var backRow = MakeHLRow(panel.transform, 30f, 0);
        AddBtn(backRow.transform, "\u2190 Back", 120f, BackColor, Close, font);
    }

    public static void Close()
    {
        if (_confirmPanel != null)
        {
            UnityEngine.Object.Destroy(_confirmPanel);
            _confirmPanel = null;
        }
        if (_overlayRoot != null)
        {
            UnityEngine.Object.Destroy(_overlayRoot);
            _overlayRoot = null;
        }
    }

    private static void ShowDeleteConfirm(LogisticsPreset preset, Action onConfirm, TMP_FontAsset font)
    {
        if (_confirmPanel != null)
        {
            UnityEngine.Object.Destroy(_confirmPanel);
            _confirmPanel = null;
        }

        _confirmPanel = new GameObject("ConfirmOverlay", typeof(RectTransform), typeof(Image));
        _confirmPanel.transform.SetParent(_overlayRoot != null ? _overlayRoot.transform : null, false);
        var crt = _confirmPanel.GetComponent<RectTransform>();
        crt.anchorMin = Vector2.zero;
        crt.anchorMax = Vector2.one;
        crt.offsetMin = Vector2.zero;
        crt.offsetMax = Vector2.zero;
        _confirmPanel.GetComponent<Image>().color = new Color(0, 0, 0, 0.5f);
        _confirmPanel.GetComponent<Image>().raycastTarget = true;

        var box = new GameObject("ConfirmBox", typeof(RectTransform), typeof(VerticalLayoutGroup),
            typeof(ContentSizeFitter), typeof(Image));
        box.transform.SetParent(_confirmPanel.transform, false);
        var boxRt = box.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(0.5f, 0.5f);
        boxRt.anchorMax = new Vector2(0.5f, 0.5f);
        boxRt.pivot = new Vector2(0.5f, 0.5f);
        boxRt.sizeDelta = new Vector2(280, 0);
        box.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.18f, 1f);
        var boxVlg = box.GetComponent<VerticalLayoutGroup>();
        boxVlg.childForceExpandWidth = true;
        boxVlg.childForceExpandHeight = false;
        boxVlg.childControlHeight = true;
        boxVlg.childControlWidth = true;
        boxVlg.padding = new RectOffset(12, 12, 12, 12);
        boxVlg.spacing = 8;
        var boxCsf = box.GetComponent<ContentSizeFitter>();
        boxCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        boxCsf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

        MakeTMP(box.transform, $"Delete preset \"{preset.name}\"?", 14, new Color(0.9f, 0.6f, 0.3f, 1f), font);

        var btnRow = MakeHLRow(box.transform, 30f, 8);
        AddBtn(btnRow.transform, "Yes", 80f, RemoveColor, () =>
        {
            onConfirm?.Invoke();
            if (_confirmPanel != null)
            {
                UnityEngine.Object.Destroy(_confirmPanel);
                _confirmPanel = null;
            }
        }, font);
        AddBtn(btnRow.transform, "No", 80f, BackColor, () =>
        {
            if (_confirmPanel != null)
            {
                UnityEngine.Object.Destroy(_confirmPanel);
                _confirmPanel = null;
            }
        }, font);
    }

    private static void SavePresets()
    {
        var saveName = SerializedMonoBehaviourSingleton<LoadSaveManager>.Instance?.LastSaveName;
        if (!string.IsNullOrEmpty(saveName))
            PresetPersistence.Save(saveName);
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
        hlg.padding = new RectOffset(6, 6, 2, 2);
        return row;
    }

    private static void AddBtn(Transform parent, string text, float width, Color color, UnityEngine.Events.UnityAction onClick, TMP_FontAsset font)
    {
        var btnGo = new GameObject("Btn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnGo.transform.SetParent(parent, false);
        btnGo.GetComponent<LayoutElement>().preferredWidth = width;
        btnGo.GetComponent<LayoutElement>().preferredHeight = 24f;
        btnGo.GetComponent<LayoutElement>().flexibleWidth = 0;
        btnGo.GetComponent<Image>().color = color;
        var btn = btnGo.GetComponent<Button>();
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        btn.onClick.AddListener(onClick);
        var tmp = MakeTMP(btnGo.transform, text, 12, Color.white, font);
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
