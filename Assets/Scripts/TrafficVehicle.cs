using UnityEngine;

public class TrafficVehicle : MonoBehaviour
{
    public TrafficManager manager;
    public Transform player;
    public LayerMask trafficMask;
    
    public float roadWidth = 12f;
    public int laneCount = 3;
    public float roadCenterX = 0f;
    
    public int currentLane = 1;
    public float fixedY = 3f;
    
    // velocidad
    public float cruiseSpeed = 25f;
    public float minSpeed = 15f;
    public float maxAccel = 3.5f;
    public float maxDecel = 8.5f;
    
    // seguir al vehiculo de adelante
    public float lookAhead = 55f;
    public float minGap = 6.0f;
    public float timeGap = 1.2f;
    public float emergencyGap = 1.2f;
    
    // seguir el carril
    public float laneFollowSpeed = 0.75f;
    
    // margenes de seguridad
    public float sidePadding = 0.25f;
    public float frontPadding = 0.35f;
    
    // Para bicicletas
    public bool isGhost = false;
    
    // Vuelo
    public bool canFly = false;
    public float upForce = 6.5f;
    public float forwardForce = 3.5f;
    public float sideForce = 2.0f;
    public float spinForce = 8.0f;
    public float destroyBehindPlayer = 25f;
    
    // caida (anti-fila de 3)
    public float fallSideForce = 8.5f;
    public float fallForwardForce = 2.0f;
    public float fallSpinForce = 10.0f;
    public float destroyAfterFall = 12.0f;
    
    float speed;
    float baseCruiseSpeed;
    bool initialized;
    bool snapped;
    bool flying;
    bool falling;
    
    Rigidbody rb;
    Renderer vehicleRenderer;
    Collider vehicleCollider;
    
    public float CurrentSpeed { get { return speed; } }
    public bool IsFlying { get { return flying; } }
    public bool IsFalling { get { return falling; } }
    
    void Start()
    {
        vehicleRenderer = GetComponentInChildren<Renderer>();
        vehicleCollider = GetComponentInChildren<Collider>();
        
        rb = GetComponentInChildren<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        
        // asegurar orientacion correcta
        transform.rotation = Quaternion.Euler(0f, 0f, 0f);
        
        // altura fija - usar fixedY en vez de hardcodear
        Vector3 pos = transform.position;
        pos.y = fixedY;
        transform.position = pos;
    }
    
    public void InitSpeed(float speedMs)
    {
        cruiseSpeed = speedMs;
        baseCruiseSpeed = speedMs;
        speed = speedMs;
        initialized = true;
    }
    
    void LateUpdate()
    {
        if (!snapped)
        {
            AdjustToGround();
            snapped = true;
        }
    }
    
    void Update()
    {
        if (flying || falling)
        {
            if (player != null && transform.position.z < player.position.z - destroyBehindPlayer)
            {
                Destroy(gameObject);
            }
            return;
        }
        
        if (!initialized)
        {
            baseCruiseSpeed = cruiseSpeed;
            speed = Mathf.Max(minSpeed, cruiseSpeed);
            initialized = true;
        }
        
        float dt = Time.deltaTime;
        
        Vector3 pos = transform.position;
        pos.y = fixedY;
        
        Bounds myBounds = GetBounds(pos);
        FrontVehicle front = FindFrontVehicle(myBounds);
        
        // calcular la velocidad objetivo
        float targetSpeed = baseCruiseSpeed;
        
        if (front.exists)
        {
            float desiredGap = minGap + speed * timeGap;
            
            if (front.gap <= emergencyGap)
            {
                // emergencia - igualar velocidad del de adelante
                targetSpeed = Mathf.Max(minSpeed, front.speed * 0.9f);
            }
            else if (front.gap < desiredGap)
            {
                // reducir velocidad poco a poco
                float ratio = front.gap / desiredGap;
                if (ratio > 1f) ratio = 1f;
                float frontSpeed = Mathf.Max(minSpeed, front.speed);
                targetSpeed = Mathf.Lerp(minSpeed, frontSpeed, ratio);
            }
            
            if (front.overlap > 0f)
            {
                // sobrelapado - vel minima
                targetSpeed = minSpeed;
            }
        }
        
        // nunca bajar de velocidad minima
        targetSpeed = Mathf.Max(minSpeed, targetSpeed);
        
        // acelerar o frenar suavemente
        if (speed < targetSpeed)
        {
            speed = Mathf.Min(targetSpeed, speed + maxAccel * dt);
        }
        else
        {
            speed = Mathf.Max(targetSpeed, speed - maxDecel * dt);
        }
        
        // asegurar velocidad minima
        speed = Mathf.Max(minSpeed, speed);
        
        // calcular movimiento
        float moveZ = speed * dt;
        
        if (front.exists && front.overlap > 0f)
        {
            // reducir overlap poco a poco
            float pushBack = Mathf.Min(front.overlap * 0.5f, 0.4f);
            pos.z -= pushBack * dt;
        }
        else if (front.exists && front.gap < minGap)
        {
            // limitar movimiento si esta muy cerca
            float safeMove = Mathf.Max(minSpeed * dt * 0.5f, front.gap - frontPadding);
            moveZ = Mathf.Min(moveZ, safeMove);
        }
        
        pos.z += moveZ;
        
        // seguir el carril
        float laneX = GetLaneX(currentLane);
        float smoothFactor = 1f - Mathf.Exp(-dt * laneFollowSpeed);
        pos.x = Mathf.Lerp(pos.x, laneX, smoothFactor);
        
        transform.position = pos;
    }
    
    void AdjustToGround()
    {
        Bounds bounds = GetBounds(transform.position);
        float difference = fixedY - bounds.min.y;
        if (Mathf.Abs(difference) > 0.0005f)
        {
            transform.position += new Vector3(0f, difference, 0f);
        }
    }
    
