using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AdviceInputPanel : MonoBehaviour
{
    public BattleManager battleManager;
    public GameObject panelRoot;
    public TMP_InputField adviceInput;
    public Button submitButton;
    public TMP_Text titleText;
    public TMP_Text hintText;
    public TMP_Text statusText;
    public TMP_Text buttonText;

    private bool lastWaitingState = false;

    void Start()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }

        if (submitButton != null)
        {
            submitButton.onClick.AddListener(SubmitAdvice);
        }

        if (titleText != null)
        {
            titleText.text = "蓝兽需要你的建议";
        }

        if (hintText != null)
        {
            hintText.text = "输入一句自然语言建议";
        }

        if (buttonText != null)
        {
            buttonText.text = "提交建议";
        }

        if (adviceInput != null)
        {
            adviceInput.text = "";
            adviceInput.placeholder.GetComponent<TMP_Text>().text = "例如：别头铁，骗它一下，咬完就跑";
        }

        RefreshStatusText();
    }

    void Update()
    {
        if (battleManager == null || panelRoot == null)
        {
            return;
        }

        bool shouldShow = battleManager.IsWaitingForAdvice;

        if (shouldShow != lastWaitingState)
        {
            panelRoot.SetActive(shouldShow);
            lastWaitingState = shouldShow;

            if (shouldShow && adviceInput != null)
            {
                adviceInput.text = "";
                adviceInput.ActivateInputField();
            }
        }

        RefreshStatusText();
    }

    public void SubmitAdvice()
    {
        if (battleManager == null || adviceInput == null)
        {
            return;
        }

        string text = adviceInput.text;

        if (string.IsNullOrWhiteSpace(text))
        {
            if (hintText != null)
            {
                hintText.text = "先输入一句建议";
            }

            return;
        }

        if (hintText != null)
        {
            hintText.text = "建议已提交";
        }

        battleManager.SubmitAdviceFromText(text);
    }

    void RefreshStatusText()
    {
        if (battleManager == null || statusText == null)
        {
            return;
        }

        statusText.text = battleManager.GetBattleStatusText();
    }
}
