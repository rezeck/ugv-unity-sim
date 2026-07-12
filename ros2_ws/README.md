# ROS2 Docker workspace for UGV Unity Simulator

Bridge ROS2 Humble with the Unity simulator via [ROS-TCP-Endpoint](https://github.com/Unity-Technologies/ROS-TCP-Endpoint).

Fork: [rezeck/ugv-unity-sim](https://github.com/rezeck/ugv-unity-sim)

## Quick start

```bash
cd ros2_ws
./scripts/build.sh
./scripts/up.sh
```

In Unity (`ugv-unity-project`):

1. Open scene `Assets/Scenes/ugvdev_01`
2. Select **ROS Connection** in the Hierarchy
3. Set **ROS IP Address** to `127.0.0.1`
4. Set **ROS Port** to `10000`
5. Press **Play**

## Verify connection

```bash
./scripts/shell.sh
# inside container:
ros2 topic list
ros2 topic echo /vehicle/output --once
```

## Record rosbag (optional)

With Unity running and bridge up:

```bash
./scripts/record.sh
```

Bags are saved under `ros2_ws/bags/`.

## RViz2 visualization

Config file (bind-mounted, editable from host):

```
ros2_ws/rviz/ugv_sim.rviz
```

Start bridge + RViz:

```bash
./scripts/up.sh
./scripts/rviz.sh
```

Save your layout in RViz (**File → Save Config**) — changes persist in `rviz/ugv_sim.rviz` on your machine.

Preconfigured displays:
- TF (`odom` frame)
- RGB `/camera/image_raw`
- Depth `/camera/depth/image_raw`
- LiDAR `/lidar/points`

## Services

| Script | Description |
|--------|-------------|
| `scripts/build.sh` | Build Docker image |
| `scripts/up.sh` | Start TCP bridge (`ros_bridge`) |
| `scripts/rviz.sh` | Open RViz2 with `rviz/ugv_sim.rviz` |
| `scripts/shell.sh` | Interactive ROS2 shell |
| `scripts/record.sh` | Bridge + rosbag recording |

## Packages

- `ugv_assignment_msgs` — custom `Input` / `Output` messages
- `ugv_bringup` — launch files (`bridge.launch.py`, `record.launch.py`)

## Network

`network_mode: host` is used so Unity on the same Linux machine can reach `127.0.0.1:10000`.

If Unity runs on another machine, set **ROS IP** in Unity to the Linux host IP and keep `ROS_IP=0.0.0.0` in `.env`.

## Troubleshooting

### `docker logs` does not show topics

Topics are **not listed in container logs**. They appear in ROS only after Unity connects and registers publishers.

Check topics with:

```bash
./scripts/shell.sh
ros2 topic list
```

### Unity connects then disconnects (`JSONDecodeError` in logs)

Unity must use **ROS2 protocol**, not ROS1:

1. In Unity: **Robotics → ROS Settings → Protocol → ROS2**
2. Wait for recompile (or restart Unity)
3. Confirm **ROS IP** = `127.0.0.1`, **Port** = `10000`
4. Press **Play** only after `./scripts/up.sh` is running

The `ugv-unity-project` enables `ROS2` automatically via scripting defines.

## Environment

Copy `.env.example` to `.env`:

```bash
ROS_DOMAIN_ID=0
ROS_IP=0.0.0.0
ROS_TCP_PORT=10000
```
