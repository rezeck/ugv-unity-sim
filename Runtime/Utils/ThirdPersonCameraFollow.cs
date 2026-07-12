using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine;

public class ThirdPersonCameraFollow : MonoBehaviour
{
    public enum CameraMode
    {
        ChaseSteeringAware,
        Isometric25D
    }

    [Header("Target")]
    public Transform target;
    public Rigidbody targetRb;

    [Header("Mode")]
    public CameraMode mode = CameraMode.ChaseSteeringAware;

    [Header("Chase Camera")]
    public Vector3 chaseOffset = new Vector3(0f, 3f, -6f);
    public float positionSmoothTime = 0.15f;
    public float rotationSmoothTime = 0.12f;
    public float steeringLookAhead = 0.5f;

    [Header("Isometric Camera")]
    public Vector3 isoOffset = new Vector3(6f, 8f, -6f);
    public float isoRotationPitch = 45f;
    public float isoRotationYaw = 45f;

    Vector3 velocity;

    void LateUpdate()
    {
        if (!target) return;

        switch (mode)
        {
            case CameraMode.ChaseSteeringAware:
                UpdateChaseCamera();
                break;

            case CameraMode.Isometric25D:
                UpdateIsometricCamera();
                break;
        }
    }

    // --------------------------------------------------
    // AAA steering-aware chase camera
    // --------------------------------------------------
    void UpdateChaseCamera()
    {
        Vector3 forward = target.forward;

        if (targetRb)
        {
            Vector3 vel = targetRb.linearVelocity;
            if (vel.magnitude > 0.5f)
                forward = vel.normalized;
        }

        Vector3 lookAhead = forward * steeringLookAhead;
        Vector3 desiredPos = target.position + lookAhead +
                             target.TransformDirection(chaseOffset);

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref velocity,
            positionSmoothTime
        );

        Quaternion targetRot = Quaternion.LookRotation(
            (target.position + lookAhead) - transform.position,
            Vector3.up
        );

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRot,
            1f - Mathf.Exp(-rotationSmoothTime * Time.deltaTime)
        );
    }

    // --------------------------------------------------
    // 2.5D isometric camera
    // --------------------------------------------------
    void UpdateIsometricCamera()
    {
        Vector3 desiredPos = target.position + isoOffset;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPos,
            ref velocity,
            positionSmoothTime
        );

        Quaternion rot = Quaternion.Euler(
            isoRotationPitch,
            isoRotationYaw,
            0f
        );

        transform.rotation = rot;
    }
}
