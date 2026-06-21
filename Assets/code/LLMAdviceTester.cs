using UnityEngine;

public class LLMAdviceTester : MonoBehaviour
{
    public LLMAdviceClient llmClient;
    public string testAdvice = "别头铁，骗他一下，咬完就跑";
    public KeyCode testKey = KeyCode.L;

    private bool isRequesting = false;

    void Update()
    {
        if (Input.GetKeyDown(testKey))
        {
            TestLLMAdvice();
        }
    }

    public void TestLLMAdvice()
    {
        if (isRequesting)
        {
            Debug.Log("LLM 正在请求中，请稍等。");
            return;
        }

        if (llmClient == null)
        {
            Debug.LogError("LLMAdviceTester 缺少 LLMAdviceClient 引用。");
            return;
        }

        StartCoroutine(TestRoutine());
    }

    System.Collections.IEnumerator TestRoutine()
    {
        isRequesting = true;

        yield return llmClient.RequestAdvice(testAdvice, (success, data, message) =>
        {
            Debug.Log(message);

            if (success && data != null)
            {
                Debug.Log(
                    "LLM 建议参数：" +
                    "靠近=" + data.approach +
                    "，攻击=" + data.attack +
                    "，后退=" + data.retreat +
                    "，观察=" + data.idle +
                    "，侧绕=" + data.strafe +
                    "，攻击后后退=" + data.retreatAfterAttack +
                    "，反击冲动=" + data.counterImpulse +
                    "，攻击性=" + data.aggression +
                    "，谨慎=" + data.fear +
                    "，好奇=" + data.curiosity +
                    "，耐心=" + data.patience +
                    "，解释=" + data.explanation
                );
            }
        });

        isRequesting = false;
    }
}
