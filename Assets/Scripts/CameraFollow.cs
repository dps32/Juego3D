using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    
    // posicion de la camara cuando el coche va lento
    public Vector3 nearOffset = new Vector3(0f, 2.2f, -5.0f);
    // posicion de la camara cuando el coche va rapido
    public Vector3 farOffset = new Vector3(0f, 3.5f, -6.5f);
    
    public Rigidbody targetRb;
    public float maxSpeedKmh = 160f;
    public float extraDistance = 0.5f;
    public float extraHeight = 0.4f;
    
    // fov de la camara
    public float normalFov = 66f;
    public float fastFov = 86f;
    public float fovSmoothSpeed = 6f;
    
    public float maxBackDistance = -7.5f;
    public float followSpeed = 8f;
    public float rotationSpeed = 9f;
    
    Vector3 velocity;
    Camera cam;
    
    void Start()
    {
        if (target != null && targetRb == null)
        {
            targetRb = target.GetComponent<Rigidbody>();
        }
        
        cam = GetComponent<Camera>();
    }
    
    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }
        
        if (targetRb == null)
        {
            targetRb = target.GetComponent<Rigidbody>();
        }
        
        // calcular velocidad actual
        float speedKmh = 0f;
        if (targetRb != null)
        {
            speedKmh = targetRb.linearVelocity.magnitude * 3.6f;
        }
        
        // calcular que tan rapido va (0 = lento, 1 = muy rapido)
        float speedPercent = speedKmh / maxSpeedKmh;
        if (speedPercent > 1f)
        {
            speedPercent = 1f;
        }
        speedPercent = Mathf.SmoothStep(0f, 1f, speedPercent);
        
        // mezclar entre posicion cerca y lejos
        Vector3 offset = Vector3.Lerp(nearOffset, farOffset, speedPercent);
        offset.y = offset.y + (extraHeight * speedPercent);
        
        // no dejar que la camara se vaya muy atras
        if (offset.z < maxBackDistance)
        {
            offset.z = maxBackDistance;
        }
        
        // calcular posicion deseada
        Vector3 desiredPos = target.position + target.TransformDirection(offset);
        
        // mover suavemente hacia el valor actual
        float smoothTime = 1f / followSpeed;
        transform.position = Vector3.SmoothDamp(transform.position, desiredPos, ref velocity, smoothTime);
        
        // rotar para mirar al coche
        Vector3 lookAt = target.position + (target.forward * 4f);
        Quaternion lookRotation = Quaternion.LookRotation(lookAt - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, Time.deltaTime * rotationSpeed);
        
        // cambiar FOV segun velocidad
        if (cam != null)
        {
            float targetFov = Mathf.Lerp(normalFov, fastFov, speedPercent);
            float fovT = 1f - Mathf.Exp(-Time.deltaTime * fovSmoothSpeed);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, fovT);
        }
    }
}
