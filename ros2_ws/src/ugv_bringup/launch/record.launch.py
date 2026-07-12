from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument, ExecuteProcess, IncludeLaunchDescription
from launch.launch_description_sources import PythonLaunchDescriptionSource
from launch.substitutions import LaunchConfiguration, PathJoinSubstitution
from launch_ros.substitutions import FindPackageShare


def generate_launch_description():
    output = LaunchConfiguration('output')

    return LaunchDescription([
        DeclareLaunchArgument(
            'output',
            default_value='ugv_sim_bag',
            description='Rosbag output directory prefix.',
        ),
        IncludeLaunchDescription(
            PythonLaunchDescriptionSource(
                PathJoinSubstitution([
                    FindPackageShare('ugv_bringup'),
                    'launch',
                    'bridge.launch.py',
                ])
            ),
        ),
        ExecuteProcess(
            cmd=[
                'ros2', 'bag', 'record',
                '--use-sim-time',
                '-o', output,
                '/clock',
                '/vehicle/output',
                '/vehicle/input',
                '/imu/data',
                '/gps/fix',
                '/lidar/points',
                '/camera/image_raw',
                '/camera/camera_info',
                '/camera/depth/image_raw',
                '/camera/depth/camera_info',
                '/joint_states',
                '/tf',
            ],
            output='screen',
        ),
    ])
