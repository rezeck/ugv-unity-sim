using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.UgvAssignment;

public class RosVehicleOutputPublisher : MonoBehaviour
{
    public AckermannVehicleController vehicle;
    public RosVehicleInputAdapter inputAdapter;

    [Header("ROS")]
    public string outputTopic = "/vehicle/output";
    public float publishRateHz = 50f; // should match FixedUpdate (~50 Hz)

    ROSConnection ros;
    Rigidbody rb;

    float publishPeriod;
    float lastPublishTime;

    void Start()
    {
        if (!vehicle)
            vehicle = GetComponent<AckermannVehicleController>();

        if (!inputAdapter)
            inputAdapter = GetComponent<RosVehicleInputAdapter>();

        rb = GetComponent<Rigidbody>();

        ros = ROSConnection.GetOrCreateInstance();
        ros.RegisterPublisher<OutputMsg>(outputTopic);

        publishPeriod = 1.0f / publishRateHz;
        lastPublishTime = Time.time;
    }

    void FixedUpdate()
    {
        if (Time.time - lastPublishTime < publishPeriod)
            return;

        lastPublishTime = Time.time;

        PublishOutput();
    }

    void PublishOutput()
    {
        OutputMsg msg = new OutputMsg();

        // ----------------------------
        // State
        // ----------------------------
        msg.state = inputAdapter ? inputAdapter.CurrentState : "Unknown";

        // ----------------------------
        // Linear velocity (m/s)
        // Forward component in vehicle frame
        // ----------------------------
        Vector3 velBody = transform.InverseTransformDirection(rb.linearVelocity);
        msg.linear_velocity = velBody.z;

        // ----------------------------
        // Angular velocity (rad/s)
        // Yaw rate around Z axis
        // ----------------------------
        msg.angular_velocity = rb.angularVelocity.y;

        // ----------------------------
        // Steering angles (rad)
        // Actual Ackermann result at wheels
        // ----------------------------
        msg.front_left_steering_angle =
            vehicle.GetFrontLeftSteeringAngleRad();

        msg.front_right_steering_angle =
            vehicle.GetFrontRightSteeringAngleRad();

        ros.Publish(outputTopic, msg);
    }
}
