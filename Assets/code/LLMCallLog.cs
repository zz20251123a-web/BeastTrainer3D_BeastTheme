using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class LLMCallLog : MonoBehaviour
{
    [Header("Auto Panel")]
    public bool autoBuildPanel = true;
    public Canvas targetCanvas;
    public TMP_FontAsset fontAsset;

    [Header("Panel Settings")]
    public float panelWidth = 360f;
    public float panelHeight = 260f;
    public float offsetX = 16f;
    public float offsetY = 16f;
    public float backgroundAlpha = 0.88f;
    public int titleFontSize = 15;
    public int logFontSize = 11;

    [Header("Panel References")]
    public GameObject panelRoot;
    public TMP_Text titleText;
    public TMP_Text logText;
    public Button clearButton;
    public ScrollRect scrollRect;
    public Scrollbar verticalScrollbar;

    [Header("Log Settings")]
    public int maxRecords = 6;
    public bool alsoPrintToConsole = false;
    public bool showRequestPrompt = false;
    public bool showRawResponse = false;
    public int maxDisplayCharacters = 2200;
    public bool autoScrollToTop = true;

    private readonly List<string> records = new List<string>();
    private Image panelImage;
    private RectTransform contentRect;
    private RectTransform logRect;
    private bool settingsDirty;
    private float cachedPanelWidth = -1f;
    private float cachedPanelHeight = -1f;
    private float cachedOffsetX = -1f;
    private float cachedOffsetY = -1f;
    private float cachedBackgroundAlpha = -1f;
    private int cachedTitleFontSize = -1;
    private int cachedLogFontSize = -1;

    void Start()
    {
        if (autoBuildPanel && panelRoot == null)
        {
            BuildPanel();
        }

        HookClearButton();
        ApplyPanelSettings();
        RefreshText();
    }

    void Update()
    {
        if (settingsDirty || HasPanelSettingsChanged())
        {
            settingsDirty = false;
            ApplyPanelSettings();
            UpdateContentHeight();
        }
    }

    void OnValidate()
    {
        panelWidth = Mathf.Max(120f, panelWidth);
        panelHeight = Mathf.Max(100f, panelHeight);
        offsetX = Mathf.Max(0f, offsetX);
        offsetY = Mathf.Max(0f, offsetY);
        backgroundAlpha = Mathf.Clamp01(backgroundAlpha);
        titleFontSize = Mathf.Max(8, titleFontSize);
        logFontSize = Mathf.Max(7, logFontSize);
        maxRecords = Mathf.Max(1, maxRecords);
        maxDisplayCharacters = Mathf.Max(400, maxDisplayCharacters);
        settingsDirty = true;
    }

    public void RecordRequest(string playerInput, string systemPrompt, string userPrompt, string modelName)
    {
        StringBuilder builder = new StringBuilder();
        builder.AppendLine("[玩家输入] " + GetTimeText());
        builder.AppendLine("模型：" + SafeText(modelName));
        builder.AppendLine("玩家原话：" + SafeText(playerInput));

        if (showRequestPrompt)
        {
            builder.AppendLine();
            builder.AppendLine("System Prompt：");
            builder.AppendLine(Shorten(SafeText(systemPrompt), maxDisplayCharacters));
            builder.AppendLine();
            builder.AppendLine("User Prompt：");
            builder.AppendLine(SafeText(userPrompt));
        }

        AddRecord(builder.ToString());
    }

    public void RecordRawResponse(string rawResponse)
    {
        if (!showRawResponse)
        {
            return;
        }

        string record =
            "[原始接口返回] " + GetTimeText() + "\n" +
            Shorten(SafeText(rawResponse), maxDisplayCharacters);

        AddRecord(record);
    }

    public void RecordParsedResult(bool success, string parsedJson, string message)
    {
        if (!success)
        {
            string failRecord =
                "[解析失败] " + GetTimeText() + "\n" +
                "说明：" + SafeText(message);

            AddRecord(failRecord);
            return;
        }

        string record =
            "[LLM JSON] " + GetTimeText() + "\n" +
            FormatJsonForDisplay(parsedJson);

        AddRecord(record);
    }

    public void RecordAdoptedAdvice(string adviceName, string explanation, LLMAdviceData data)
    {
        string record =
            "[战术摘要] " + GetTimeText() + "\n" +
            "系统采用：" + SafeText(adviceName) + "\n" +
            FormatAdviceData(data);

        AddRecord(record);
    }

    public void RecordFailure(string message)
    {
        string record =
            "[LLM 调用失败] " + GetTimeText() + "\n" +
            SafeText(message);

        AddRecord(record);
    }

    public void Clear()
    {
        records.Clear();
        RefreshText();
    }

    void AddRecord(string record)
    {
        records.Add(record);

        while (records.Count > maxRecords)
        {
            records.RemoveAt(0);
        }

        if (alsoPrintToConsole)
        {
            Debug.Log(record);
        }

        RefreshText();
    }

    void RefreshText()
    {
        if (logText == null)
        {
            return;
        }

        StringBuilder builder = new StringBuilder();

        for (int i = records.Count - 1; i >= 0; i--)
        {
            builder.Append(records[i]);

            if (i > 0)
            {
                builder.AppendLine();
                builder.AppendLine("--------------------------------");
                builder.AppendLine();
            }
        }

        if (builder.Length == 0)
        {
            builder.Append("等待 LLM 记录...");
        }

        logText.text = builder.ToString();
        UpdateContentHeight();

        if (scrollRect != null && autoScrollToTop)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    void BuildPanel()
    {
        Canvas canvas = targetCanvas;

        if (canvas == null)
        {
            canvas = FindObjectOfType<Canvas>();
        }

        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Canvas");
            canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();
        }

        targetCanvas = canvas;

        panelRoot = new GameObject("LLMLogPanel");
        panelRoot.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelRoot.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(1f, 1f);
        panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);

        panelImage = panelRoot.AddComponent<Image>();

        titleText = CreateText("TitleText", panelRoot.transform, "LLM 记录", titleFontSize, FontStyles.Bold);
        RectTransform titleRect = titleText.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.anchoredPosition = new Vector2(-30f, -8f);
        titleRect.sizeDelta = new Vector2(-72f, 26f);
        titleText.alignment = TextAlignmentOptions.Left;

        GameObject clearObject = new GameObject("ClearButton");
        clearObject.transform.SetParent(panelRoot.transform, false);
        RectTransform clearRect = clearObject.AddComponent<RectTransform>();
        clearRect.anchorMin = new Vector2(1f, 1f);
        clearRect.anchorMax = new Vector2(1f, 1f);
        clearRect.pivot = new Vector2(1f, 1f);
        clearRect.anchoredPosition = new Vector2(-8f, -7f);
        clearRect.sizeDelta = new Vector2(54f, 24f);

        Image clearImage = clearObject.AddComponent<Image>();
        clearImage.color = new Color(1f, 1f, 1f, 0.2f);
        clearButton = clearObject.AddComponent<Button>();
        clearButton.targetGraphic = clearImage;

        TMP_Text clearText = CreateText("Text", clearObject.transform, "清空", 11, FontStyles.Normal);
        RectTransform clearTextRect = clearText.GetComponent<RectTransform>();
        clearTextRect.anchorMin = Vector2.zero;
        clearTextRect.anchorMax = Vector2.one;
        clearTextRect.offsetMin = Vector2.zero;
        clearTextRect.offsetMax = Vector2.zero;
        clearText.alignment = TextAlignmentOptions.Center;

        GameObject viewportObject = new GameObject("Viewport");
        viewportObject.transform.SetParent(panelRoot.transform, false);
        RectTransform viewportRect = viewportObject.AddComponent<RectTransform>();
        viewportRect.anchorMin = new Vector2(0f, 0f);
        viewportRect.anchorMax = new Vector2(1f, 1f);
        viewportRect.offsetMin = new Vector2(10f, 10f);
        viewportRect.offsetMax = new Vector2(-20f, -40f);

        Image viewportImage = viewportObject.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.06f);
        Mask viewportMask = viewportObject.AddComponent<Mask>();
        viewportMask.showMaskGraphic = true;

        GameObject contentObject = new GameObject("Content");
        contentObject.transform.SetParent(viewportObject.transform, false);
        contentRect = contentObject.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 300f);

        logText = CreateText("LogText", contentObject.transform, "等待 LLM 记录...", logFontSize, FontStyles.Normal);
        logRect = logText.GetComponent<RectTransform>();
        logRect.anchorMin = new Vector2(0f, 1f);
        logRect.anchorMax = new Vector2(1f, 1f);
        logRect.pivot = new Vector2(0.5f, 1f);
        logRect.anchoredPosition = new Vector2(0f, -6f);
        logRect.sizeDelta = new Vector2(-12f, 280f);
        logText.alignment = TextAlignmentOptions.TopLeft;
        logText.enableWordWrapping = true;
        logText.overflowMode = TextOverflowModes.Overflow;

        GameObject scrollbarObject = new GameObject("Scrollbar");
        scrollbarObject.transform.SetParent(panelRoot.transform, false);
        RectTransform scrollbarRect = scrollbarObject.AddComponent<RectTransform>();
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = new Vector2(1f, 1f);
        scrollbarRect.pivot = new Vector2(1f, 0.5f);
        scrollbarRect.offsetMin = new Vector2(-14f, 10f);
        scrollbarRect.offsetMax = new Vector2(-7f, -40f);

        Image scrollbarImage = scrollbarObject.AddComponent<Image>();
        scrollbarImage.color = new Color(1f, 1f, 1f, 0.08f);

        GameObject handleObject = new GameObject("Handle");
        handleObject.transform.SetParent(scrollbarObject.transform, false);
        RectTransform handleRect = handleObject.AddComponent<RectTransform>();
        handleRect.anchorMin = Vector2.zero;
        handleRect.anchorMax = Vector2.one;
        handleRect.offsetMin = Vector2.zero;
        handleRect.offsetMax = Vector2.zero;

        Image handleImage = handleObject.AddComponent<Image>();
        handleImage.color = new Color(1f, 1f, 1f, 0.45f);

        verticalScrollbar = scrollbarObject.AddComponent<Scrollbar>();
        verticalScrollbar.direction = Scrollbar.Direction.BottomToTop;
        verticalScrollbar.targetGraphic = handleImage;
        verticalScrollbar.handleRect = handleRect;

        scrollRect = panelRoot.AddComponent<ScrollRect>();
        scrollRect.viewport = viewportRect;
        scrollRect.content = contentRect;
        scrollRect.verticalScrollbar = verticalScrollbar;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 24f;

        HookClearButton();
        ApplyPanelSettings();
    }

    void ApplyPanelSettings()
    {
        if (panelRoot == null)
        {
            return;
        }

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        if (panelRect != null)
        {
            panelRect.anchoredPosition = new Vector2(-offsetX, -offsetY);
            panelRect.sizeDelta = new Vector2(panelWidth, panelHeight);
        }

        if (panelImage == null)
        {
            panelImage = panelRoot.GetComponent<Image>();
        }

        if (panelImage != null)
        {
            panelImage.color = new Color(0f, 0f, 0f, backgroundAlpha);
        }

        if (titleText != null)
        {
            titleText.fontSize = titleFontSize;
        }

        if (logText != null)
        {
            logText.fontSize = logFontSize;
        }

        CachePanelSettings();
    }

    bool HasPanelSettingsChanged()
    {
        return !Mathf.Approximately(cachedPanelWidth, panelWidth) ||
               !Mathf.Approximately(cachedPanelHeight, panelHeight) ||
               !Mathf.Approximately(cachedOffsetX, offsetX) ||
               !Mathf.Approximately(cachedOffsetY, offsetY) ||
               !Mathf.Approximately(cachedBackgroundAlpha, backgroundAlpha) ||
               cachedTitleFontSize != titleFontSize ||
               cachedLogFontSize != logFontSize;
    }

    void CachePanelSettings()
    {
        cachedPanelWidth = panelWidth;
        cachedPanelHeight = panelHeight;
        cachedOffsetX = offsetX;
        cachedOffsetY = offsetY;
        cachedBackgroundAlpha = backgroundAlpha;
        cachedTitleFontSize = titleFontSize;
        cachedLogFontSize = logFontSize;
    }

    void UpdateContentHeight()
    {
        if (logText == null)
        {
            return;
        }

        if (contentRect == null && logText.transform.parent != null)
        {
            contentRect = logText.transform.parent.GetComponent<RectTransform>();
        }

        if (logRect == null)
        {
            logRect = logText.GetComponent<RectTransform>();
        }

        if (contentRect == null || logRect == null)
        {
            return;
        }

        float preferredHeight = logText.preferredHeight + 24f;
        float viewportHeight = 140f;

        if (scrollRect != null && scrollRect.viewport != null)
        {
            viewportHeight = scrollRect.viewport.rect.height;
        }

        float finalHeight = Mathf.Max(viewportHeight + 4f, preferredHeight);
        contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, finalHeight);
        logRect.sizeDelta = new Vector2(logRect.sizeDelta.x, finalHeight - 12f);
    }

    void HookClearButton()
    {
        if (clearButton == null)
        {
            return;
        }

        clearButton.onClick.RemoveListener(Clear);
        clearButton.onClick.AddListener(Clear);
    }

    TMP_Text CreateText(string objectName, Transform parent, string text, int fontSize, FontStyles style)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);

        RectTransform rect = textObject.AddComponent<RectTransform>();
        rect.sizeDelta = new Vector2(100f, 30f);

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = Color.white;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow;

        if (fontAsset != null)
        {
            tmp.font = fontAsset;
        }

        return tmp;
    }

    string FormatAdviceData(LLMAdviceData data)
    {
        if (data == null)
        {
            return "战术计划：空";
        }

        StringBuilder builder = new StringBuilder();
        builder.AppendLine("战术名：" + SafeText(data.strategyName));
        builder.AppendLine("意图：" + SafeText(data.intention));
        builder.AppendLine("动作序列：" + FormatActionSequence(data.actionSequence));
        builder.AppendLine("规则修改：" + FormatRuleChanges(data.ruleChanges));
        builder.AppendLine("偏好动作：" + FormatArray(data.preferredActions));
        builder.AppendLine("避免动作：" + FormatArray(data.avoidActions));
        builder.AppendLine("风险：" + SafeText(data.riskLevel));
        builder.AppendLine("节奏：" + SafeText(data.tempo));
        builder.AppendLine("记忆更新：" + SafeText(data.memoryUpdate));
        builder.AppendLine();
        builder.AppendLine("参数：");
        builder.AppendLine("approach=" + FormatNumber(data.approach));
        builder.AppendLine("attack=" + FormatNumber(data.attack));
        builder.AppendLine("retreat=" + FormatNumber(data.retreat));
        builder.AppendLine("idle=" + FormatNumber(data.idle));
        builder.AppendLine("strafe=" + FormatNumber(data.strafe));
        builder.AppendLine("retreatAfterAttack=" + FormatNumber(data.retreatAfterAttack));
        builder.AppendLine("counterImpulse=" + FormatNumber(data.counterImpulse));
        builder.AppendLine("aggression=" + FormatNumber(data.aggression));
        builder.AppendLine("fear=" + FormatNumber(data.fear));
        builder.AppendLine("curiosity=" + FormatNumber(data.curiosity));
        builder.AppendLine("patience=" + FormatNumber(data.patience));
        builder.AppendLine("解释：" + SafeText(data.explanation));

        return builder.ToString();
    }

    string FormatActionSequence(LLMActionStep[] steps)
    {
        if (steps == null || steps.Length == 0)
        {
            return "无";
        }

        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < steps.Length; i++)
        {
            LLMActionStep step = steps[i];

            if (step == null)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                builder.Append(" -> ");
            }

            builder.Append(SafeText(step.action));

            if (!string.IsNullOrWhiteSpace(step.condition))
            {
                builder.Append("(");
                builder.Append(SafeText(step.condition));
                builder.Append(")");
            }
        }

        return builder.Length == 0 ? "无" : builder.ToString();
    }

    string FormatRuleChanges(LLMRuleChange[] rules)
    {
        if (rules == null || rules.Length == 0)
        {
            return "无";
        }

        StringBuilder builder = new StringBuilder();

        for (int i = 0; i < rules.Length; i++)
        {
            LLMRuleChange rule = rules[i];

            if (rule == null)
            {
                continue;
            }

            if (builder.Length > 0)
            {
                builder.Append("；");
            }

            builder.Append(SafeText(rule.rule));
            builder.Append("=");
            builder.Append(SafeText(rule.change));
        }

        return builder.Length == 0 ? "无" : builder.ToString();
    }

    string FormatJsonForDisplay(string json)
    {
        string safeJson = SafeText(json).Trim();

        if (safeJson == "空")
        {
            return "空";
        }

        safeJson = safeJson.Replace("\\\"", "\"");
        safeJson = safeJson.Replace("\\n", "\n");

        return safeJson;
    }

    string FormatArray(string[] values)
    {
        if (values == null || values.Length == 0)
        {
            return "无";
        }

        return string.Join(", ", values);
    }

    string GetTimeText()
    {
        return System.DateTime.Now.ToString("HH:mm:ss");
    }

    string SafeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "空";
        }

        return text;
    }

    string Shorten(string text, int maxCharacters)
    {
        if (maxCharacters <= 0 || string.IsNullOrEmpty(text) || text.Length <= maxCharacters)
        {
            return text;
        }

        return text.Substring(0, maxCharacters) + "\n......（内容过长，已折叠）";
    }

    string FormatNumber(float value)
    {
        return value.ToString("0.00");
    }
}
