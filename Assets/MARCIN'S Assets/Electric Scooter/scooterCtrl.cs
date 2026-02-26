using UnityEngine;
using UnityEngine.InputSystem;

public class scooterCtrl : MonoBehaviour
{
    float delay = 1.0f;
    private void Start()
    {
        delay = Random.Range(0.0f, 1.0f);
    }

    // Update is called once per frame
    void Update()
    {
        float horizontalInput = 0f;
        
        if (Keyboard.current != null)
        {
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) 
                horizontalInput += 1f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) 
                horizontalInput -= 1f;
        }
        
        transform.Rotate(Vector3.up, horizontalInput * delay);
    }
}
