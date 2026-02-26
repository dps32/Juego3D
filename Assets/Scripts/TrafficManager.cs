using System.Collections.Generic;
using UnityEngine;

public class TrafficManager : MonoBehaviour
{
    [Header("Referencias")]
    public Transform player;
    public List<GameObject> vehiclePrefabs;
    public GameObject lightVehiclePrefab;
    public LayerMask trafficMask;
    
    [Header("Carretera")]
    public float roadWidth = 12f;
    public int lanes = 3;
    public float roadCenter = 0f;
    public float segmentLength = 500f;
    public int segmentsAhead = 4;
    public float vehicleHeight = 0.5f;
    
    [Header("Densidad de trafico")]
    public float density = 0.45f;
    public float minGap = 12f;
    public float randomGap = 8f;
    public float frontPadding = 18f;
    public float sizeBias = 1.6f;
    public int freeLanes = 1;
    public float slotRandomness = 2.0f;
    
    [Header("Velocidades")]
    public float trafficMinKmh = 55f;
    public float trafficMaxKmh = 110f;
    public float lightMinKmh = 65f;
    public float lightMaxKmh = 85f;
    
    [Header("Bicicletas")]
    public float lightGroupChancePerSegment = 0.35f;
    public int lightGroupMin = 1;
    public int lightGroupMax = 7;
    public float lightGroupSpacingZ = 2.4f;
    
    [Header("Limites")]
    public int maxVehiclesAlive = 80;
    public float despawnBehind = 60f;
    
    [Header("Anti-fila de 3")]
    public float wallCheckInterval = 0.5f;
    public float wallZoneSize = 6.0f;
    
    List<TrafficVehicle> vehicles = new List<TrafficVehicle>();
    HashSet<int> filledSegments = new HashSet<int>();
    List<VehicleData> vehicleData = new List<VehicleData>();
    float totalWeight = 0f;
    float averageLength = 6f;
    float lastWallCheck;
    
    // estructura para guardar info de vehiculos
    struct VehicleData
    {
        public GameObject prefab;
        public float length;
        public float weight;
    }
    
    void Start()
    {
        if (player == null || vehiclePrefabs.Count == 0)
        {
            return;
        }
        
        PrepareVehicleData();
        
        // crear trafico inicial
        int startSegment = Mathf.FloorToInt(player.position.z / segmentLength);
        for (int i = 0; i <= segmentsAhead; i++)
        {
            FillSegment(startSegment + i);
        }
    }
    
    void Update()
    {
        if (player == null || vehiclePrefabs.Count == 0)
        {
            return;
        }
        
        // limpiar vehiculos que quedaron atras
        for (int i = vehicles.Count - 1; i >= 0; i--)
        {
            if (vehicles[i] == null)
            {
                vehicles.RemoveAt(i);
                continue;
            }
            
            if (vehicles[i].transform.position.z < player.position.z - despawnBehind)
            {
                Destroy(vehicles[i].gameObject);
                vehicles.RemoveAt(i);
            }
        }
        
        // crear nuevo segmento si hace falta
        int currentSegment = Mathf.FloorToInt(player.position.z / segmentLength);
        FillSegment(currentSegment + segmentsAhead);
        
        // limpiar segmentos viejos
        int minSegment = currentSegment - 6;
        filledSegments.RemoveWhere(s => s < minSegment);
        
        // si aparece una pared de 3 carriles, uno cae al vacio y ya
        if (Time.time > lastWallCheck + wallCheckInterval)
        {
            lastWallCheck = Time.time;
            ResolveThreeWideWalls();
        }
    }
    
    // preparar datos de vehiculos
    void PrepareVehicleData()
    {
        vehicleData.Clear();
        totalWeight = 0f;
        
        float totalLength = 0f;
        int count = 0;
        
        for (int i = 0; i < vehiclePrefabs.Count; i++)
        {
            GameObject prefab = vehiclePrefabs[i];
            if (prefab == null)
            {
                continue;
            }
            
            float length = MeasureLength(prefab);
            totalLength += length;
            count++;
            
            // calcular peso (vehiculos mas pequeños aparecen mas)
            float weight = 1f / Mathf.Pow(Mathf.Max(3f, length), sizeBias);
            
            VehicleData data = new VehicleData();
            data.prefab = prefab;
            data.length = length;
            data.weight = weight;
            
            vehicleData.Add(data);
            totalWeight += weight;
        }
        
        averageLength = (count > 0) ? (totalLength / count) : 6f;
        if (totalWeight <= 0f) totalWeight = 1f;
    }
    
