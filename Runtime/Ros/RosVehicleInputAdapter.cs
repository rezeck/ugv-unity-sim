using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.UgvAssignment;

public class RosVehicleInputAdapter : MonoBehaviour
{
    public AckermannVehicleController vehicle;

    [Header("ROS")]
    public string inputTopic = "/vehicle/input";
    public float rosTimeout = 0.5f; // seconds

    [Header("State (read-only)")]
    [SerializeField] string state = "Parking"; // Parking | Manual | Auto

    ROSConnection ros;
    float lastRosMsgTime = -Mathf.Infinity;

    // Cached ROS inputs (physical units)
    float rosThrottle01;
    float rosBrake01;
    float rosSteeringRad;

    void Start()
    {
        if (!vehicle)
            vehicle = GetComponent<AckermannVehicleController>();

        ros = ROSConnection.GetOrCreateInstance();
        ros.Subscribe<InputMsg>(inputTopic, OnRosInput);
    }

    void OnRosInput(InputMsg msg)
    {
        lastRosMsgTime = Time.time;

        rosThrottle01  = Mathf.Clamp01((float)(msg.throttle / 100.0));
        rosBrake01     = Mathf.Clamp01((float)(msg.brake / 100.0));

        rosSteeringRad = Mathf.Clamp(
            (float)msg.steering_angle,
            -0.5f, 0.5f
        );
    }

    void Update()
    {
        bool rosActive = (Time.time - lastRosMsgTime) < rosTimeout;
        bool keyboardActive =
            Mathf.Abs(Input.GetAxis("Vertical")) > 0.01f ||
            Mathf.Abs(Input.GetAxis("Horizontal")) > 0.01f;

        if (rosActive)
        {
            state = "Auto";
            vehicle.useKeyboardInput = false;
        }
        else if (keyboardActive)
        {
            state = "Manual";
            vehicle.useKeyboardInput = true;
        }
        else
        {
            state = "Parking";
            vehicle.useKeyboardInput = true;
        }
    }

    void FixedUpdate()
    {
        if (state == "Auto")
        {
            vehicle.SetInputs(
                rosThrottle01,
                rosBrake01,
                rosSteeringRad
            );
        }
    }

    public string CurrentState => state;
}
