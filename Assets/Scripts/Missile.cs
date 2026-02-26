using UnityEngine;

public class Missile : MonoBehaviour
{
    public float speed;
    public float maxDistance;
    
    Vector3 startPos;
    float traveled = 0f;
    
    void Start()
    {
        startPos = transform.position;
        
        // configurar rigidbody
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;
        
        // hacer colliders trigger
        Collider[] cols = GetComponentsInChildren<Collider>();
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].isTrigger = true;
        }
        
        gameObject.SetActive(true);
    }
    
    void Update()
    {
        // moverse hacia adelante
        float moveDistance = speed * Time.deltaTime;
        transform.position += transform.forward * moveDistance;
        traveled += moveDistance;
        
        // destruir si se paso de la distancia maxima
        if (traveled >= maxDistance)
        {
            Destroy(gameObject);
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        // ver si toco un vehiculo de trafico
        TrafficVehicle traffic = other.GetComponentInParent<TrafficVehicle>();
        if (traffic != null && !traffic.IsFlying)
        {
            // ver si es bicicleta
            LightTrafficFlyer bike = traffic.GetComponent<LightTrafficFlyer>();
            if (bike != null)
            {
                bike.Fly();
            }
            else
            {
                traffic.Fly();
            }
        }
    }
}
