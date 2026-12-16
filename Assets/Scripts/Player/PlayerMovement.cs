using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    private Rigidbody rigidbody;

    private float directionToLook;
    private float speed = 50f;
    private Vector3 move;

    private void Awake()
    {
        rigidbody = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        PlayerInput();
    }

    private void FixedUpdate()
    {
        Movement();
    }

    private void PlayerInput()
    {

        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        move = Vector3.ClampMagnitude(new Vector3(x, 0, z), 1f);
    }

    private void Movement()
    {
        rigidbody.AddForce(move * speed);

        CounterMovement();

        //Look in the direction going.
        if (move.sqrMagnitude > 0.1f)
        {
            float targetAngle = Mathf.Atan2(-move.z, move.x) * Mathf.Rad2Deg;

            directionToLook = Mathf.LerpAngle(directionToLook, targetAngle, 0.1f);  

            rigidbody.MoveRotation(Quaternion.Euler(0f,directionToLook,0f));
        }
    }

    private void CounterMovement()
    {

    }
}
