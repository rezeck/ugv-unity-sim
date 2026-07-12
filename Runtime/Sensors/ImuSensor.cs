using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using RosMessageTypes.Geometry;
using RosMessageTypes.Std;

public class ImuSensor : RosSensorBase
{
    [Header("ROS Topic")]
    public string topic = "/imu/data";

    [Header("Noise")]
    public bool enableNoise = true;
    public float angularVelocityNoiseStdDev = 0.01f;  // rad/s
    public float linearAccelNoiseStdDev = 0.1f;       // m/s^2

    Rigidbody rb;
    Vector3 previousVelocity;
    ImuMsg msg;

    protected override void Start()
    {
        frameId = "imu_link";
        publishRateHz = 100f;
        base.Start();

        rb = GetComponentInParent<Rigidbody>();
        if (!rb)
            Debug.LogError("[ImuSensor] No Rigidbody found in parent hierarchy");

        previousVelocity = Vector3.zero;
        msg = new ImuMsg();

        // Covariance: -1 means unknown (first element = -1)
        msg.orientation_covariance = new double[9];
        msg.angular_velocity_covariance = new double[9];
        msg.linear_acceleration_covariance = new double[9];
    }

    protected override void RegisterPublishers()
    {
        ros.RegisterPublisher<ImuMsg>(topic);
    }

    protected override void Publish()
    {
        if (!rb) return;

        var time = GetCurrentRosTime();
        msg.header = new HeaderMsg { stamp = time, frame_id = frameId };

        // Orientation (world frame)
        Quaternion orientation = transform.rotation;
        msg.orientation = UnityToRosRotation(orientation);

        // Angular velocity in body frame
        Vector3 angVelWorld = rb.angularVelocity;
        Vector3 angVelBody = transform.InverseTransformDirection(angVelWorld);
        msg.angular_velocity = UnityToRosVector3(angVelBody, angularVelocityNoiseStdDev);

        // Linear acceleration in body frame
        Vector3 currentVelocity = rb.linearVelocity;
        Vector3 accelWorld = (currentVelocity - previousVelocity) / Time.fixedDeltaTime;
        previousVelocity = currentVelocity;

        // Add gravity component (IMU measures specific force = acceleration - gravity)
        accelWorld -= Physics.gravity;

        Vector3 accelBody = transform.InverseTransformDirection(accelWorld);
        msg.linear_acceleration = UnityToRosVector3(accelBody, linearAccelNoiseStdDev);

        ros.Publish(topic, msg);
    }

    Vector3Msg UnityToRosVector3(Vector3 v, float noiseStdDev)
    {
        if (enableNoise && noiseStdDev > 0f)
        {
            v.x += GaussianNoise() * noiseStdDev;
            v.y += GaussianNoise() * noiseStdDev;
            v.z += GaussianNoise() * noiseStdDev;
        }
        // Unity Y-up left-handed to ROS Z-up right-handed
        return new Vector3Msg(v.z, -v.x, v.y);
    }

    QuaternionMsg UnityToRosRotation(Quaternion q)
    {
        return new QuaternionMsg(-q.z, q.x, -q.y, q.w);
    }

    float GaussianNoise()
    {
        // Box-Muller transform
        float u1 = Random.value;
        float u2 = Random.value;
        return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
    }
}
