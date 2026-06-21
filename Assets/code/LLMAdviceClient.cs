using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

[Serializable]
public class LLMActionStep
{
    public string action;
    public string condition;
    public float duration;
}

[Serializable]
public class LLMRuleChange
{
    public string rule;
    public string change;
}

[Serializable]
public class LLMAdviceData
{
    public string strategyName;
    public string intention;

    public LLMActionStep[] actionSequence;
    public LLMRuleChange[] ruleChanges;

    public string[] preferredActions;
    public string[] avoidActions;
    public string memoryUpdate;

    public string riskLevel;
    public string tempo;

    public float approach;
    public float attack;
    public float retreat;
    public float idle;
    public float strafe;
    public float retreatAfterAttack;
    public float counterImpulse;
    public float aggression;
    public float fear;
    public float curiosity;
    public float patience;
    public string explanation;
}

[Serializable]
public class LLMChatMessage
{
    public string role;
    public string content;

    public LLMChatMessage(string role, string content)
    {
        this.role = role;
        this.content = content;
    }
}

[Serializable]
public class LLMChatRequest
{
    public string model;
    public LLMChatMessage[] messages;
    public float temperature;
}

[Serializable]
public class LLMChatChoice
{
    public LLMChatMessage message;
}

[Serializable]
public class LLMChatResponse
{
    public LLMChatChoice[] choices;
}

public class LLMAdviceClient : MonoBehaviour
{
    [Header("Cloud Model")]
    public string endpointUrl = "https://api.deepseek.com/chat/completions";
    public string apiKey = "";
    public string model = "deepseek-v4-flash";
    public float temperature = 0.2f;
    public int requestTimeout = 20;

    [Header("Debug")]
    public bool showRawResponse = false;
    public LLMCallLog callLog;

    public IEnumerator RequestAdvice(string playerAdvice, Action<bool, LLMAdviceData, string> onDone)
    {
        if (string.IsNullOrWhiteSpace(endpointUrl))
        {
            ReportFailure(onDone, "LLM 接口地址为空，请先在 Inspector 填入。");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            ReportFailure(onDone, "API Key 为空，请先在 Inspector 填入。");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            ReportFailure(onDone, "模型名为空，请先在 Inspector 填入。");
            yield break;
        }

        string cleanAdvice = string.IsNullOrWhiteSpace(playerAdvice) ? "没有输入建议" : playerAdvice.Trim();
        string systemPrompt = BuildSystemPrompt();
        string userPrompt = "玩家给蓝兽的原话：" + cleanAdvice;

        if (callLog != null)
        {
            callLog.RecordRequest(cleanAdvice, systemPrompt, userPrompt, model);
        }

        LLMChatRequest requestBody = new LLMChatRequest();
        requestBody.model = model;
        requestBody.temperature = temperature;
        requestBody.messages = new LLMChatMessage[]
        {
            new LLMChatMessage("system", systemPrompt),
            new LLMChatMessage("user", userPrompt)
        };

        string jsonBody = JsonUtility.ToJson(requestBody);
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

        UnityWebRequest request = new UnityWebRequest(endpointUrl, "POST");
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();
        request.timeout = requestTimeout;
        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);

        yield return request.SendWebRequest();

        if (request.result != UnityWebRequest.Result.Success)
        {
            string failureMessage = "LLM 请求失败：" + request.error + "，返回：" + request.downloadHandler.text;
            ReportFailure(onDone, failureMessage);
            yield break;
        }

        string responseText = request.downloadHandler.text;

        if (showRawResponse && callLog != null)
        {
            callLog.RecordRawResponse(responseText);
        }

        string content = ExtractAssistantContent(responseText);
        string adviceJson = ExtractFirstJsonObject(content);

        if (string.IsNullOrWhiteSpace(adviceJson))
        {
            string failureMessage = "没有从 LLM 返回中找到 JSON。模型内容：" + content;
            ReportFailure(onDone, failureMessage);
            yield break;
        }

        LLMAdviceData adviceData;

        try
        {
            adviceData = JsonUtility.FromJson<LLMAdviceData>(adviceJson);
        }
        catch (Exception exception)
        {
            string failureMessage = "JSON 解析失败：" + exception.Message + "，JSON：" + adviceJson;
            ReportFailure(onDone, failureMessage);
            yield break;
        }

        ClampAdviceData(adviceData);

        string successMessage = "LLM 解析成功，战术名：" + adviceData.strategyName;

