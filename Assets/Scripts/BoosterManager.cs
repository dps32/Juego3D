using System.Collections;
using UnityEngine;

public class BoosterManager : MonoBehaviour
{
    // variables del booster de vuelo
    public float flightHeight = 6f;
    public float flightDuration = 7f;
    public float flightRiseTime = 1f;
    public float flightFallTime = 2f;
    public float flightSpeedBoost = 5f;
    
    // variables del booster de invencibilidad
    public float invincibleDuration = 10f;
    public float invincibleSpeedBoost = 1.5f;
    public Material invincibleMaterial;
    public Transform materialTarget;
    public int materialIndex = 2;
    
    // variables del booster de misil
    public GameObject missilePrefab;
    public Transform missileSpawnPoint;
    public float missileSpeed = 800f;
    public float missileMaxDistance = 9000f;
    
    PlayerCar playerCar;
    Rigidbody rb;
    Collider playerCollider;
    Renderer carRenderer;
    Material normalMaterial;
    
    bool flying = false;
    bool invincible = false;
    bool hasMissile = false;
    
    float normalSpeed;
    float startY;
    
    void Start()
    {
        // conseguir componentes
        playerCar = GetComponent<PlayerCar>();
        rb = GetComponent<Rigidbody>();
        playerCollider = GetComponent<Collider>();
        
        // buscar el renderer donde cambiar el material
        if (materialTarget != null)
        {
            carRenderer = materialTarget.GetComponent<Renderer>();
        }
        else
        {
            carRenderer = GetComponentInChildren<Renderer>();
        }
        
        // guardar el material normal
        if (carRenderer != null)
        {
            Material[] mats = carRenderer.materials;
            if (materialIndex < mats.Length)
            {
                normalMaterial = mats[materialIndex];
            }
        }
        
        // guardar la velocidad normal
        if (playerCar != null)
        {
            normalSpeed = playerCar.topSpeedKmh;
        }
    }
    
    public void ActivateFlightBooster()
    {
        if (flying)
        {
            StopAllCoroutines();
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            flying = false;
        }
        
        StartCoroutine(DoFlightBooster());
    }
    
    public void ActivateInvincibleBooster()
    {
        if (invincible)
        {
            StopAllCoroutines();
            RestoreMaterial();
            invincible = false;
        }
        
        StartCoroutine(DoInvincibleBooster());
    }
    
    public void ActivateMissileBooster()
    {
        hasMissile = true;
    }
    
