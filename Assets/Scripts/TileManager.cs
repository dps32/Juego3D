using System.Collections.Generic;
using UnityEngine;

public class TileManager : MonoBehaviour
{
    public Transform player;
    public GameObject roadTilePrefab;
    public int tilesOnScreen = 10;
    public float tileOverlap = 0f;
    
    // Boosters
    public GameObject flightBoosterPrefab;
    public GameObject invincibleBoosterPrefab;
    public GameObject missileBoosterPrefab;
    public float boosterChance = 10f;
    public float laneWidth = 4f;
    public float boosterHeight = 1f;
    
    List<GameObject> tiles = new List<GameObject>();
    
    void Start()
    {
        // crear los tiles iniciales
        for (int i = 0; i < tilesOnScreen; i++)
        {
            CreateTile();
        }
    }
    
    void Update()
    {
        if (player == null || tiles.Count < 2)
        {
            return;
        }
        
        // ver si el jugador paso el segundo tile
        Transform endPoint = tiles[1].transform.Find("EndPoint");
        if (endPoint == null)
        {
            return;
        }
        
        if (player.position.z > endPoint.position.z)
        {
            CreateTile();
            RemoveOldTile();
        }
    }
    
    void CreateTile()
    {
        Vector3 position = Vector3.zero;
        
        // si ya hay tiles, poner el nuevo despues del ultimo
        if (tiles.Count > 0)
        {
            GameObject lastTile = tiles[tiles.Count - 1];
            
            Transform endPoint = lastTile.transform.Find("EndPoint");
            if (endPoint != null)
            {
                position = endPoint.position;
            }
            else
            {
                // si no tiene EndPoint, calcular usando el tamaño
                Renderer renderer = lastTile.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    float length = renderer.bounds.size.z;
                    position = lastTile.transform.position + new Vector3(0, 0, length);
                }
            }
        }
        
        // ajustar overlap si hace falta
        if (tileOverlap != 0f)
        {
            position.z -= tileOverlap;
        }
        
        GameObject tile = Instantiate(roadTilePrefab, position, Quaternion.identity);
        tiles.Add(tile);
        
        // intentar crear un booster
        TryCreateBooster(tile);
    }
    
    void TryCreateBooster(GameObject tile)
    {
        // ver si debemos crear un booster (por probabilidad)
        float random = Random.Range(0f, 100f);
        if (random > boosterChance)
        {
            return;
        }
        
        // contar cuantos tipos hay disponibles
        int available = 0;
        if (flightBoosterPrefab != null) available++;
        if (invincibleBoosterPrefab != null) available++;
        if (missileBoosterPrefab != null) available++;
        
        if (available == 0)
        {
            return;
        }
        
        // elegir uno al azar
        GameObject prefab = null;
        int choice = Random.Range(0, available);
        int current = 0;
        
        if (flightBoosterPrefab != null)
        {
            if (current == choice) prefab = flightBoosterPrefab;
            current++;
        }
        
        if (invincibleBoosterPrefab != null && prefab == null)
        {
            if (current == choice) prefab = invincibleBoosterPrefab;
            current++;
        }
        
        if (missileBoosterPrefab != null && prefab == null)
        {
            if (current == choice) prefab = missileBoosterPrefab;
        }
        
        // calcular posicion del booster
        int lane = Random.Range(-1, 2); // -1, 0, o 1
        float x = lane * laneWidth;
        
        // calcular Z en el centro del tile
        Transform endPoint = tile.transform.Find("EndPoint");
        float length = 100f;
        
        if (endPoint != null)
        {
            length = Vector3.Distance(tile.transform.position, endPoint.position);
        }
        else
        {
            Renderer renderer = tile.GetComponentInChildren<Renderer>();
            if (renderer != null)
            {
                length = renderer.bounds.size.z;
            }
        }
        
        float z = tile.transform.position.z + (length * 0.5f);
        float y = tile.transform.position.y + boosterHeight;
        
        Vector3 boosterPos = new Vector3(x, y, z);
        
        // crear el booster como hijo del tile
        GameObject booster = Instantiate(prefab, boosterPos, Quaternion.identity, tile.transform);
    }
    
    void RemoveOldTile()
    {
        Destroy(tiles[0]);
        tiles.RemoveAt(0);
    }
}