        if (callLog != null)
        {
            callLog.RecordParsedResult(true, adviceJson, successMessage);
        }

        onDone(true, adviceData, successMessage);
    }

    public void RecordAdoptedAdvice(string adviceName, string explanation, LLMAdviceData data)
    {
        if (callLog != null)
        {
            callLog.RecordAdoptedAdvice(adviceName, explanation, data);
        }
    }

    void ReportFailure(Action<bool, LLMAdviceData, string> onDone, string message)
    {
        Debug.LogWarning(message);

        if (callLog != null)
        {
            callLog.RecordFailure(message);
            callLog.RecordParsedResult(false, "", message);
        }

        onDone(false, null, message);
    }

    string BuildSystemPrompt()
    {
        return
            "你是一个自动对战游戏里的战术白板规划器。\n" +
            "玩家是场外教练，只能用自然语言给蓝兽建议，不能直接遥控蓝兽。\n" +
            "蓝兽有默认本能：敌人远就靠近，够近会攻击，被压迫会后退或侧绕，打完不一定撤。\n" +
            "你的任务是理解玩家建议，然后输出一套结构化战术白板：战术名、动作序列、规则修改、辅助倾向。\n\n" +

            "必须只返回一个 JSON 对象，不要 Markdown，不要额外解释。\n" +
            "JSON 必须包含这些字段：\n" +
            "strategyName: 简短中文战术名。\n" +
            "intention: 一句话说明战术意图。\n" +
            "actionSequence: 动作序列数组，每项包含 action、condition、duration。\n" +
            "ruleChanges: 规则修改数组，每项包含 rule、change。\n" +
            "preferredActions: 偏好动作数组。\n" +
            "avoidActions: 避免动作数组。\n" +
            "memoryUpdate: 本次建议给蓝兽留下的一句经验。\n" +
            "riskLevel: low / medium / high。\n" +
            "tempo: slow / normal / fast。\n" +
            "approach, attack, retreat, idle, strafe, retreatAfterAttack, counterImpulse, aggression, fear, curiosity, patience: 辅助倾向，范围 -1 到 1。\n" +
            "explanation: 中文说明你为什么这样理解。\n\n" +

            "可用 action：approach, strafe, feint, attack, retreat, observe。\n" +
            "可用 condition 示例：start, enemy_far, enemy_close, in_attack_range, after_attack, after_hit, low_health, pressure_high, opportunity。\n" +
            "可用 rule 示例：before_attack, after_attack, low_health, enemy_close, enemy_far, under_pressure, opportunity, avoid_behavior。\n\n" +

            "重要原则：\n" +
            "1. 优先输出动作序列和规则修改，不要只输出数值。\n" +
            "2. 数值只是辅助强弱，不是最终动作本身。\n" +
            "3. 玩家说“骗、晃、假动作、引诱、找机会、骗招”，通常要包含 feint 或 strafe。\n" +
            "4. 玩家说“咬完就跑、打一下就撤、打一口就拉开”，通常要包含 attack 和 after_attack -> retreat。\n" +
            "5. 玩家说“别头铁、别硬拼、别莽”，通常要避免 continuous_attack 或 face_tank，但不能等于完全不攻击。\n" +
            "6. 玩家说“主动进攻、压上去、凶一点”，通常要包含 approach 和 attack，但仍允许根据压力撤退。\n" +
            "7. 玩家说“保命、少挨打、活下来”，通常要包含 retreat、strafe 或 observe，但不是无限逃跑。\n" +
            "8. 如果一句话里既有骗招又有攻击后撤，要把它理解成“先周旋/虚晃，再攻击，攻击后拉开”。\n\n" +

            "示例输出：\n" +
            "{\n" +
            "  \"strategyName\": \"诱敌咬撤\",\n" +
            "  \"intention\": \"先用周旋和假动作诱导对手，抓住机会咬一口后立刻拉开。\",\n" +
            "  \"actionSequence\": [\n" +
            "    {\"action\":\"strafe\", \"condition\":\"start\", \"duration\":2.0},\n" +
            "    {\"action\":\"feint\", \"condition\":\"enemy_close\", \"duration\":0.8},\n" +
            "    {\"action\":\"attack\", \"condition\":\"in_attack_range\", \"duration\":0.2},\n" +
            "    {\"action\":\"retreat\", \"condition\":\"after_attack\", \"duration\":1.4}\n" +
            "  ],\n" +
            "  \"ruleChanges\": [\n" +
            "    {\"rule\":\"before_attack\", \"change\":\"prefer_strafe_or_feint\"},\n" +
            "    {\"rule\":\"after_attack\", \"change\":\"retreat_immediately\"},\n" +
            "    {\"rule\":\"avoid_behavior\", \"change\":\"avoid_continuous_attack\"}\n" +
            "  ],\n" +
            "  \"preferredActions\": [\"strafe\", \"feint\", \"attack\", \"retreat\"],\n" +
            "  \"avoidActions\": [\"continuous_attack\", \"face_tank\"],\n" +
            "  \"memoryUpdate\": \"红兽正面反击强，蓝兽应避免连续贴脸。\",\n" +
            "  \"riskLevel\": \"medium\",\n" +
            "  \"tempo\": \"normal\",\n" +
            "  \"approach\": 0.1,\n" +
            "  \"attack\": 0.3,\n" +
            "  \"retreat\": 0.3,\n" +
            "  \"idle\": 0.3,\n" +
            "  \"strafe\": 0.6,\n" +
            "  \"retreatAfterAttack\": 0.8,\n" +
            "  \"counterImpulse\": -0.5,\n" +
            "  \"aggression\": -0.3,\n" +
            "  \"fear\": 0.2,\n" +
            "  \"curiosity\": 0.7,\n" +
            "  \"patience\": 0.6,\n" +
            "  \"explanation\": \"玩家强调别硬拼、骗一下、咬完就跑，因此规划为周旋虚晃后短促攻击，并在攻击后撤离。\"\n" +
            "}";
    }

    string ExtractAssistantContent(string responseText)
    {
        try
        {
            LLMChatResponse response = JsonUtility.FromJson<LLMChatResponse>(responseText);

            if (response != null &&
                response.choices != null &&
                response.choices.Length > 0 &&
                response.choices[0] != null &&
                response.choices[0].message != null)
            {
                return response.choices[0].message.content;
            }
        }
        catch
        {
        }

        return responseText;
    }

    string ExtractFirstJsonObject(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        int start = text.IndexOf('{');
        int end = text.LastIndexOf('}');

        if (start < 0 || end < 0 || end <= start)
        {
            return "";
        }

        return text.Substring(start, end - start + 1);
    }

    void ClampAdviceData(LLMAdviceData data)
    {
        if (data == null)
        {
            return;
        }

        data.approach = Mathf.Clamp(data.approach, -1f, 1f);
        data.attack = Mathf.Clamp(data.attack, -1f, 1f);
        data.retreat = Mathf.Clamp(data.retreat, -1f, 1f);
        data.idle = Mathf.Clamp(data.idle, -1f, 1f);
        data.strafe = Mathf.Clamp(data.strafe, -1f, 1f);
        data.retreatAfterAttack = Mathf.Clamp(data.retreatAfterAttack, -1f, 1f);
        data.counterImpulse = Mathf.Clamp(data.counterImpulse, -1f, 1f);
        data.aggression = Mathf.Clamp(data.aggression, -1f, 1f);
        data.fear = Mathf.Clamp(data.fear, -1f, 1f);
        data.curiosity = Mathf.Clamp(data.curiosity, -1f, 1f);
        data.patience = Mathf.Clamp(data.patience, -1f, 1f);

        if (string.IsNullOrWhiteSpace(data.strategyName))
        {
            data.strategyName = "临场战术";
        }

        if (string.IsNullOrWhiteSpace(data.intention))
        {
            data.intention = "根据玩家建议调整蓝兽的战术白板。";
        }

        if (data.actionSequence == null)
        {
            data.actionSequence = new LLMActionStep[0];
        }

        if (data.ruleChanges == null)
        {
            data.ruleChanges = new LLMRuleChange[0];
        }

        if (data.preferredActions == null)
        {
            data.preferredActions = new string[0];
        }

        if (data.avoidActions == null)
        {
            data.avoidActions = new string[0];
        }

        if (string.IsNullOrWhiteSpace(data.riskLevel))
        {
            data.riskLevel = "medium";
        }

        if (string.IsNullOrWhiteSpace(data.tempo))
        {
            data.tempo = "normal";
        }

        if (string.IsNullOrWhiteSpace(data.memoryUpdate))
        {
            data.memoryUpdate = "本场建议已被记录。";
        }

        if (string.IsNullOrWhiteSpace(data.explanation))
        {
            data.explanation = "LLM 已生成战术白板。";
        }
    }
}
