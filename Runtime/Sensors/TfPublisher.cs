using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Tf2;
using RosMessageTypes.Geometry;
using RosMessageTypes.Std;
using System.Collections.Generic;

public class TfPublisher : MonoBehaviour
{
    [Header("Timing")]
    public float publishRateHz = 50f;

    [Header("Frames")]
    public string baseFrameId = "base_link";
    public string odomFrameId = "odom";

    [Header("Sensor Transforms")]
    public Transform imuTransform;
    public Transform gpsTransform;
    public Transform lidarTransform;
    public Transform cameraTransform;

    [Header("Wheel Transforms")]
    public Transform wheelFL;
    public Transform wheelFR;
    public Transform wheelRL;
    public Transform wheelRR;

    ROSConnection ros;
    int tickCounter;
    int ticksPerPublish;

    const string TF_TOPIC = "/tf";

    void Start()
    {
        ros = ROSConnection.GetOrCreateInstance();
        ros.RegisterPublisher<TFMessageMsg>(TF_TOPIC);

        float physicsRate = 1f / Time.fixedDeltaTime;
        ticksPerPublish = Mathf.Max(1, Mathf.RoundToInt(physicsRate / publishRateHz));
    }

    void FixedUpdate()
    {
        tickCounter++;
        if (tickCounter >= ticksPerPublish)
        {
            tickCounter = 0;
            PublishTf();
        }
    }

    void PublishTf()
    {
        var transforms = new List<TransformStampedMsg>();
        var stamp = GetCurrentRosTime();

        // Odom -> base_link (vehicle pose in world)
        transforms.Add(CreateTransform(odomFrameId, baseFrameId, transform, stamp));

        // Static sensor frames relative to base_link
        if (imuTransform)
            transforms.Add(CreateTransformLocal(baseFrameId, "imu_link", imuTransform, stamp));
        if (gpsTransform)
            transforms.Add(CreateTransformLocal(baseFrameId, "gps_link", gpsTransform, stamp));
        if (lidarTransform)
            transforms.Add(CreateTransformLocal(baseFrameId, "lidar_link", lidarTransform, stamp));
        if (cameraTransform)
            transforms.Add(CreateTransformLocal(baseFrameId, "camera_link", cameraTransform, stamp));

        // Wheel frames (dynamic - rotation changes)
        if (wheelFL)
            transforms.Add(CreateTransformLocal(baseFrameId, "wheel_fl_link", wheelFL, stamp));
        if (wheelFR)
            transforms.Add(CreateTransformLocal(baseFrameId, "wheel_fr_link", wheelFR, stamp));
        if (wheelRL)
            transforms.Add(CreateTransformLocal(baseFrameId, "wheel_rl_link", wheelRL, stamp));
        if (wheelRR)
            transforms.Add(CreateTransformLocal(baseFrameId, "wheel_rr_link", wheelRR, stamp));

        var msg = new TFMessageMsg { transforms = transforms.ToArray() };
        ros.Publish(TF_TOPIC, msg);
    }

    TransformStampedMsg CreateTransform(string parentFrame, string childFrame, Transform t, HeaderMsg header)
    {
        // World pose
        return new TransformStampedMsg
        {
            header = new HeaderMsg { stamp = header.stamp, frame_id = parentFrame },
            child_frame_id = childFrame,
            transform = new TransformMsg
            {
                translation = UnityToRosPosition(t.position),
                rotation = UnityToRosRotation(t.rotation)
            }
        };
    }

    TransformStampedMsg CreateTransformLocal(string parentFrame, string childFrame, Transform t, HeaderMsg header)
    {
        // Local pose relative to parent (this.transform)
        Vector3 localPos = transform.InverseTransformPoint(t.position);
        Quaternion localRot = Quaternion.Inverse(transform.rotation) * t.rotation;

        return new TransformStampedMsg
        {
            header = new HeaderMsg { stamp = header.stamp, frame_id = parentFrame },
            child_frame_id = childFrame,
            transform = new TransformMsg
            {
                translation = UnityToRosPosition(localPos),
                rotation = UnityToRosRotation(localRot)
            }
        };
    }

    HeaderMsg GetCurrentRosTime()
    {
        if (RosTimeManager.Instance != null)
        {
            var t = RosTimeManager.Instance.CurrentRosTime;
            return new HeaderMsg { stamp = t };
        }

        double time = Time.fixedTimeAsDouble;
        uint sec = (uint)System.Math.Floor(time);
        uint nanosec = (uint)((time - sec) * 1e9);
        return new HeaderMsg { stamp = new RosMessageTypes.BuiltinInterfaces.TimeMsg(sec, nanosec) };
    }

    // Unity uses left-handed Y-up, ROS uses right-handed Z-up
    Vector3Msg UnityToRosPosition(Vector3 v)
    {
        return new Vector3Msg(v.z, -v.x, v.y);
    }

    QuaternionMsg UnityToRosRotation(Quaternion q)
    {
        return new QuaternionMsg(-q.z, q.x, -q.y, q.w);
    }
}
