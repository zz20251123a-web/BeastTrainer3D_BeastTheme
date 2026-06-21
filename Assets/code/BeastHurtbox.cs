using UnityEngine;

public class BeastHurtbox : MonoBehaviour
{
    public BeastHealth ownerHealth;

    void Awake()
    {
        if (ownerHealth == null)
        {
            ownerHealth = GetComponentInParent<BeastHealth>();
        }
    }
}
