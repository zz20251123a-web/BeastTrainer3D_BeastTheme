using UnityEngine;

public class BeastAutoMove : MonoBehaviour
{
    public Transform target;
    public float moveSpeed = 2f;
    public float stopDistance = 1.5f;

    void Update()
    {
        if (target == null)
        {
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);

        if (distance > stopDistance)
        {
            Vector3 direction = target.position - transform.position;
            direction.y = 0;
            direction.Normalize();

            transform.position += direction * moveSpeed * Time.deltaTime;
            transform.forward = direction;
        }
    }
}
