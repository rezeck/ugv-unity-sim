from launch import LaunchDescription
from launch.actions import DeclareLaunchArgument
from launch.substitutions import LaunchConfiguration
from launch_ros.actions import Node


def generate_launch_description():
    ros_ip = LaunchConfiguration('ros_ip')
    ros_port = LaunchConfiguration('ros_port')

    return LaunchDescription([
        DeclareLaunchArgument(
            'ros_ip',
            default_value='0.0.0.0',
            description='IP address for the ROS-TCP endpoint to bind.',
        ),
        DeclareLaunchArgument(
            'ros_port',
            default_value='10000',
            description='TCP port for Unity ROS-TCP-Connector.',
        ),
        Node(
            package='ros_tcp_endpoint',
            executable='default_server_endpoint',
            name='unity_tcp_endpoint',
            output='screen',
            parameters=[{
                'ROS_IP': ros_ip,
                'ROS_TCP_PORT': ros_port,
            }],
        ),
    ])