    // estructura para info del vehiculo adelante
    struct FrontVehicle
    {
        public bool exists;
        public float gap;
        public float speed;
        public float overlap;
    }
    
    // buscar el vehiculo de adelante
    FrontVehicle FindFrontVehicle(Bounds myBounds)
    {
        FrontVehicle info = new FrontVehicle();
        info.exists = false;
        info.gap = float.MaxValue;
        info.speed = Mathf.Max(minSpeed, baseCruiseSpeed);
        info.overlap = 0f;
        
        Vector3 center = myBounds.center + new Vector3(0f, 0f, lookAhead * 0.5f);
        Vector3 size = new Vector3((roadWidth * 0.5f) + 0.5f, 2.0f, lookAhead * 0.5f);
        
        Collider[] hits = Physics.OverlapBox(center, size, Quaternion.identity, trafficMask, QueryTriggerInteraction.Collide);
        
        float myMaxZ = myBounds.max.z;
        float myMinX = myBounds.min.x - sidePadding;
        float myMaxX = myBounds.max.x + sidePadding;
        
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null)
            {
                continue;
            }
            
            if (col.transform == transform || col.transform.IsChildOf(transform))
            {
                continue;
            }
            
            TrafficVehicle other = col.GetComponentInParent<TrafficVehicle>();
            if (other == null)
            {
                continue;
            }
            
            if (!isGhost && other.isGhost)
            {
                continue;
            }
            
            if (other.IsFlying || other.IsFalling)
            {
                continue;
            }
            
            Bounds otherBounds = other.GetBounds(other.transform.position);
            
            // ver si hay overlap en X
            bool xOverlap = !(otherBounds.max.x < myMinX || otherBounds.min.x > myMaxX);
            if (!xOverlap)
            {
                continue;
            }
            
            float gap = otherBounds.min.z - myMaxZ;
            float overlap = (myMaxZ > otherBounds.min.z) ? (myMaxZ - otherBounds.min.z) : 0f;
            
            if (overlap > 0f)
            {
                info.exists = true;
                info.overlap = Mathf.Max(info.overlap, overlap);
                info.gap = Mathf.Min(info.gap, gap);
                info.speed = Mathf.Max(minSpeed * 0.5f, other.CurrentSpeed);
                continue;
            }
            
            if (gap >= 0f && gap < info.gap)
            {
                info.exists = true;
                info.gap = gap;
                info.speed = Mathf.Max(minSpeed * 0.5f, other.CurrentSpeed);
                info.overlap = 0f;
            }
        }
        
        return info;
    }
    
    Bounds GetBounds(Vector3 fallbackPos)
    {
        if (vehicleCollider != null)
        {
            return vehicleCollider.bounds;
        }
        
        if (vehicleRenderer != null)
        {
            return vehicleRenderer.bounds;
        }
        
        return new Bounds(fallbackPos + Vector3.up * 0.5f, new Vector3(2f, 2f, 5f));
    }
    
    float GetLaneX(int lane)
    {
        float laneWidth = roadWidth / laneCount;
        float leftEdge = roadCenterX - (roadWidth * 0.5f);
        return leftEdge + (laneWidth * 0.5f) + laneWidth * lane;
    }
    
    // tirarse al vacio (derecha = +1, izquierda = -1)
    public void FallOff(int dir)
    {
        if (flying || falling)
        {
            return;
        }
        
        falling = true;
        
        // sumar punto (opcional, lo dejo por si te apetece el caos)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(1);
        }
        
        // desactivar el movimiento del trafico
        enabled = false;
        
        // activar fisica
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        
        SetLayer(gameObject, LayerMask.NameToLayer("Default"));
        
        // empujon lateral para salirse de la carretera
        Vector3 force = Vector3.zero;
        force += transform.right * (fallSideForce * Mathf.Sign(dir));
        force += transform.forward * fallForwardForce;
        rb.AddForce(force, ForceMode.Impulse);
        
        // girito para que no parezca un elevador
        Vector3 spin = new Vector3(
            Random.Range(-fallSpinForce, fallSpinForce),
            Random.Range(-fallSpinForce, fallSpinForce),
            Random.Range(-fallSpinForce, fallSpinForce)
        );
        rb.AddTorque(spin, ForceMode.Impulse);
        
        // destruir despues de un tiempo
        Destroy(gameObject, destroyAfterFall);
    }
    
    
    public void Fly()
    {
        if (flying)
        {
            return;
        }
        flying = true;
        
        // sumar punto
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(1);
        }
        
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        
        SetLayer(gameObject, LayerMask.NameToLayer("Default"));
        
        // hacer colliders no-trigger y añadir rebote
        Collider[] cols = GetComponentsInChildren<Collider>();
        
        // crear material fisico con rebote
        PhysicsMaterial bounceMaterial = new PhysicsMaterial();
        bounceMaterial.bounciness = 0.7f;
        bounceMaterial.dynamicFriction = 0.3f;
        bounceMaterial.staticFriction = 0.3f;
        bounceMaterial.bounceCombine = PhysicsMaterialCombine.Maximum;
        
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].isTrigger = false;
            
            // no asignar material a WheelCollider
            if (cols[i] is WheelCollider)
            {
                continue;
            }
            
            cols[i].material = bounceMaterial;
        }
        
        // no crear suelo artificial: usar solo los colliders reales de las tiles
        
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
        
        // se destruye cuando quede detras del jugador
    }
    
    void SetLayer(GameObject obj, int layer)
    {
        obj.layer = layer;
        for (int i = 0; i < obj.transform.childCount; i++)
        {
            SetLayer(obj.transform.GetChild(i).gameObject, layer);
        }
    }
}
