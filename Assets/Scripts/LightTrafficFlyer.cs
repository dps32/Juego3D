using UnityEngine;

// para bicicletas que vuelan cuando las golpeas
public class LightTrafficFlyer : MonoBehaviour
{
    public float minHitSpeedKmh = 60f;
    public float upForce = 6.5f;
    public float forwardForce = 3.5f;
    public float sideForce = 2.0f;
    public float spinForce = 8.0f;
    public float destroyAfter = 20.0f;
    
    Rigidbody rb;
    bool isFlying;
    
    void Start()
    {
        rb = GetComponentInChildren<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        
        // configurar como bicicleta
        TrafficVehicle tv = GetComponent<TrafficVehicle>();
        if (tv != null)
        {
            tv.isGhost = true;
            tv.minGap = 1.0f;
            tv.timeGap = 0.35f;
            tv.emergencyGap = 0.35f;
            tv.lookAhead = 25f;
            tv.canFly = true;
        }
        
        // hacer colliders trigger
        Collider[] cols = GetComponentsInChildren<Collider>();
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].isTrigger = true;
        }
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (isFlying)
        {
            return;
        }
        
        // ver si fue el jugador
        PlayerCar player = other.GetComponentInParent<PlayerCar>();
        if (player == null)
        {
            return;
        }
        
        // ver si iba rapido
        float speedKmh = player.RB.linearVelocity.magnitude * 3.6f;
        if (speedKmh < minHitSpeedKmh)
        {
            return;
        }
        
        Fly();
    }
    
    public void Fly()
    {
        if (isFlying)
        {
            return;
        }
        isFlying = true;
        
        // sumar punto
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(1);
        }
        
        // desactivar el script de trafico
        TrafficVehicle tv = GetComponent<TrafficVehicle>();
        if (tv != null)
        {
            tv.enabled = false;
        }
        
        // activar fisica
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        
        // cambiar layer
        SetLayer(gameObject, LayerMask.NameToLayer("Default"));
        
        // aplicar fuerza hacia arriba
        Vector3 force = Vector3.zero;
        force += Vector3.up * upForce * 3f;
        force += transform.forward * forwardForce;
        force += transform.right * Random.Range(-sideForce, sideForce);
        
        rb.AddForce(force, ForceMode.Impulse);
        
        // hacer que gire
        Vector3 spin = new Vector3(
            Random.Range(-spinForce, spinForce),
            Random.Range(-spinForce, spinForce),
            Random.Range(-spinForce, spinForce)
        );
        rb.AddTorque(spin, ForceMode.Impulse);
        
        // destruir despues de un tiempo
        Destroy(gameObject, destroyAfter);
    }
    
    // cambiar layer de forma recursiva
    void SetLayer(GameObject obj, int layer)
    {
        obj.layer = layer;
        for (int i = 0; i < obj.transform.childCount; i++)
        {
            SetLayer(obj.transform.GetChild(i).gameObject, layer);
        }
    }
}
