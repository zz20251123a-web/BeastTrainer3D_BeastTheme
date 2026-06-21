using UnityEngine;

public class BattleCameraFollow : MonoBehaviour
{
    public Transform blueBeast;
    public Transform redBeast;

    public Vector3 cameraOffset = new Vector3(0f, 8f, -9f);
    public float followSpeed = 4f;
    public float lookHeight = 1f;
    public float distanceZoomFactor = 0.45f;
    public float minZoomDistance = 0f;
    public float maxZoomDistance = 8f;

    void LateUpdate()
    {
        if (blueBeast == null || redBeast == null)
        {
            return;
        }

        Vector3 center = (blueBeast.position + redBeast.position) * 0.5f;
        float beastDistance = Vector3.Distance(blueBeast.position, redBeast.position);

        float zoom = Mathf.Clamp(beastDistance * distanceZoomFactor, minZoomDistance, maxZoomDistance);
        Vector3 zoomOffset = cameraOffset.normalized * zoom;

        Vector3 targetPosition = center + cameraOffset + zoomOffset;
        transform.position = Vector3.Lerp(transform.position, targetPosition, followSpeed * Time.deltaTime);

        Vector3 lookTarget = center + Vector3.up * lookHeight;
        transform.LookAt(lookTarget);
    }
}