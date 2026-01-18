using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AckermannVehicleController : MonoBehaviour
{
    class WheelUnit
    {
        public WheelCollider collider;
        public Transform visual;
        public Transform root;
    }

    WheelUnit wheelFL;
    WheelUnit wheelFR;
    WheelUnit wheelRL;
    WheelUnit wheelRR;

    [Header("Vehicle Parameters")]
    public float maxMotorTorque = 1500f;
    public float maxSteerAngle = 30f; // degrees
    public float maxBrakeTorque = 3000f;

    [Header("Center of Mass")]
    public Transform centerOfMass;   // <- CenterOfMass GameObject

    float throttle;
    float steerInput;
    float brake;

    // Geometry
    float wheelBase;
    float trackWidth;

    Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        wheelFL = FindWheel("Wheel_FL");
        wheelFR = FindWheel("Wheel_FR");
        wheelRL = FindWheel("Wheel_RL");
        wheelRR = FindWheel("Wheel_RR");

        SetupCenterOfMass();
        ComputeGeometry();
    }

    void Update()
    {
        throttle    = Input.GetAxis("Vertical");
        steerInput = Input.GetAxis("Horizontal");
        brake      = Input.GetKey(KeyCode.Space) ? 1f : 0f;
    }

    void FixedUpdate()
    {
        ApplyDrive();
        UpdateWheelVisuals();
    }

    // --------------------------------------------------
    // Center of Mass
    // --------------------------------------------------
    void SetupCenterOfMass()
    {
        if (!centerOfMass)
        {
            Transform t = transform.Find("CenterOfMass");
            if (!t)
            {
                Debug.LogWarning("[Ackermann] CenterOfMass object not found, using default Rigidbody CoM");
                return;
            }
            centerOfMass = t;
        }

        rb.centerOfMass = transform.InverseTransformPoint(centerOfMass.position);
    }

    // --------------------------------------------------
    // Geometry
    // --------------------------------------------------
    void ComputeGeometry()
    {
        Vector3 fl = transform.InverseTransformPoint(wheelFL.root.position);
        Vector3 fr = transform.InverseTransformPoint(wheelFR.root.position);
        Vector3 rl = transform.InverseTransformPoint(wheelRL.root.position);
        Vector3 rr = transform.InverseTransformPoint(wheelRR.root.position);

        Vector3 frontAxle = 0.5f * (fl + fr);
        Vector3 rearAxle  = 0.5f * (rl + rr);

        wheelBase  = Mathf.Abs(frontAxle.z - rearAxle.z);
        trackWidth = Mathf.Abs(fl.x - fr.x);

        Debug.Log($"[Ackermann] wheelBase={wheelBase:F2} m, trackWidth={trackWidth:F2} m");
    }

    // --------------------------------------------------
    // Drive + Ackermann steering
    // --------------------------------------------------
    void ApplyDrive()
    {
        float motorTorque = throttle * maxMotorTorque;
        float brakeTorque = brake * maxBrakeTorque;

        // ---- 4 Wheel Drive ----
        wheelFL.collider.motorTorque = motorTorque;
        wheelFR.collider.motorTorque = motorTorque;
        wheelRL.collider.motorTorque = motorTorque;
        wheelRR.collider.motorTorque = motorTorque;

        // ---- Brake (all wheels) ----
        wheelFL.collider.brakeTorque = brakeTorque;
        wheelFR.collider.brakeTorque = brakeTorque;
        wheelRL.collider.brakeTorque = brakeTorque;
        wheelRR.collider.brakeTorque = brakeTorque;

        ApplyAckermannSteering();
    }

    void ApplyAckermannSteering()
    {
        if (Mathf.Abs(steerInput) < 1e-3f)
        {
            wheelFL.collider.steerAngle = 0f;
            wheelFR.collider.steerAngle = 0f;
            return;
        }

        float steerAngleRad = steerInput * maxSteerAngle * Mathf.Deg2Rad;

        float turnRadius = wheelBase / Mathf.Tan(Mathf.Abs(steerAngleRad));

        float innerAngle = Mathf.Atan(wheelBase / (turnRadius - trackWidth / 2f));
        float outerAngle = Mathf.Atan(wheelBase / (turnRadius + trackWidth / 2f));

        float innerDeg = innerAngle * Mathf.Rad2Deg;
        float outerDeg = outerAngle * Mathf.Rad2Deg;

        if (steerInput > 0f)
        {
            // Turning right
            wheelFR.collider.steerAngle = innerDeg;
            wheelFL.collider.steerAngle = outerDeg;
        }
        else
        {
            // Turning left
            wheelFL.collider.steerAngle = -innerDeg;
            wheelFR.collider.steerAngle = -outerDeg;
        }
    }

    // --------------------------------------------------
    // Visual sync
    // --------------------------------------------------
    void UpdateWheelVisuals()
    {
        UpdateSingleWheel(wheelFL);
        UpdateSingleWheel(wheelFR);
        UpdateSingleWheel(wheelRL);
        UpdateSingleWheel(wheelRR);
    }

    void UpdateSingleWheel(WheelUnit wheel)
    {
        Vector3 pos;
        Quaternion rot;
        wheel.collider.GetWorldPose(out pos, out rot);

        wheel.visual.position = pos;
        wheel.visual.rotation = rot;
    }

    // --------------------------------------------------
    // Auto discovery
    // --------------------------------------------------
    WheelUnit FindWheel(string name)
    {
        Transform t = transform.Find(name);
        if (!t)
        {
            Debug.LogError($"Wheel root '{name}' not found");
            return null;
        }

        WheelCollider col = t.GetComponentInChildren<WheelCollider>();
        MeshRenderer mesh = t.GetComponentInChildren<MeshRenderer>();

        if (!col || !mesh)
        {
            Debug.LogError($"Wheel '{name}' missing collider or visual");
            return null;
        }

        return new WheelUnit
        {
            root = t,
            collider = col,
            visual = mesh.transform
        };
    }

    // --------------------------------------------------
    // Debug
    // --------------------------------------------------
    void OnDrawGizmosSelected()
    {
        if (!centerOfMass) return;

        Gizmos.color = Color.red;
        Gizmos.DrawSphere(centerOfMass.position, 0.05f);
    }
}
