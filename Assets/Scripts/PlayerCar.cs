using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerCar : MonoBehaviour
{
    // velocidad maxima
    public float topSpeedKmh = 220f;
    
    // motor
    public float motorAccel = 20f;
    public float throttleSmooth = 0.10f;
    
    // frenos
    public float brakeDecel = 36f;
    public float brakeSmooth = 0.08f;
    public float brakeMultiplier = 1.5f;
    
    // para cuando no aceleras ni frenas
    public float coastDecel = 2.4f;
    public float aeroDecel = 3.0f;
    public float minCoastSpeed = 0.6f;
    
    // dirección
    public float minSpeedToSteer = 8f;
    public float maxSpeedToSteer = 100f;
    public float maxTurnAngle = 18f;
    public float maxTurnSpeed = 80f;
    public float steerSmooth = 0.18f;
    public float recenterSmooth = 0.55f;
    
    // agarre a los lados
    public float lateralGrip = 10f;
    public float straightGrip = 11f;
    
    // limites de la carretera
    public float roadWidth = 12f;
    public float roadCenter = 0f;
    public float carWidth = 0.9f;
    public float edgePadding = 0.01f;
    
    // para que no se mueva raro
    public float noReverseSpeed = 0.0f;
    public float maxAngularSpeed = 120f;
    
    // colisiones
    public float reboundForce = 7f;
    public float reboundCooldown = 0.5f;
    
    Rigidbody rb;
    
    float throttle;
    float brake;
    float steer;
    
    float currentAngle;
    float angleVelocity;
    float baseAngle;
    
    float lastSpeed;
    float lastHitTime = -1f;
    float allowReverseUntil = -1f;
    
    public float LastForwardSpeed { get { return lastSpeed; } }
    public Rigidbody RB { get { return rb; } }
    
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        
        // configurar fisicas
        rb.useGravity = false;
        rb.linearDamping = 0f;
        rb.angularDamping = 0.18f;
        
        // bloquear ejes que no usamos
        rb.constraints = 
            RigidbodyConstraints.FreezePositionY |
            RigidbodyConstraints.FreezeRotationX |
            RigidbodyConstraints.FreezeRotationZ;
        
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        
        currentAngle = 0f;
        angleVelocity = 0f;
        baseAngle = 0f;
        rb.rotation = Quaternion.Euler(0f, baseAngle, 0f);
    }
    
    void FixedUpdate()
    {
        // guardar la velocidad hacia adelante
        Vector3 forward = rb.rotation * Vector3.forward;
        float forwardSpeed = Vector3.Dot(rb.linearVelocity, forward);
        if (forwardSpeed > 0f)
        {
            lastSpeed = forwardSpeed;
        }
        
        // leer los controles
        float throttleInput = 0f;
        float steerInput = 0f;
        bool braking = false;
        
        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            {
                throttleInput = 1f;
            }
            
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                steerInput += 1f;
            }
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                steerInput -= 1f;
            }
            
            braking = Keyboard.current.spaceKey.isPressed || Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed;
        }
        
        // suavizar el throttle
        float targetThrottle = throttleInput;
        float smoothFactor = 1f - Mathf.Exp(-Time.fixedDeltaTime / throttleSmooth);
        throttle = Mathf.Lerp(throttle, targetThrottle, smoothFactor);
        
        // suavizar la direccion
        float steerFactor = 1f - Mathf.Exp(-Time.fixedDeltaTime * 10f);
        steer = Mathf.Lerp(steer, steerInput, steerFactor);
        
        // suavizar el freno
        float targetBrake = braking ? 1f : 0f;
        float brakeFactor = 1f - Mathf.Exp(-Time.fixedDeltaTime / brakeSmooth);
        brake = Mathf.Lerp(brake, targetBrake, brakeFactor);
        
        // calcular velocidad
        Vector3 velocity = rb.linearVelocity;
        float speed = velocity.magnitude;
        float speedKmh = speed * 3.6f;
        float topSpeed = topSpeedKmh / 3.6f;
        
        // calcular cuanto girar segun la velocidad
        float steerAmount = 0f;
        if (speedKmh > 0.2f)
        {
            float speedPercent = 0f;
            if (speedKmh > minSpeedToSteer)
            {
                speedPercent = (speedKmh - minSpeedToSteer) / (maxSpeedToSteer - minSpeedToSteer);
            }
            speedPercent = Mathf.Clamp01(speedPercent);
            speedPercent = Mathf.SmoothStep(0f, 1f, speedPercent);
            
            // mantener el giro normal a alta velocidad, dar un pequeño extra solo a baja
            float lowSpeedFactor = Mathf.Clamp01(1f - (speedKmh / minSpeedToSteer));
            float lowSpeedBoost = lowSpeedFactor * 0.35f;
            steerAmount = Mathf.Clamp01(speedPercent + lowSpeedBoost);
        }
        
        // angulo del giro que queremos
        float targetAngle = steer * maxTurnAngle * steerAmount;
        if (targetAngle > maxTurnAngle) targetAngle = maxTurnAngle;
        if (targetAngle < -maxTurnAngle) targetAngle = -maxTurnAngle;
        
        // suavizar el giro
        float smoothTime = (Mathf.Abs(steer) > 0.01f) ? steerSmooth : recenterSmooth;
        currentAngle = Mathf.SmoothDampAngle(currentAngle, targetAngle, ref angleVelocity, smoothTime, maxTurnSpeed, Time.fixedDeltaTime);
        
        if (currentAngle > maxTurnAngle) currentAngle = maxTurnAngle;
        if (currentAngle < -maxTurnAngle) currentAngle = -maxTurnAngle;
        
        // aplicar la rotacion
        rb.MoveRotation(Quaternion.Euler(0f, baseAngle + currentAngle, 0f));
        
        // matar rotacion extraña
        float angularSpeed = rb.angularVelocity.y * Mathf.Rad2Deg;
        if (Mathf.Abs(angularSpeed) > maxAngularSpeed)
        {
            Vector3 av = rb.angularVelocity;
            av.y = 0f;
            rb.angularVelocity = av;
        }
        
        // recalcular el forward despues de rotar
        forward = rb.rotation * Vector3.forward;
        
        // acelerar
        if (throttle > 0.01f)
        {
            rb.AddForce(forward * (throttle * motorAccel), ForceMode.Acceleration);
        }
        
        // frenar
        if (brake > 0.01f && speed > 0.2f)
        {
            rb.AddForce(-velocity.normalized * (brakeDecel * brake * brakeMultiplier), ForceMode.Acceleration);
        }
        
        // desaceleracion natural cuando no haces nada
        bool coasting = throttle < 0.02f && brake < 0.02f;
        if (coasting && speed > minCoastSpeed)
        {
            float speedPercent = speed / topSpeed;
            if (speedPercent > 1f) speedPercent = 1f;
            float decel = coastDecel + (aeroDecel * speedPercent * speedPercent);
            rb.AddForce(-velocity.normalized * decel, ForceMode.Acceleration);
        }
        
        // agarre lateral para evitar derrape
        Vector3 right = rb.rotation * Vector3.right;
        float sideSpeed = Vector3.Dot(velocity, right);
        Vector3 sideVelocity = right * sideSpeed;
        
        float grip = (Mathf.Abs(steer) > 0.02f) ? lateralGrip : straightGrip;
        rb.AddForce(-sideVelocity * grip, ForceMode.Acceleration);
        
        // no permitir reversa
        forwardSpeed = Vector3.Dot(velocity, forward);
        if (forwardSpeed < noReverseSpeed && Time.time > allowReverseUntil)
        {
            Vector3 sideOnly = velocity - (forward * forwardSpeed);
            rb.linearVelocity = sideOnly;
        }
        
        // limitar el coche a la carretera
        float halfRoad = roadWidth * 0.5f;
        float minX = roadCenter - halfRoad + carWidth + edgePadding;
        float maxX = roadCenter + halfRoad - carWidth - edgePadding;
        
        Vector3 pos = rb.position;
        if (pos.x < minX) pos.x = minX;
        if (pos.x > maxX) pos.x = maxX;
        rb.position = pos;
        
        // limitar la velocidad máxima
        if (velocity.magnitude > topSpeed)
        {
            rb.linearVelocity = velocity.normalized * topSpeed;
        }
    }
    
    // al chocar con algo
    void OnCollisionEnter(Collision collision)
    {
        // calcular velocidad del impacto
        float relativeSpeed = collision.relativeVelocity.magnitude;
        float relativeSpeedKmh = relativeSpeed * GameManager.SPEED_SCALE_FACTOR;
        float impactSpeed = relativeSpeedKmh;
        
        // buscar si chocamos con un vehiculo de trafico
        TrafficVehicle traffic = collision.gameObject.GetComponent<TrafficVehicle>();
        if (traffic == null)
        {
            traffic = collision.gameObject.GetComponentInParent<TrafficVehicle>();
        }
        
        if (traffic == null)
        {
            return;
        }
        
        bool lostLife = false;
        if (GameManager.Instance != null)
        {
            lostLife = GameManager.Instance.TryLoseLife(impactSpeed);
        }
        
        Vector3 forward = rb.rotation * Vector3.forward;
        
        if (lostLife)
        {
            // hacemos que el coche rebote fuerte al perder vida
            rb.AddForce(-forward * (reboundForce * 4f), ForceMode.Impulse);
            allowReverseUntil = Time.time + 0.35f;
            lastHitTime = Time.time;
        }
        else if (Time.time - lastHitTime >= reboundCooldown)
        {
            // el coche rebota un poco hacia atras
            rb.AddForce(-forward * (reboundForce * 0.4f), ForceMode.Impulse);
            allowReverseUntil = Time.time + 0.15f;
            lastHitTime = Time.time;
        }
    }
}
