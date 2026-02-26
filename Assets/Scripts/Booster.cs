using UnityEngine;

// los 3 tipos de boosters que hay en el juego
public enum BoosterType
{
    Flight,
    Invincible,
    Missile
}

public class Booster : MonoBehaviour
{
    public BoosterType boosterType;
    public float rotationSpeed = 100f;
    
    void Start()
    {
        // configurar el rigidbody
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;
        
        // hacer que los colliders sean triggers
        Collider[] cols = GetComponentsInChildren<Collider>();
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].isTrigger = true;
        }
    }
    
    void Update()
    {
        // rotar el booster para que se vea bonito
        transform.Rotate(0, rotationSpeed * Time.deltaTime, 0);
    }
    
    void OnTriggerEnter(Collider other)
    {
        // buscar si el que toco el booster es el jugador
        PlayerCar player = other.GetComponentInParent<PlayerCar>();
        if (player == null)
        {
            return;
        }
        
        // conseguir el componente que maneja los boosters
        BoosterManager manager = player.GetComponent<BoosterManager>();
        if (manager == null)
        {
            return;
        }
        
        // activar el booster segun el tipo
        if (boosterType == BoosterType.Flight)
        {
            manager.ActivateFlightBooster();
        }
        else if (boosterType == BoosterType.Invincible)
        {
            manager.ActivateInvincibleBooster();
        }
        else if (boosterType == BoosterType.Missile)
        {
            manager.ActivateMissileBooster();
        }
        
        // eliminar el booster
        Destroy(gameObject);
    }
}