    // medir el largo del vehiculo
    float MeasureLength(GameObject prefab)
    {
        GameObject temp = Instantiate(prefab);
        temp.transform.position = new Vector3(10000f, 10000f, 10000f);
        temp.transform.rotation = Quaternion.identity;
        
        Renderer renderer = temp.GetComponentInChildren<Renderer>();
        float length = 6f;
        
        if (renderer != null)
        {
            length = Mathf.Max(4f, renderer.bounds.size.z);
        }
        
        Destroy(temp);
        return length;
    }
    
    // elegir vehiculo aleatorio segun peso
    VehicleData PickRandomVehicle()
    {
        float random = Random.value * totalWeight;
        float accumulated = 0f;
        
        for (int i = 0; i < vehicleData.Count; i++)
        {
            accumulated += vehicleData[i].weight;
            if (random <= accumulated)
            {
                return vehicleData[i];
            }
        }
        
        return vehicleData[vehicleData.Count - 1];
    }
    
    // llenar un segmento con vehiculos
    void FillSegment(int segment)
    {
        if (vehicles.Count >= maxVehiclesAlive)
        {
            return;
        }
        
        if (filledSegments.Contains(segment))
        {
            return;
        }
        
        filledSegments.Add(segment);
        
        float startZ = segment * segmentLength;
        float endZ = startZ + segmentLength;
        
        // ver si es el segmento actual del jugador
        bool isPlayerSegment = Mathf.FloorToInt(player.position.z / segmentLength) == segment;
        
        float usableStart = startZ + 2f;
        if (isPlayerSegment)
        {
            usableStart = Mathf.Max(usableStart, startZ + frontPadding);
        }
        
        float usableEnd = endZ - 2f;
        if (usableEnd <= usableStart)
        {
            return;
        }
        
        // intentar crear grupo de bicicletas
        TryCreateBikeGroup(segment, usableStart, usableEnd);
        
        // crear slots para vehiculos usando settings configuradas
        float currentZ = usableStart;
        int slotCount = 0;
        int createdInSegment = 0;
        
        int maxLanesPerSlot = Mathf.Clamp(lanes - freeLanes, 1, lanes);
        float avgSpacing = minGap + (randomGap * 0.5f);
        int estimatedSlots = Mathf.Max(1, Mathf.FloorToInt((usableEnd - usableStart) / avgSpacing));
        float densityBoost = 1.5f;
        int desiredVehicles = Mathf.Clamp(
            Mathf.RoundToInt(estimatedSlots * density * densityBoost * Mathf.Min(2, maxLanesPerSlot)),
            4,
            maxVehiclesAlive
        );
        
        while (currentZ < usableEnd)
        {
            if (vehicles.Count >= maxVehiclesAlive)
            {
                return;
            }
            
            // usar minGap y randomGap de las settings
            float spacing = minGap + Random.Range(0f, randomGap);
            float slotZ = currentZ + spacing;
            
            // aplicar slotRandomness
            slotZ += Random.Range(-slotRandomness, slotRandomness);
            
            if (slotZ >= usableEnd)
            {
                break;
            }
            
            // elegir carriles para este slot usando density
            // NUNCA permitir mas de 2 carriles ocupados por slot para siempre dejar paso
            List<int> chosenLanes = new List<int>();
            
            float remainingDistance = usableEnd - slotZ;
            int remainingSlots = Mathf.Max(1, Mathf.FloorToInt(remainingDistance / avgSpacing));
            bool forceSpawn = createdInSegment < desiredVehicles && (desiredVehicles - createdInSegment) >= remainingSlots;
            
            // usar la densidad configurada directamente (o forzar si faltan vehiculos)
            if (forceSpawn || Random.value < density)
            {
                // maximo 2 carriles por slot para siempre dejar paso
                int maxLanesToUse = Mathf.Min(2, lanes - 1);
                int numLanes = Random.Range(1, maxLanesToUse + 1);
                
                // elegir que carril dejar libre (rotar entre slots)
                int laneToKeepFree = (segment + slotCount) % lanes;
                
                List<int> availableLanes = new List<int>();
                for (int i = 0; i < lanes; i++)
                {
                    if (i != laneToKeepFree)
                    {
                        availableLanes.Add(i);
                    }
                }
                
                for (int i = 0; i < numLanes && availableLanes.Count > 0; i++)
                {
                    int idx = Random.Range(0, availableLanes.Count);
                    chosenLanes.Add(availableLanes[idx]);
                    availableLanes.RemoveAt(idx);
                }
            }
            
            if (chosenLanes.Count == 0)
            {
                currentZ = slotZ;
                slotCount++;
                continue;
            }
            
            // preseleccionar datos y calcular largo maximo
            List<VehicleData> chosenData = new List<VehicleData>();
            float maxLength = 0f;
            for (int i = 0; i < chosenLanes.Count; i++)
            {
                VehicleData dataPick = PickRandomVehicle();
                chosenData.Add(dataPick);
                if (dataPick.length > maxLength)
                {
                    maxLength = dataPick.length;
                }
            }
            
            // crear vehiculos en los carriles elegidos
            for (int i = 0; i < chosenLanes.Count; i++)
            {
                if (vehicles.Count >= maxVehiclesAlive)
                {
                    return;
                }
                
                int lane = chosenLanes[i];
                VehicleData data = chosenData[i];
                float x = GetLaneX(lane);
                
                GameObject vehicle = Instantiate(data.prefab, new Vector3(x, vehicleHeight, slotZ), Quaternion.identity);
                vehicle.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                
                // ver si hay espacio
                if (!HasSpace(vehicle))
                {
                    Destroy(vehicle);
                    continue;
                }
                
                // configurar componente TrafficVehicle
                TrafficVehicle tv = vehicle.GetComponent<TrafficVehicle>();
                if (tv == null)
                {
                    tv = vehicle.AddComponent<TrafficVehicle>();
                }
                
                tv.manager = this;
                tv.player = player;
                tv.trafficMask = trafficMask;
                tv.laneCount = lanes;
                tv.roadWidth = roadWidth;
                tv.roadCenterX = roadCenter;
                tv.currentLane = lane;
                tv.fixedY = vehicleHeight;
                
                // dar velocidad variada a cada vehiculo
                float speedVariation = Random.Range(-8f, 12f);
                float speedKmh = Mathf.Clamp(Random.Range(trafficMinKmh, trafficMaxKmh) + speedVariation, trafficMinKmh - 5f, trafficMaxKmh + 10f);
                tv.InitSpeed(speedKmh / 3.6f);
                
                vehicles.Add(tv);
                createdInSegment++;
            }
            
            float extraSpacing = Mathf.Max(0f, (maxLength - averageLength) * 0.6f);
            currentZ = slotZ + extraSpacing;
            slotCount++;
        }
    }
    
