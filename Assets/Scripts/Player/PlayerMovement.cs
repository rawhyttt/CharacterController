using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private Transform orientation;
    [SerializeField] private float gravityMultiplier = 5f;
    [SerializeField] private float speed = 25f;
    [SerializeField] private float counterMovement = 0.175f;


    private Rigidbody rigidbody;
    private float maxSpeed = 20f;
    private Vector3 move;
    private float threshold = 0.01f;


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
        float y = Input.GetAxis("Vertical");

        move = new Vector2(x, y);
    }

    private void Movement()
    {
        //Extra Gravtity
        rigidbody.AddForce(Vector3.down * gravityMultiplier);

        Vector2 mag = FindVelRelativeToLook();
        float xMag = mag.x, yMag = mag.y;

        //Counteract sliding and sloppy movement
        CounterMovement(move.x, move.y, mag);

        float maxSpeed = this.maxSpeed;

        //If speed is larger than maxspeed, cancel out the input so you don't go over max speed
        if (move.x > 0 && xMag > maxSpeed) move.x = 0;
        if (move.x < 0 && xMag < -maxSpeed) move.x = 0;
        if (move.y > 0 && yMag > maxSpeed) move.y = 0;
        if (move.y < 0 && yMag < -maxSpeed) move.y = 0;

        rigidbody.AddForce(orientation.transform.forward * move.y * speed);
        rigidbody.AddForce(orientation.transform.right * move.x * speed);

    }

    private void CounterMovement(float x, float y, Vector2 mag)
    {
        if (Mathf.Abs(mag.x) > threshold && Mathf.Abs(x) < 0.05f || (mag.x < -threshold && x > 0) || (mag.x > threshold && x < 0))
        {
            rigidbody.AddForce(speed * orientation.right * -mag.x * counterMovement);      
        }
        if (Mathf.Abs(mag.y) > threshold && Mathf.Abs(y) < 0.05f || (mag.y < -threshold && y > 0) || (mag.y > threshold && y < 0))
        {
            rigidbody.AddForce(speed * orientation.transform.forward * -mag.y * counterMovement);
        }

        //Limit diagonal running. This will also cause a full stop if sliding fast and un-crouching, so not optimal.
        if (Mathf.Sqrt((Mathf.Pow(rigidbody.linearVelocity.x, 2) + Mathf.Pow(rigidbody.linearVelocity.z, 2))) > maxSpeed)
        {
            float fallspeed = rigidbody.linearVelocity.y;
            Vector3 n = rigidbody.linearVelocity.normalized * maxSpeed;
            rigidbody.linearVelocity = new Vector3(n.x, fallspeed, n.z);
        }
    }

    private Vector2 FindVelRelativeToLook()
    {
        float lookAngle = orientation.eulerAngles.y;
        float moveAngle = Mathf.Atan2(rigidbody.linearVelocity.x, rigidbody.linearVelocity.z) * Mathf.Rad2Deg;

        float moveAngleOffset = Mathf.DeltaAngle(lookAngle, moveAngle);
        float strafeAngle = 90f - moveAngleOffset;

        float magnitude = rigidbody.linearVelocity.magnitude;
        float yMag = magnitude * Mathf.Cos(moveAngleOffset * Mathf.Deg2Rad);
        float xMag = magnitude * Mathf.Cos(strafeAngle * Mathf.Deg2Rad);

        return new Vector2(xMag, yMag);
    }
}
