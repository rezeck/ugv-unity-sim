using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using RosMessageTypes.Std;

public class JointStatePublisher : RosSensorBase
{
    [Header("ROS Topic")]
    public string topic = "/joint_states";

    [Header("Wheel Colliders")]
    public WheelCollider wheelFL;
    public WheelCollider wheelFR;
    public WheelCollider wheelRL;
    public WheelCollider wheelRR;

    JointStateMsg msg;

    // Accumulated rotation for each wheel (radians)
    double[] wheelPositions = new double[4];
    float[] previousRpm = new float[4];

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
                "wheel_fl_joint",
                "wheel_fr_joint",
                "wheel_rl_joint",
                "wheel_rr_joint"
            },
            position = new double[4],
            velocity = new double[4],
            effort = new double[4]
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
            Debug.LogWarning("[JointStatePublisher] Could not find all wheel colliders");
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
        msg.header = new HeaderMsg { stamp = time, frame_id = "" };

        UpdateWheelState(0, wheelFL);
        UpdateWheelState(1, wheelFR);
        UpdateWheelState(2, wheelRL);
        UpdateWheelState(3, wheelRR);

        ros.Publish(topic, msg);
    }

    void UpdateWheelState(int index, WheelCollider wheel)
    {
        if (!wheel)
        {
            msg.position[index] = 0;
            msg.velocity[index] = 0;
            msg.effort[index] = 0;
            return;
        }

        // Velocity: RPM to rad/s
        float rpm = wheel.rpm;
        float radPerSec = rpm * (2f * Mathf.PI / 60f);
        msg.velocity[index] = radPerSec;

        // Position: integrate angular velocity
        wheelPositions[index] += radPerSec * Time.fixedDeltaTime;
        msg.position[index] = wheelPositions[index];

        // Effort: motor torque (if available)
        msg.effort[index] = wheel.motorTorque;
    }
}
