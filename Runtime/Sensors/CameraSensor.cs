using UnityEngine;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using RosMessageTypes.Std;

[RequireComponent(typeof(Camera))]
public class CameraSensor : RosSensorBase
{
    [Header("ROS Topics")]
    public string imageTopic = "/camera/image_raw";
    public string infoTopic = "/camera/camera_info";

    [Header("Resolution")]
    public int width = 640;
    public int height = 480;

    Camera cam;
    RenderTexture renderTexture;
    Texture2D texture2D;
    ImageMsg imageMsg;
    CameraInfoMsg infoMsg;

    protected override void Start()
    {
        frameId = "camera_link";
        publishRateHz = 30f;
        base.Start();

        cam = GetComponent<Camera>();

        renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        renderTexture.Create();
        cam.targetTexture = renderTexture;

        texture2D = new Texture2D(width, height, TextureFormat.RGB24, false);

        imageMsg = new ImageMsg
        {
            height = (uint)height,
            width = (uint)width,
            encoding = "rgb8",
            is_bigendian = 0,
            step = (uint)(width * 3)
        };

        InitializeCameraInfo();
    }

    void InitializeCameraInfo()
    {
        // Compute focal length from Unity camera FOV
        float fovRad = cam.fieldOfView * Mathf.Deg2Rad;
        float fy = (height / 2f) / Mathf.Tan(fovRad / 2f);
        float fx = fy; // square pixels

        float cx = width / 2f;
        float cy = height / 2f;

        infoMsg = new CameraInfoMsg
        {
            height = (uint)height,
            width = (uint)width,
            distortion_model = "plumb_bob",
            d = new double[] { 0, 0, 0, 0, 0 }, // no distortion
            k = new double[] { fx, 0, cx, 0, fy, cy, 0, 0, 1 },
            r = new double[] { 1, 0, 0, 0, 1, 0, 0, 0, 1 },
            p = new double[] { fx, 0, cx, 0, 0, fy, cy, 0, 0, 0, 1, 0 },
            binning_x = 0,
            binning_y = 0
        };
    }

    protected override void RegisterPublishers()
    {
        ros.RegisterPublisher<ImageMsg>(imageTopic);
        ros.RegisterPublisher<CameraInfoMsg>(infoTopic);
    }

    protected override void Publish()
    {
        var time = GetCurrentRosTime();
        var header = new HeaderMsg { stamp = time, frame_id = frameId };

        // Publish camera info
        infoMsg.header = header;
        ros.Publish(infoTopic, infoMsg);

        // Read pixels from render texture
        RenderTexture.active = renderTexture;
        texture2D.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture2D.Apply();
        RenderTexture.active = null;

        // Get raw pixel data and flip vertically (Unity renders upside down)
        byte[] rawData = texture2D.GetRawTextureData();
        imageMsg.header = header;
        imageMsg.data = FlipImageVertically(rawData);

        ros.Publish(imageTopic, imageMsg);
    }

    byte[] FlipImageVertically(byte[] data)
    {
        int rowSize = width * 3;
        byte[] flipped = new byte[data.Length];

        for (int y = 0; y < height; y++)
        {
            int srcRow = y * rowSize;
            int dstRow = (height - 1 - y) * rowSize;
            System.Array.Copy(data, srcRow, flipped, dstRow, rowSize);
        }

        return flipped;
    }

    void OnDestroy()
    {
        if (renderTexture)
        {
            renderTexture.Release();
            Destroy(renderTexture);
        }
        if (texture2D)
            Destroy(texture2D);
    }
}
