using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public static float SPEED_SCALE_FACTOR = 3.6f / 2.2f;
    
    public int maxLives = 3;
    public float lifeCooldown = 2f;
    
    int lives;
    int score = 0;
    float distance = 0f;
    float lastZ = 0f;
    float lastLifeTime = -10f;
    
    PlayerCar player;
    
    void Awake()
    {
        // solo puede haber un GameManager
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    
    void Start()
    {
        lives = maxLives;
        score = 0;
        distance = 0f;
        player = FindFirstObjectByType<PlayerCar>();
        
        if (player != null)
        {
            lastZ = player.transform.position.z;
        }
    }
    
    void Update()
    {
        if (player == null)
        {
            return;
        }
        
        // calcular la distancia recorrida
        float currentZ = player.transform.position.z;
        float moved = currentZ - lastZ;
        
        if (moved > 0)
        {
            distance += moved / 1000f; // convertir a km
        }
        
        lastZ = currentZ;
    }
    
    // llamar cuando choca el jugador
    public void OnPlayerCollision(float speedKmh)
    {
        TryLoseLife(speedKmh);
    }
    
    public bool TryLoseLife(float speedKmh)
    {
        if (Time.time - lastLifeTime < lifeCooldown)
        {
            return false;
        }
        
        if (speedKmh < 70f)
        {
            return false;
        }
        
        LoseLife();
        lastLifeTime = Time.time;
        return true;
    }
    
    // sumar puntos
    public void AddScore(int points = 1)
    {
        score += points;
    }
    
    void LoseLife()
    {
        lives--;
        
        if (lives <= 0)
        {
            GameOver();
        }
    }
    
    void GameOver()
    {
        Time.timeScale = 0f;
        StartCoroutine(Restart(2f));
    }
    
    System.Collections.IEnumerator Restart(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        Time.timeScale = 1f;
        
        Destroy(gameObject);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    
    // Getters
    public int CurrentLives { get { return lives; } }
    public int Score { get { return score; } }
    public float DistanceKm { get { return distance; } }
    public int MaxLives { get { return maxLives; } }
}
