using UnityEngine;

public class TrainingReward : MonoBehaviour
{
    public float totalReward = 0f;
    public bool showRewardLog = false;

    public void AddReward(float reward, string reason)
    {
        totalReward += reward;

        if (showRewardLog)
        {
            Debug.Log(gameObject.name + " 获得奖励：" + reward + "，原因：" + reason + "，总分：" + totalReward);
        }
    }

    public void ResetReward()
    {
        totalReward = 0f;
    }
}