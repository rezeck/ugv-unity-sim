using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using RosMessageTypes.Std;

public class WheelSuspensionSensor : RosSensorBase
{
    [Header("ROS Topic")]
    public string topic = "/wheel_suspensions";

    [Header("Wheel Colliders")]
    public WheelCollider wheelFL;
    public WheelCollider wheelFR;
    public WheelCollider wheelRL;
    public WheelCollider wheelRR;

    JointStateMsg msg;

    protected override void Start()
    {
        publishRateHz = 50f;
        base.Start();

        if (!wheelFL || !wheelFR || !wheelRL || !wheelRR)
            TryAutoFindWheels();

        msg = new JointStateMsg
        {
            name = new string[]
            {
                "suspension_fl",
                "suspension_fr",
                "suspension_rl",
                "suspension_rr"
            },
            position = new double[4],  // suspension compression (m)
            velocity = new double[4],  // compression velocity (m/s)
            effort = new double[4]     // spring force (N)
        };
    }

    void TryAutoFindWheels()
    {
        Transform root = transform;

        if (!wheelFL) wheelFL = FindWheelCollider(root, "Wheel_FL");
        if (!wheelFR) wheelFR = FindWheelCollider(root, "Wheel_FR");
        if (!wheelRL) wheelRL = FindWheelCollider(root, "Wheel_RL");
        if (!wheelRR) wheelRR = FindWheelCollider(root, "Wheel_RR");

        if (!wheelFL || !wheelFR || !wheelRL || !wheelRR)
            Debug.LogWarning("[WheelSuspensionSensor] Could not find all wheel colliders");
    }

    WheelCollider FindWheelCollider(Transform root, string name)
    {
        Transform t = root.Find(name);
        if (t) return t.GetComponentInChildren<WheelCollider>();
        return null;
    }

    protected override void RegisterPublishers()
    {
        ros.RegisterPublisher<JointStateMsg>(topic);
    }

    protected override void Publish()
    {
        var time = GetCurrentRosTime();
        msg.header = new HeaderMsg { stamp = time, frame_id = frameId };

        UpdateSuspensionState(0, wheelFL);
        UpdateSuspensionState(1, wheelFR);
        UpdateSuspensionState(2, wheelRL);
        UpdateSuspensionState(3, wheelRR);

        ros.Publish(topic, msg);
    }

    void UpdateSuspensionState(int index, WheelCollider wheel)
    {
        if (!wheel)
        {
            msg.position[index] = 0;
            msg.velocity[index] = 0;
            msg.effort[index] = 0;
            return;
        }

        WheelHit hit;
        bool grounded = wheel.GetGroundHit(out hit);

        if (grounded)
        {
            // Compression: how much the suspension is compressed from rest
            float suspensionDistance = wheel.suspensionDistance;
            float compression = suspensionDistance - hit.forwardSlip; // approximation

            // More accurate: calculate from wheel positions
            float restLength = wheel.suspensionDistance;
            float currentLength = hit.point.y - (wheel.transform.position.y - wheel.radius);
            compression = restLength - Mathf.Max(0, restLength - Mathf.Abs(currentLength));

            msg.position[index] = wheel.suspensionDistance * (1f - wheel.sprungMass / wheel.mass);

            // Use ground hit force as approximation
            msg.effort[index] = hit.force;
        }
        else
        {
            // Fully extended (no ground contact)
            msg.position[index] = wheel.suspensionDistance;
            msg.effort[index] = 0;
        }

        msg.velocity[index] = 0; // Would need previous frame data for velocity
    }
}
