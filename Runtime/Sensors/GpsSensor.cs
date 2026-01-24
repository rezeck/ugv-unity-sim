using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using RosMessageTypes.Std;

public class GpsSensor : RosSensorBase
{
    [Header("ROS Topic")]
    public string topic = "/gps/fix";

    [Header("GPS Origin (WGS84)")]
    public double originLatitude = 39.925533;   // Ankara example
    public double originLongitude = 32.866287;
    public double originAltitude = 900.0;

    [Header("Noise")]
    public bool enableNoise = true;
    public float horizontalNoiseStdDev = 0.5f;  // meters
    public float verticalNoiseStdDev = 1.0f;    // meters

    NavSatFixMsg msg;

    // Conversion constants
    const double METERS_PER_DEGREE_LAT = 111320.0;

    protected override void Start()
    {
        frameId = "gps_link";
        publishRateHz = 10f;
        base.Start();

        msg = new NavSatFixMsg();
        msg.status = new NavSatStatusMsg
        {
            status = NavSatStatusMsg.STATUS_FIX,
            service = NavSatStatusMsg.SERVICE_GPS
        };

        // Position covariance (diagonal: east, north, up variance)
        msg.position_covariance = new double[9];
        msg.position_covariance[0] = horizontalNoiseStdDev * horizontalNoiseStdDev;
        msg.position_covariance[4] = horizontalNoiseStdDev * horizontalNoiseStdDev;
        msg.position_covariance[8] = verticalNoiseStdDev * verticalNoiseStdDev;
        msg.position_covariance_type = NavSatFixMsg.COVARIANCE_TYPE_DIAGONAL_KNOWN;
    }

    protected override void RegisterPublishers()
    {
        ros.RegisterPublisher<NavSatFixMsg>(topic);
    }

    protected override void Publish()
    {
        var time = GetCurrentRosTime();
        msg.header = new HeaderMsg { stamp = time, frame_id = frameId };

        // Get world position (Unity coordinates)
        Vector3 worldPos = transform.position;

        // Convert Unity position to lat/lon offset
        // Unity: X = right, Z = forward, Y = up
        // We map: Z -> North, X -> East, Y -> Altitude
        double eastOffset = worldPos.x;
        double northOffset = worldPos.z;
        double altOffset = worldPos.y;

        if (enableNoise)
        {
            eastOffset += GaussianNoise() * horizontalNoiseStdDev;
            northOffset += GaussianNoise() * horizontalNoiseStdDev;
            altOffset += GaussianNoise() * verticalNoiseStdDev;
        }

        // Convert meter offsets to lat/lon
        double metersPerDegreeLon = METERS_PER_DEGREE_LAT * System.Math.Cos(originLatitude * Mathf.Deg2Rad);

        msg.latitude = originLatitude + (northOffset / METERS_PER_DEGREE_LAT);
        msg.longitude = originLongitude + (eastOffset / metersPerDegreeLon);
        msg.altitude = originAltitude + altOffset;

        ros.Publish(topic, msg);
    }

    float GaussianNoise()
    {
        float u1 = Random.value;
        float u2 = Random.value;
        return Mathf.Sqrt(-2f * Mathf.Log(u1)) * Mathf.Cos(2f * Mathf.PI * u2);
    }
}
