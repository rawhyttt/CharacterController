using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 20f;
    [SerializeField] private float drag = 20f;
    [SerializeField] private Transform orientation;
    [SerializeField] private Transform visuals;
    private Vector3 moveDir;
    private Vector2 moveInput;
    private float directionToLook;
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
        if (moveInput.sqrMagnitude > 0.1f)
        {
            float targetAngle = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg;
            directionToLook = Mathf.LerpAngle(directionToLook, targetAngle, 0.1f);

            visuals.localRotation = Quaternion.Euler(0f, directionToLook, 0f);
        }
    }
}
