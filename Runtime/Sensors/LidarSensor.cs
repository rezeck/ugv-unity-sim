using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using RosMessageTypes.Std;
using System.Collections.Generic;

public class LidarSensor : RosSensorBase
{
    [Header("ROS Topic")]
    public string topic = "/lidar/points";

    [Header("LiDAR Configuration")]
    public int channels = 16;                    // vertical rays
    public int pointsPerChannel = 1024;          // horizontal resolution
    public float minRange = 0.5f;                // meters
    public float maxRange = 100f;                // meters
    public float verticalFovMin = -15f;          // degrees
    public float verticalFovMax = 15f;           // degrees
    public float horizontalFov = 360f;           // degrees

    [Header("Noise")]
    public bool enableNoise = true;
    public float rangeNoiseStdDev = 0.02f;       // meters

    [Header("Performance")]
    public LayerMask raycastMask = ~0;           // all layers by default

    PointCloud2Msg msg;
    byte[] pointData;
    int totalPoints;
    int pointStep;
    int rowStep;

    protected override void Start()
    {
        frameId = "lidar_link";
        publishRateHz = 10f;
        base.Start();

        totalPoints = channels * pointsPerChannel;

        // Point format: x, y, z, intensity (4 floats = 16 bytes)
        pointStep = 16;
        rowStep = pointStep * totalPoints;
        pointData = new byte[rowStep];

        InitializeMessage();
    }

    void InitializeMessage()
    {
        msg = new PointCloud2Msg
        {
            height = 1,
            width = (uint)totalPoints,
            is_bigendian = false,
            point_step = (uint)pointStep,
            row_step = (uint)rowStep,
            is_dense = false,
            fields = new PointFieldMsg[]
            {
                new PointFieldMsg { name = "x", offset = 0, datatype = PointFieldMsg.FLOAT32, count = 1 },
                new PointFieldMsg { name = "y", offset = 4, datatype = PointFieldMsg.FLOAT32, count = 1 },
                new PointFieldMsg { name = "z", offset = 8, datatype = PointFieldMsg.FLOAT32, count = 1 },
                new PointFieldMsg { name = "intensity", offset = 12, datatype = PointFieldMsg.FLOAT32, count = 1 }
            }
        };
    }

    protected override void RegisterPublishers()
    {
        ros.RegisterPublisher<PointCloud2Msg>(topic);
    }

    protected override void Publish()
    {
        var time = GetCurrentRosTime();
        msg.header = new HeaderMsg { stamp = time, frame_id = frameId };

        int pointIndex = 0;
        float verticalStep = (verticalFovMax - verticalFovMin) / Mathf.Max(1, channels - 1);
        float horizontalStep = horizontalFov / pointsPerChannel;

        for (int ch = 0; ch < channels; ch++)
        {
            float pitch = verticalFovMin + ch * verticalStep;

            for (int h = 0; h < pointsPerChannel; h++)
            {
                float yaw = -horizontalFov / 2f + h * horizontalStep;

                Vector3 direction = Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward;
                direction = transform.TransformDirection(direction);

                RaycastHit hit;
                float x = 0, y = 0, z = 0, intensity = 0;

                if (Physics.Raycast(transform.position, direction, out hit, maxRange, raycastMask))
                {
                    float distance = hit.distance;

                    if (distance >= minRange)
                    {
                        if (enableNoise)
                            distance += GaussianNoise() * rangeNoiseStdDev;

                        // Point in sensor frame
                        Vector3 localDir = Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward;
                        Vector3 point = localDir * distance;

                        // Unity to ROS coordinate conversion
                        x = point.z;
                        y = -point.x;
                        z = point.y;

                        // Intensity based on distance (closer = brighter)
                        intensity = 1f - (distance / maxRange);
                    }
                }

                WritePoint(pointIndex, x, y, z, intensity);
                pointIndex++;
            }
        }

        msg.data = pointData;
        ros.Publish(topic, msg);
    }

    void WritePoint(int index, float x, float y, float z, float intensity)
    {
        int offset = index * pointStep;

        WriteFloat(offset, x);
        WriteFloat(offset + 4, y);
        WriteFloat(offset + 8, z);
        WriteFloat(offset + 12, intensity);
    }

    void WriteFloat(int offset, float value)
    {
        byte[] bytes = System.BitConverter.GetBytes(value);
        pointData[offset] = bytes[0];
        pointData[offset + 1] = bytes[1];
        pointData[offset + 2] = bytes[2];
        pointData[offset + 3] = bytes[3];
    }

    float GaussianNoise()
    {
        float u1 = Random.value;
        float u2 = Random.value;
        return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.matrix = transform.localToWorldMatrix;

        // Draw FOV bounds (positive X is forward in Gizmos local space)
        float halfH = horizontalFov / 2f;
        float range = Mathf.Min(maxRange, 20f); // limit gizmo length for visibility

        Vector3 topLeft = Quaternion.Euler(verticalFovMax, -halfH, 0) * Vector3.forward * range;
        Vector3 topRight = Quaternion.Euler(verticalFovMax, halfH, 0) * Vector3.forward * range;
        Vector3 botLeft = Quaternion.Euler(verticalFovMin, -halfH, 0) * Vector3.forward * range;
        Vector3 botRight = Quaternion.Euler(verticalFovMin, halfH, 0) * Vector3.forward * range;

        Gizmos.DrawLine(Vector3.zero, topLeft);
        Gizmos.DrawLine(Vector3.zero, topRight);
        Gizmos.DrawLine(Vector3.zero, botLeft);
        Gizmos.DrawLine(Vector3.zero, botRight);

        // Draw connecting lines
        Gizmos.DrawLine(topLeft, topRight);
        Gizmos.DrawLine(botLeft, botRight);
        Gizmos.DrawLine(topLeft, botLeft);
        Gizmos.DrawLine(topRight, botRight);
    }
}
