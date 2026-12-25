using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 20f;
    [SerializeField] private float drag = 20f;
    [SerializeField] private Transform orientation;
    private Vector3 moveDir;
    private Vector2 moveInput;
    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        PlayerInput();
    }

    private void FixedUpdate()
    {
        Movement();
        LookInDirFaceing();
    }

    private void PlayerInput()
    {
        moveInput.x = Input.GetAxis("Horizontal");
        moveInput.y = Input.GetAxis("Vertical");
    }

    private void Movement()
    {
        moveDir = orientation.forward * moveInput.y + orientation.right * moveInput.x;

        rb.AddForce(moveDir * moveSpeed, ForceMode.Force);

        if (Mathf.Abs(moveInput.x )< 0.01f && Mathf.Abs(moveInput.y )< 0.01f)
        {
            drag = 5f;     
        } else
        {
            drag = 1.3f;
        }

        rb.linearDamping = drag;

        Vector3 flatVel = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (flatVel.magnitude > moveSpeed)
        {
            Vector3 limitedVel = flatVel.normalized * moveSpeed;
            rb.linearVelocity = new Vector3(limitedVel.x, rb.linearVelocity.y, limitedVel.z);
        }
    }

    private void LookInDirFaceing()
    {
        
    }
}