    // intentar crear grupo de bicicletas
    void TryCreateBikeGroup(int segment, float startZ, float endZ)
    {
        if (lightVehiclePrefab == null)
        {
            return;
        }
        
        if (vehicles.Count >= maxVehiclesAlive)
        {
            return;
        }
        
        if (Random.value > lightGroupChancePerSegment)
        {
            return;
        }
        
        int count = Random.Range(lightGroupMin, lightGroupMax + 1);
        int lane = Random.Range(0, lanes);
        
        float groupStartZ = Random.Range(startZ, Mathf.Max(startZ, endZ - (count * lightGroupSpacingZ) - 1f));
        float x = GetLaneX(lane);
        
        int created = 0;
        int tries = 0;
        
        while (created < count && tries < 40 && vehicles.Count < maxVehiclesAlive)
        {
            tries++;
            
            float z = groupStartZ + created * lightGroupSpacingZ;
            if (z > endZ - 1f)
            {
                break;
            }
            
            GameObject bike = Instantiate(lightVehiclePrefab, new Vector3(x, vehicleHeight, z), Quaternion.identity);
            bike.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            
            if (!HasSpace(bike))
            {
                Destroy(bike);
                break;
            }
            
            // añadir componente de bicicleta
            if (bike.GetComponent<LightTrafficFlyer>() == null)
            {
                bike.AddComponent<LightTrafficFlyer>();
            }
            
            TrafficVehicle tv = bike.GetComponent<TrafficVehicle>();
            if (tv == null)
            {
                tv = bike.AddComponent<TrafficVehicle>();
            }
            
            tv.manager = this;
            tv.player = player;
            tv.trafficMask = trafficMask;
            tv.laneCount = lanes;
            tv.roadWidth = roadWidth;
            tv.roadCenterX = roadCenter;
            tv.currentLane = lane;
            tv.fixedY = vehicleHeight;
            
            // dar velocidad variada a cada bicicleta
            float speedVariation = Random.Range(-5f, 8f);
            float speedKmh = Mathf.Clamp(Random.Range(lightMinKmh, lightMaxKmh) + speedVariation, lightMinKmh - 3f, lightMaxKmh + 8f);
            tv.InitSpeed(speedKmh / 3.6f);
            
            vehicles.Add(tv);
            created++;
        }
    }
    
