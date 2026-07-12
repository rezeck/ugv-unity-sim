FROM ros:humble-ros-base-jammy

ENV DEBIAN_FRONTEND=noninteractive
ENV ROS_DISTRO=humble

RUN apt-get update && apt-get install -y --no-install-recommends \
    git \
    python3-colcon-common-extensions \
    python3-rosdep \
    ros-${ROS_DISTRO}-rviz2 \
    ros-${ROS_DISTRO}-rviz-common \
    ros-${ROS_DISTRO}-rviz-default-plugins \
    ros-${ROS_DISTRO}-image-transport-plugins \
    ros-${ROS_DISTRO}-image-tools \
    ros-${ROS_DISTRO}-rqt-image-view \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /ros2_ws

COPY src/ src/

RUN git clone --depth 1 --branch main-ros2 \
    https://github.com/Unity-Technologies/ROS-TCP-Endpoint.git \
    src/ros_tcp_endpoint

RUN bash -c "source /opt/ros/${ROS_DISTRO}/setup.bash && \
    colcon build --symlink-install"

COPY entrypoint.sh /entrypoint.sh
COPY rviz/ /ros2_ws/rviz/
COPY fastdds_no_shm.xml /ros2_ws/fastdds_no_shm.xml
RUN chmod +x /entrypoint.sh

ENTRYPOINT ["/entrypoint.sh"]
CMD ["bridge"]
