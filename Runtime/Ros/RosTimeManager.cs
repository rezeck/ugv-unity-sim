using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Rosgraph; // ClockMsg
using RosMessageTypes.BuiltinInterfaces; // TimeMsg

[DefaultExecutionOrder(-100)] // This script should run before others
public class RosTimeManager : MonoBehaviour
{
    // Singleton instance, accessible from anywhere
    public static RosTimeManager Instance { get; private set; }

    [Header("Simulation Settings")]
    [Tooltip("Physics simulataion rate in Hz.")]
    public float physicsRateHz = 100.0f;
    
    [Tooltip("Random events (noise, etc.) will always happen in the same order for reproducibility.")]
    public int randomSeed = 42;

    [Header("ROS Settings")]
    public string clockTopic = "/clock";
    
    // Current ROS time, accessible from other scripts
    public TimeMsg CurrentRosTime { get; private set; }

    private ROSConnection ros;
    private ClockMsg clockMsg;

    void Awake()
    {
        // singleton setup
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(this.gameObject);

        // Unity simulation settings
        Application.runInBackground = true;
        Time.fixedDeltaTime = 1.0f / physicsRateHz;

        // Disable maximum delta time to avoid physics issues on slow frames
        Time.maximumDeltaTime = float.MaxValue;

        // Set fixed random seed for deterministic behavior
        Random.InitState(randomSeed);

        Debug.Log($"[RosTimeManager] Physics Rate: {physicsRateHz} Hz | Random Seed: {randomSeed} | Deterministic Mode: ON");

        // ROS setup
        ros = ROSConnection.GetOrCreateInstance();
        ros.RegisterPublisher<ClockMsg>(clockTopic);

        // Initialize current ROS time and clock message
        CurrentRosTime = new TimeMsg(0, 0);
        clockMsg = new ClockMsg { clock = CurrentRosTime };
    }

    void FixedUpdate()
    {
        // Get the current simulation time in seconds and nanoseconds
        double t = Time.fixedTimeAsDouble;

        // Get seconds and nanoseconds
        double seconds = System.Math.Floor(t);
        double nanoseconds = (t - seconds) * 1e9;

        // Update the current ROS time, other sensors can read this
        CurrentRosTime.sec = (uint)seconds;
        CurrentRosTime.nanosec = (uint)nanoseconds;

        // If ROS connection is valid, publish the clock message
        if (ros == null || ros.HasConnectionError) {
            return; 
        }
        clockMsg.clock = CurrentRosTime;
        ros.Publish(clockTopic, clockMsg);
    }
}