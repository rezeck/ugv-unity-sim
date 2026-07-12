using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using Unity.Robotics.ROSTCPConnector;
using RosMessageTypes.Sensor;
using RosMessageTypes.Std;

[RequireComponent(typeof(Camera))]
public class CameraSensor : RosSensorBase
{
    [Header("ROS Topics")]
    public string imageTopic = "/camera/image_raw";
    public string infoTopic = "/camera/camera_info";

    [Header("RGBD Depth")]
    public bool publishDepth = true;
    public string depthTopic = "/camera/depth/image_raw";
    public string depthInfoTopic = "/camera/depth/camera_info";

    [Header("Resolution")]
    public int width = 640;
    public int height = 480;

    Camera cam;
    RenderTexture renderTexture;
    RenderTexture depthRenderTexture;
    Texture2D texture2D;
    Texture2D depthTexture2D;
    ImageMsg imageMsg;
    ImageMsg depthImageMsg;
    CameraInfoMsg infoMsg;
    Material depthMaterial;
    RTHandle depthCaptureHandle;
    DepthCapturePass depthCapturePass;

    bool depthCapturedThisFrame;

    protected override void Start()
    {
        frameId = "camera_link";
        publishRateHz = 30f;
        base.Start();

        cam = GetComponent<Camera>();
        ConfigureDepthCapture();

        renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        renderTexture.Create();
        cam.targetTexture = renderTexture;

        texture2D = new Texture2D(width, height, TextureFormat.RGB24, false);

        if (publishDepth)
        {
            depthRenderTexture = new RenderTexture(width, height, 0, RenderTextureFormat.RFloat);
            depthRenderTexture.Create();
            depthTexture2D = new Texture2D(width, height, TextureFormat.RFloat, false);

            var depthShader = Shader.Find("Hidden/UGV/DepthLinearize");
            if (depthShader != null)
            {
                depthMaterial = new Material(depthShader);
                depthCaptureHandle = RTHandles.Alloc(depthRenderTexture);
                depthCapturePass = new DepthCapturePass(depthMaterial, depthCaptureHandle);
            }
            else
            {
                Debug.LogWarning("CameraSensor: depth shader not found. Depth publishing disabled.");
                publishDepth = false;
            }
        }

        imageMsg = new ImageMsg
        {
            height = (uint)height,
            width = (uint)width,
            encoding = "rgb8",
            is_bigendian = 0,
            step = (uint)(width * 3)
        };

        if (publishDepth)
        {
            depthImageMsg = new ImageMsg
            {
                height = (uint)height,
                width = (uint)width,
                encoding = "32FC1",
                is_bigendian = 0,
                step = (uint)(width * 4)
            };
        }

        InitializeCameraInfo();
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
    }

    void ConfigureDepthCapture()
    {
        cam.depthTextureMode |= DepthTextureMode.Depth;

        var urpCameraData = cam.GetUniversalAdditionalCameraData();
        if (urpCameraData != null)
        {
            urpCameraData.requiresDepthTexture = true;
        }
    }

    // Inject a render pass that copies the URP camera depth (linearized to
    // meters) into our RFloat target while the depth is still valid. This runs
    // during the camera's normal automatic render, where the URP depth texture
    // is populated (a manual Camera.Render() does not populate it reliably).
    void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (camera != cam || depthCapturePass == null || !publishDepth)
            return;

        var urpData = camera.GetUniversalAdditionalCameraData();
        var renderer = urpData?.scriptableRenderer;
        if (renderer == null)
            return;

        renderer.EnqueuePass(depthCapturePass);
        depthCapturedThisFrame = true;
    }

    // Copies the camera depth texture into an external RFloat target via a
    // RenderGraph blit, linearizing device depth to eye-space meters.
    class DepthCapturePass : ScriptableRenderPass
    {
        readonly Material material;
        readonly RTHandle destination;
        bool logged;

        public DepthCapturePass(Material material, RTHandle destination)
        {
            this.material = material;
            this.destination = destination;
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            if (material == null || destination == null)
                return;

            var resourceData = frameData.Get<UniversalResourceData>();

            // Prefer the actual depth attachment (has real scene geometry).
            // The cameraDepthTexture copy can be a dummy for offscreen cameras.
            var source = resourceData.activeDepthTexture;
            if (!source.IsValid())
                source = resourceData.cameraDepthTexture;

            if (!logged)
            {
                logged = true;
                Debug.Log($"[UGV DepthCapture] activeDepth.IsValid={resourceData.activeDepthTexture.IsValid()} " +
                          $"cameraDepth.IsValid={resourceData.cameraDepthTexture.IsValid()} " +
                          $"using={(source.IsValid() ? "valid" : "INVALID")}");
            }

            if (!source.IsValid())
                return;

            var dest = renderGraph.ImportTexture(destination);
            var blitParams = new RenderGraphUtils.BlitMaterialParameters(source, dest, material, 0);
            renderGraph.AddBlitPass(blitParams, "UGV Depth Capture");
        }
    }

    void InitializeCameraInfo()
    {
        float fovRad = cam.fieldOfView * Mathf.Deg2Rad;
        float fy = (height / 2f) / Mathf.Tan(fovRad / 2f);
        float fx = fy;

        float cx = width / 2f;
        float cy = height / 2f;

        infoMsg = new CameraInfoMsg
        {
            height = (uint)height,
            width = (uint)width,
            distortion_model = "plumb_bob",
            d = new double[] { 0, 0, 0, 0, 0 },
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

        if (publishDepth)
        {
            ros.RegisterPublisher<ImageMsg>(depthTopic);
            ros.RegisterPublisher<CameraInfoMsg>(depthInfoTopic);
        }
    }

    protected override void Publish()
    {
        var time = GetCurrentRosTime();
        var header = new HeaderMsg { stamp = time, frame_id = frameId };

        // The camera renders automatically every frame into renderTexture (and
        // the injected pass fills depthRenderTexture). Read the latest content.
        RenderTexture.active = renderTexture;
        texture2D.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture2D.Apply();

        imageMsg.header = header;
        imageMsg.data = FlipVertically(texture2D.GetRawTextureData(), width * 3);
        ros.Publish(imageTopic, imageMsg);

        if (publishDepth && depthCapturedThisFrame)
        {
            RenderTexture.active = depthRenderTexture;
            depthTexture2D.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            depthTexture2D.Apply();

            depthImageMsg.header = header;
            depthImageMsg.data = FlipVertically(depthTexture2D.GetRawTextureData(), width * 4);

            ros.Publish(depthTopic, depthImageMsg);
            ros.Publish(depthInfoTopic, infoMsg);
        }

        RenderTexture.active = null;
    }

    // Unity textures are bottom-up; ROS images are top-down.
    byte[] FlipVertically(byte[] data, int rowSize)
    {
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

        if (depthCaptureHandle != null)
        {
            depthCaptureHandle.Release();
        }

        if (depthRenderTexture)
        {
            depthRenderTexture.Release();
            Destroy(depthRenderTexture);
        }

        if (texture2D)
        {
            Destroy(texture2D);
        }

        if (depthTexture2D)
        {
            Destroy(depthTexture2D);
        }

        if (depthMaterial)
        {
            Destroy(depthMaterial);
        }
    }
}