    void Update()
    {
        // si tenemos misil, disparar con E
        if (hasMissile && !flying)
        {
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                if (UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame)
                {
                    ShootMissile();
                    hasMissile = false;
                }
            }
        }
    }
    
    // disparar el misil
    void ShootMissile()
    {
        if (missilePrefab == null)
        {
            return;
        }
        
        Vector3 position;
        Quaternion rotation;
        
        // usar el punto de spawn si existe
        if (missileSpawnPoint != null)
        {
            position = missileSpawnPoint.position;
            rotation = missileSpawnPoint.rotation;
        }
        else
        {
            // sino, poner delante del coche
            position = transform.position + new Vector3(0, 1.5f, 3f);
            rotation = Quaternion.identity;
        }
        
        // crear el misil
        GameObject newMissile = Instantiate(missilePrefab, position, rotation);
        newMissile.SetActive(true);
        
        // quitar el script viejo si tiene
        Missile oldScript = newMissile.GetComponent<Missile>();
        if (oldScript != null)
        {
            DestroyImmediate(oldScript);
        }
        
        // poner el script nuevo con la configuracion
        Missile script = newMissile.AddComponent<Missile>();
        script.speed = missileSpeed;
        script.maxDistance = missileMaxDistance;
    }
    
    // booster de vuelo
    IEnumerator DoFlightBooster()
    {
        flying = true;
        startY = transform.position.y;
        
        // aumentar velocidad
        playerCar.topSpeedKmh = normalSpeed * flightSpeedBoost;
        
        // permitir movimiento en Y
        rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        
        // subir
        float time = 0;
        float startHeight = transform.position.y;
        float targetHeight = startY + flightHeight;
        
        while (time < flightRiseTime)
        {
            time += Time.deltaTime;
            float progress = time / flightRiseTime;
            progress = Mathf.SmoothStep(0f, 1f, progress);
            
            Vector3 pos = rb.position;
            pos.y = Mathf.Lerp(startHeight, targetHeight, progress);
            rb.MovePosition(pos);
            
            yield return null;
        }
        
        // esperar en el aire
        float waitTime = flightDuration - 1f;
        if (waitTime > 0)
        {
            yield return new WaitForSeconds(waitTime);
        }
        
        // reducir velocidad poco a poco
        time = 0;
        float fastSpeed = normalSpeed * flightSpeedBoost;
        
        while (time < 1f)
        {
            time += Time.deltaTime;
            float progress = time / 1f;
            playerCar.topSpeedKmh = Mathf.Lerp(fastSpeed, normalSpeed, progress);
            yield return null;
        }
        
        playerCar.topSpeedKmh = normalSpeed;
        
        // bajar
        time = 0;
        startHeight = transform.position.y;
        
        while (time < flightFallTime)
        {
            time += Time.deltaTime;
            float progress = time / flightFallTime;
            progress = Mathf.SmoothStep(0f, 1f, progress);
            
            Vector3 pos = rb.position;
            pos.y = Mathf.Lerp(startHeight, startY, progress);
            rb.MovePosition(pos);
            
            yield return null;
        }
        
        // volver a bloquear Y
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        
        flying = false;
    }
    
    // booster de invencibilidad
    IEnumerator DoInvincibleBooster()
    {
        invincible = true;
        
        // aumentar velocidad
        playerCar.topSpeedKmh = normalSpeed * invincibleSpeedBoost;
        
        // cambiar material
        ChangeMaterial(invincibleMaterial);
        
        // hacer el collider trigger para pasar a traves
        if (playerCollider != null)
        {
            playerCollider.isTrigger = true;
        }
        
        // esperar casi toda la duracion
        float normalTime = invincibleDuration - 2f;
        if (normalTime > 0)
        {
            yield return new WaitForSeconds(normalTime);
        }
        
        // ultimos 2 segundos: parpadear
        float blinkTime = 0;
        float blinkInterval = 0.2f;
        
        while (blinkTime < 2f)
        {
            blinkTime += Time.deltaTime;
            
            // cambiar entre materiales cada intervalo
            int blinks = Mathf.FloorToInt(blinkTime / blinkInterval);
            bool showInvincible = (blinks % 2 == 0);
            
            if (showInvincible)
            {
                ChangeMaterial(invincibleMaterial);
            }
            else
            {
                ChangeMaterial(normalMaterial);
            }
            
            yield return null;
        }
        
        // restaurar todo
        playerCar.topSpeedKmh = normalSpeed;
        RestoreMaterial();
        
        if (playerCollider != null)
        {
            playerCollider.isTrigger = false;
        }
        
        invincible = false;
    }
    
    // cambiar el material del coche
    void ChangeMaterial(Material newMat)
    {
        if (carRenderer == null || newMat == null)
        {
            return;
        }
        
        Material[] mats = carRenderer.materials;
        if (materialIndex < mats.Length)
        {
            mats[materialIndex] = newMat;
            carRenderer.materials = mats;
        }
    }
    
    // restaurar el material normal
    void RestoreMaterial()
    {
        ChangeMaterial(normalMaterial);
    }
    
    // cuando chocamos con algo en modo invencible
    void OnTriggerEnter(Collider other)
    {
        if (!invincible)
        {
            return;
        }
        
        // buscar vehiculo de trafico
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
    
    // propiedades para saber el estado
    public bool IsFlying { get { return flying; } }
    public bool IsInvincible { get { return invincible; } }
    public bool HasMissile { get { return hasMissile; } }
}