    // ver si hay espacio para el vehiculo
    bool HasSpace(GameObject vehicle)
    {
        Renderer renderer = vehicle.GetComponentInChildren<Renderer>();
        if (renderer == null)
        {
            return true;
        }
        
        Bounds bounds = renderer.bounds;
        Vector3 center = bounds.center;
        Vector3 size = bounds.extents + new Vector3(0.25f, 0.25f, 0.8f);
        
        Collider[] hits = Physics.OverlapBox(center, size, Quaternion.identity, trafficMask, QueryTriggerInteraction.Ignore);
        
        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null)
            {
                continue;
            }
            
            if (col.transform == vehicle.transform || col.transform.IsChildOf(vehicle.transform))
            {
                continue;
            }
            
            if (col.GetComponentInParent<TrafficVehicle>() != null)
            {
                return false;
            }
        }
        
        return true;
    }
    
    // ajustar altura del vehiculo
    void SetVehicleHeight(GameObject vehicle, float height)
    {
        Renderer renderer = vehicle.GetComponentInChildren<Renderer>();
        if (renderer == null)
        {
            Vector3 pos = vehicle.transform.position;
            pos.y = height;
            vehicle.transform.position = pos;
            return;
        }
        
        Bounds bounds = renderer.bounds;
        float difference = height - bounds.min.y;
        vehicle.transform.position += new Vector3(0f, difference, 0f);
    }
    
    // calcular posicion X del carril
    public float GetLaneX(int lane)
    {
        float laneWidth = roadWidth / lanes;
        float leftEdge = roadCenter - (roadWidth * 0.5f);
        return leftEdge + (laneWidth * 0.5f) + laneWidth * lane;
    }
    
    // detectar filas de 3 y sacrificar un coche a los lados
    void ResolveThreeWideWalls()
    {
        if (player == null || lanes < 3)
        {
            return;
        }
        
        float checkZoneStart = player.position.z + 20f;
        float checkZoneEnd = player.position.z + 120f;
        float step = wallZoneSize;
        
        for (float z = checkZoneStart; z < checkZoneEnd; z += step)
        {
            TrafficVehicle[] lanePick = new TrafficVehicle[lanes];
            int occupied = 0;
            
            // buscar el coche mas cercano en cada carril para esta franja
            for (int i = 0; i < vehicles.Count; i++)
            {
                TrafficVehicle tv = vehicles[i];
                if (tv == null || tv.IsFlying || tv.IsFalling)
                {
                    continue;
                }
                
                float vz = tv.transform.position.z;
                if (vz < z || vz > z + step)
                {
                    continue;
                }
                
                int lane = tv.currentLane;
                if (lane < 0 || lane >= lanes)
                {
                    continue;
                }
                
                if (lanePick[lane] == null || vz < lanePick[lane].transform.position.z)
                {
                    lanePick[lane] = tv;
                }
            }
            
            for (int lane = 0; lane < lanes; lane++)
            {
                if (lanePick[lane] != null)
                {
                    occupied++;
                }
            }
            
            // si hay 3 carriles con coche en la misma franja, tirar uno
            if (occupied >= lanes)
            {
                TrafficVehicle left = lanePick[0];
                TrafficVehicle right = lanePick[lanes - 1];
                
                // si falta alguno raro, no hacemos nada
                if (left == null && right == null)
                {
                    continue;
                }
                
                // elegir lado aleatorio (si se puede)
                bool chooseRight = (left == null) || (right != null && Random.value > 0.5f);
                
                if (chooseRight && right != null)
                {
                    right.FallOff(+1);
                }
                else if (left != null)
                {
                    left.FallOff(-1);
                }
                
                // con que caiga uno, ya no hay pared (no hace falta spamear)
                return;
            }
        }
    }
}
