using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    public TextMeshProUGUI livesText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI distanceText;
    public TextMeshProUGUI speedText;
    
    PlayerCar player;
    
    void Start()
    {
        player = FindFirstObjectByType<PlayerCar>();
    }
    
    void Update()
    {
        if (GameManager.Instance == null)
        {
            return;
        }
        
        // actualizar vidas
        if (livesText != null)
        {
            livesText.text = "Vidas: " + GameManager.Instance.CurrentLives + "/" + GameManager.Instance.MaxLives;
        }
        
        // actualizar puntos
        if (scoreText != null)
        {
            scoreText.text = "Puntuación: " + GameManager.Instance.Score;
        }
        
        // actualizar distancia
        if (distanceText != null)
        {
            float dist = GameManager.Instance.DistanceKm;
            distanceText.text = "Distancia: " + dist.ToString("F1") + " km";
        }
        
        // actualizar velocidad
        if (speedText != null && player != null)
        {
            float speedKmh = player.RB.linearVelocity.magnitude * GameManager.SPEED_SCALE_FACTOR;
            int speed = (int)speedKmh;
            speedText.text = "Velocidad: " + speed + " km/h";
        }
    }
}
