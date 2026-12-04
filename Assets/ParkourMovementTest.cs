using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class ParkourMovementTest : MonoBehaviour
{
    public enum MoveState { Grounded, Airborne, WallRunning, Rolling, Vaulting }

    [Header("Movement")]
    public float runSpeed = 8.5f;
    public float sprintSpeed = 12.5f;
    public float groundAccel = 18f;
    public float airAccel = 6f;
    public float jumpForce = 9.5f;
    public float gravity = -24f;

    [Header("Wall Run")]
    public LayerMask wallMask;
    public float wallCheckDistance = 0.85f;
    public float minWallRunSpeed = 5f;
    public float wallRunGravity = -3.5f;
    public float wallJumpUpForce = 9.5f;
    public float wallJumpOutForce = 7.5f;
    public float tiltAngle = 14f;

    [Header("Roll")]
    public float rollDuration = 0.45f;
    public float rollSpeedMultiplier = 1.05f;
    public float standingHeight = 2f;
    public float rollHeight = 1f;

    [Header("Ledge Vault & Mantle")]
    public LayerMask ledgeMask;
    public float ledgeCheckDistance = 1.1f;
    public float minLedgeHeight = 0.6f;
    public float maxLedgeHeight = 2.2f;
    public float mantleThresholdHeight = 1.35f;
    public float vaultClearanceRadius = 0.4f;
    public float vaultDuration = 0.28f;
    public float mantleDuration = 0.36f;
    public float vaultExitSpeedBoost = 1.05f;

    [Header("References")]
    public Transform cameraTransform;
    public Transform visualMesh;

    private CharacterController controller;
    private MoveState state = MoveState.Airborne;
    private Vector3 horizontalVel;
    private float verticalVel;
    private RaycastHit wallHit;
    private int wallSide; // -1 = left, 1 = right
    private float rollTimer;
    private Coroutine vaultRoutine;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!visualMesh) visualMesh = transform;
        standingHeight = controller.height;
    }

    private void Update()
    {
        if (state == MoveState.Vaulting)
        {
            UpdateOrientationAndTilt();
            return;
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        bool sprint = Input.GetKey(KeyCode.LeftShift);
        bool jumpPressed = Input.GetKeyDown(KeyCode.Space);
        bool rollPressed = Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.C);

        Vector3 wishDir = GetCameraRelativeDirection(h, v);

        if (rollPressed && state != MoveState.Rolling && horizontalVel.magnitude > 2f)
        {
            state = MoveState.Rolling;
            rollTimer = rollDuration;
            controller.height = rollHeight;
            verticalVel = Mathf.Min(verticalVel, -2f);
        }

        if (state == MoveState.Rolling)
        {
            rollTimer -= Time.deltaTime;
            float rollSpeed = Mathf.Max(horizontalVel.magnitude, sprintSpeed * rollSpeedMultiplier);
            Vector3 rollDir = horizontalVel.sqrMagnitude > 0.01f ? horizontalVel.normalized : transform.forward;
            horizontalVel = rollDir * rollSpeed;
            verticalVel += gravity * Time.deltaTime;

            if (rollTimer <= 0f)
            {
                controller.height = standingHeight;
                state = controller.isGrounded ? MoveState.Grounded : MoveState.Airborne;
            }
        }
        else if (TryStartLedgeVaultOrMantle(wishDir, jumpPressed))
        {
            return;
        }
        else if (TryWallRun(wishDir))
        {
            state = MoveState.WallRunning;
            HandleWallRun(jumpPressed);
        }
        else if (controller.isGrounded)
        {
            state = MoveState.Grounded;
            verticalVel = -2f;
            float targetSpeed = sprint ? sprintSpeed : runSpeed;
            horizontalVel = Vector3.MoveTowards(horizontalVel, wishDir * targetSpeed, groundAccel * Time.deltaTime);

            if (jumpPressed)
            {
                verticalVel = jumpForce;
                state = MoveState.Airborne;
            }
        }
        else
        {
            state = MoveState.Airborne;
            float targetSpeed = sprint ? sprintSpeed : runSpeed;
            horizontalVel = Vector3.MoveTowards(horizontalVel, wishDir * targetSpeed, airAccel * Time.deltaTime);
            verticalVel += gravity * Time.deltaTime;
        }

        Vector3 finalVelocity = horizontalVel + Vector3.up * verticalVel;
        controller.Move(finalVelocity * Time.deltaTime);

        UpdateOrientationAndTilt();
    }

    private bool TryStartLedgeVaultOrMantle(Vector3 wishDir, bool jumpPressed)
    {
        if (state == MoveState.Rolling || state == MoveState.WallRunning) return false;

        Vector3 checkDir = wishDir.sqrMagnitude > 0.05f ? wishDir : transform.forward;
        checkDir.y = 0f;
        checkDir.Normalize();

        // Require forward intent or a jump/airborne approach so you don't accidentally latch onto low curbs while walking sideways
        if (!jumpPressed && controller.isGrounded && Vector3.Dot(checkDir, transform.forward) < 0.35f)
            return false;

        Vector3 origin = transform.position;

        // Find the highest point along the obstacle face within [minLedgeHeight, maxLedgeHeight]
        float detectedTopY = float.MinValue;
        Vector3 wallPoint = Vector3.zero;
        Vector3 wallNormal = -checkDir;
        bool foundFace = false;

        int steps = 6;
        for (int i = steps; i >= 0; i--)
        {
            float t = i / (float)steps;
            float sampleHeight = Mathf.Lerp(minLedgeHeight, maxLedgeHeight, t);
            Vector3 rayOrigin = origin + Vector3.up * sampleHeight;

            if (Physics.Raycast(rayOrigin, checkDir, out RaycastHit hit, ledgeCheckDistance, ledgeMask))
            {
                wallPoint = hit.point;
                wallNormal = hit.normal;
                foundFace = true;

                // Cast downward from just above the obstacle to find the exact top surface height
                Vector3 topProbeStart = hit.point + checkDir * 0.25f + Vector3.up * 0.6f;
                if (Physics.Raycast(topProbeStart, Vector3.down, out RaycastHit topHit, 1.0f, ledgeMask))
                {
                    float topY = topHit.point.y;
                    float ledgeHeight = topY - origin.y;
                    if (ledgeHeight >= minLedgeHeight && ledgeHeight <= maxLedgeHeight)
                    {
                        detectedTopY = topY;
                        break;
                    }
                }
            }
        }

        if (!foundFace || detectedTopY == float.MinValue) return false;

        float heightDelta = detectedTopY - origin.y;
        bool isMantle = heightDelta >= mantleThresholdHeight;
        float duration = isMantle ? mantleDuration : vaultDuration;

        // Landing spot slightly past the ledge edge
        Vector3 landingPoint = new Vector3(wallPoint.x, detectedTopY, wallPoint.z)
                             + (-wallNormal * 0.65f)
                             + Vector3.up * 0.05f;

        // Check that the character capsule/sphere has headroom at the landing spot
        Vector3 checkBottom = landingPoint + Vector3.up * (vaultClearanceRadius + 0.05f);
        Vector3 checkTop = landingPoint + Vector3.up * Mathf.Max(standingHeight - vaultClearanceRadius, vaultClearanceRadius + 0.1f);
        if (Physics.CheckCapsule(checkBottom, checkTop, vaultClearanceRadius, ledgeMask, QueryTriggerInteraction.Ignore))
            return false;

        if (vaultRoutine != null) StopCoroutine(vaultRoutine);
        vaultRoutine = StartCoroutine(PerformLedgeTraverse(landingPoint, duration, isMantle));
        return true;
    }

    private IEnumerator PerformLedgeTraverse(Vector3 targetPos, float duration, bool isMantle)
    {
        state = MoveState.Vaulting;
        verticalVel = 0f;

        Vector3 startPos = transform.position;
        float entrySpeed = Mathf.Max(horizontalVel.magnitude, runSpeed);
        Vector3 traverseDir = new Vector3(targetPos.x - startPos.x, 0f, targetPos.z - startPos.z);
        if (traverseDir.sqrMagnitude < 0.001f) traverseDir = transform.forward;
        traverseDir.Normalize();

        // Low obstacles vault/arc faster; higher ledges do a cleaner upward-then-forward mantle arc
        float arcHeight = isMantle ? 0.35f : 0.55f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / duration);
            float smoothU = Mathf.SmoothStep(0f, 1f, u);

            Vector3 desiredPos = Vector3.Lerp(startPos, targetPos, smoothU);
            desiredPos.y += Mathf.Sin(u * Mathf.PI) * arcHeight;

            Vector3 stepDelta = desiredPos - transform.position;
            controller.Move(stepDelta);

            yield return null;
        }

        float exitSpeed = isMantle ? runSpeed : Mathf.Max(entrySpeed * vaultExitSpeedBoost, sprintSpeed * 0.9f);
        horizontalVel = traverseDir * exitSpeed;
        verticalVel = -2f;
        state = controller.isGrounded ? MoveState.Grounded : MoveState.Airborne;
        vaultRoutine = null;
    }

    private bool TryWallRun(Vector3 wishDir)
    {
        if (controller.isGrounded || state == MoveState.Rolling || state == MoveState.Vaulting) return false;
        if (horizontalVel.magnitude < minWallRunSpeed) return false;

        bool hitRight = Physics.Raycast(transform.position + Vector3.up * 1.0f, transform.right, out RaycastHit rightHit, wallCheckDistance, wallMask);
        bool hitLeft = Physics.Raycast(transform.position + Vector3.up * 1.0f, -transform.right, out RaycastHit leftHit, wallCheckDistance, wallMask);

        if (hitRight && Vector3.Dot(wishDir, transform.right) >= -0.2f)
        {
            wallHit = rightHit;
            wallSide = 1;
            return true;
        }

        if (hitLeft && Vector3.Dot(wishDir, -transform.right) >= -0.2f)
        {
            wallHit = leftHit;
            wallSide = -1;
            return true;
        }

        return false;
    }

    private void HandleWallRun(bool jumpPressed)
    {
        Vector3 wallNormal = wallHit.normal;
        Vector3 wallForward = Vector3.Cross(wallNormal, Vector3.up) * -wallSide;
        if (Vector3.Dot(wallForward, horizontalVel) < 0f)
            wallForward = -wallForward;

        float speed = Mathf.Max(horizontalVel.magnitude, sprintSpeed);
        horizontalVel = wallForward * speed;
        verticalVel = Mathf.MoveTowards(verticalVel, wallRunGravity, 15f * Time.deltaTime);

        controller.Move(-wallNormal * 1.5f * Time.deltaTime);

        if (jumpPressed)
        {
            verticalVel = wallJumpUpForce;
            horizontalVel = (wallForward * speed) + (wallNormal * wallJumpOutForce);
            state = MoveState.Airborne;
        }
    }

    private void UpdateOrientationAndTilt()
    {
        Vector3 lookDir = horizontalVel;
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.01f)
        {
            Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 14f * Time.deltaTime);
        }

        float targetTilt = state == MoveState.WallRunning ? -wallSide * tiltAngle : 0f;
        Quaternion tiltRot = Quaternion.Euler(0f, 0f, targetTilt);
        visualMesh.localRotation = Quaternion.Slerp(visualMesh.localRotation, tiltRot, 12f * Time.deltaTime);
    }

    private Vector3 GetCameraRelativeDirection(float h, float v)
    {
        if (!cameraTransform) return new Vector3(h, 0f, v).normalized;
        Vector3 fwd = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        fwd.y = 0f;
        right.y = 0f;
        return (fwd.normalized * v + right.normalized * h).normalized;
    }

    private void OnGUI()
    {
        GUI.Label(new Rect(16, 16, 320, 28), $"State: {state} | Speed: {horizontalVel.magnitude:F1}");
    }
}
