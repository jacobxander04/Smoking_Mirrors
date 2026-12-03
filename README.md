# Smoking Mirrors

Smoking Mirrors is an interactive Unity 2D prototype that combines webcam-based body
tracking with an on-screen environment. Move a pose skeleton through the scene, plant
and protect trees, cast rain, and push smoke away using MediaPipe pose landmarks
sent from a companion process over UDP.

## Features

- **Full-body tracking:** renders a pose skeleton and fire effects from 33 MediaPipe pose landmarks.
- **Plant gesture:** raise a hand and hold it still to plant a tree.
- **Rain gesture:** clap twice at chest level to call rain.
- **Fan gesture:** raise both hands and wave sideways to push smoke away.
- **Fire and rain simulation:** burning trees can be protected, rain effects can extinguish them, and smoke can respond to body movement.
- **Mouse debugging:** the planting and rain actions can be triggered with mouse clicks for testing without a webcam sender.

## Requirements

### Unity

- Unity **6000.6.7f1** or a compatible 6000.6 release
- A build of Unity with URP support
- Webcam access for body tracking
- A UDP pose sender (no sender application is included in this repository)

### Pose sender

The sender must provide 33 MediaPipe pose landmarks as an integer coordinate pair for
each landmark. A webcam sender can use Python, OpenCV, MediaPipe, and the standard
Python UDP library.

Tested network contract:

- Destination address: `127.0.0.1` when Unity and the sender run on the same computer
- Destination port: `5052`
- Transport: UDP
- Resolution: `1280 x 720`
- Payload: `[x1,y1,x2,y2,...,x33,y33]`
- Hidden or unavailable landmarks: `-1,-1`

The coordinate values must be integers. All 66 values are required.

## Quick Start

1. Clone or download this repository.
2. Open Unity Hub.
3. Select **Add project from disk** and choose the repository root.
4. Open the project with **Unity 6000.6.7f1**.
5. Open `Assets/Scenes/PrototypeScene.unity`.
6. Connect the webcam system used by your pose sender.
7. Start the pose sender.
8. Press **Play** in the Unity Editor.

The scene already includes the `UDPReceiver`, body tracking, gesture, tree, rain,
smoke, and camera components. Unless you are intentionally changing the network
configuration, leave the receiver port at `5052`.

## Minimal Python Pose Sender

The following example is a minimal local sender. It uses normalized MediaPipe
coordinates and converts them to the `1280 x 720` pixel coordinate system expected
by the project.

```bash
python -m pip install mediapipe opencv-python
```

```python
import socket
import cv2
import mediapipe as mp

WIDTH = 1280
HEIGHT = 720
DESTINATION = ("127.0.0.1", 5052)

mp_pose = mp.solutions.pose
pose = mp_pose.Pose(
    static_image_mode=False,
    model_complexity=1,
    smooth_landmarks=True,
)

capture = cv2.VideoCapture(0)
capture.set(cv2.CAP_PROP_FRAME_WIDTH, WIDTH)
capture.set(cv2.CAP_PROP_FRAME_HEIGHT, HEIGHT)

udp = socket.socket(socket.AF_INET, socket.SOCK_DGRAM)

while capture.isOpened():
    success, frame = capture.read()
    if not success:
        continue

    frame = cv2.flip(frame, 1)
    rgb = cv2.cvtColor(frame, cv2.COLOR_BGR2RGB)
    result = pose.process(rgb)

    if result.pose_landmarks:
        values = []
        for landmark in result.pose_landmarks.landmark:
            if landmark.visibility < 0.5:
                values.extend((-1, -1))
            else:
                values.extend(
                    (
                        int(landmark.x * WIDTH),
                        int(landmark.y * HEIGHT),
                    )
                )

        payload = "[" + ",".join(str(value) for value in values) + "]"
        udp.sendto(payload.encode("utf-8"), DESTINATION)

    cv2.imshow("Pose Sender", frame)
    if cv2.waitKey(1) & 0xFF == ord("q"):
        break

capture.release()
cv2.destroyAllWindows()
udp.close()
pose.close()
```

Save it as `pose_sender.py`, then run:

```bash
python pose_sender.py
```

Keep this process running while Unity is in Play mode. For sender and Unity
instances on separate computers, replace `127.0.0.1` with the Unity computer's LAN
IP address.

## Controls and Gestures

### Plant a tree

1. Raise the configured hand above the corresponding shoulder.
2. Hold the wrist near the same screen position.
3. Continue holding for the configured `holdSeconds`.

The configured `plantingHand` in `BodyGesturePlanting` can be **Left**, **Right**, or
**Either**. The prototype scene uses any hand and has an 8-second planting cooldown.

For mouse testing, enable **Debug Mouse Planting** on `BodyGesturePlanting`. A left
click calls `TryPlantAtScreenPosition`.

### Cast rain

1. Keep both wrists near chest level.
2. Move the wrists together.
3. Separate them.
4. Repeat for the configured number of complete claps.

The prototype scene requires two claps within 2.5 seconds. Rain protects trees for
the duration configured on `RainController`; protected trees cannot catch fire and
existing burn timers pause. A rain pillar can still extinguish trees that it
intersects.

For mouse testing, enable **Debug Mouse Raining** on `BodyGestureRaining`.

### Fan smoke

1. Raise both hands above their shoulders.
2. Move a wrist or both wrists sharply sideways.
3. Complete the configured direction changes.

The scene requires one horizontal reversal by default. `BodyGestureFanning` calls
`SmokeManager.FanPushBack()` when the gesture is recognized.

### Body fire

`BodyTracking` maps MediaPipe landmarks 0 (nose), 15 (left wrist), and 16 (right
wrist) to fire particle effects by default. Its player skeleton and scale can be
adjusted in the Inspector.

## Inspector Configuration

Most runtime behavior can be adjusted without changing source code.

### UDPReceiver

Attach this component to the scene object that also owns the gesture components.

| Setting | Purpose |
|---|---|
| `port` | UDP receive port. Default: `5052` |
| `printToConsole` | Logs each received pose packet |

### BodyGesturePlanting

| Setting | Purpose |
|---|---|
| `webcamResolution` | Sender frame size. Default: `1280 x 720` |
| `mirrorHorizontal` | Mirrors left/right landmark coordinates |
| `packetTimeoutSeconds` | Resets the gesture if packets become stale |
| `plantingHand` | Left, right, or either hand |
| `raisedThreshold` | Distance a wrist must rise above a shoulder |
| `holdSeconds` | Required hold time |
| `movementLimit` | Allowed wrist movement while holding |
| `plantingCooldown` | Minimum time between planting actions |
| `sceneCamera` | Camera used for placement |
| `plantingViewportY` | Vertical placement line in normalized viewport coordinates |
| `debugMousePlanting` | Enables mouse planting |

### BodyGestureRaining

| Setting | Purpose |
|---|---|
| `loweredLimit` | Maximum wrist height relative to shoulders |
| `togetherLimit` | Maximum horizontal wrist distance for a clap |
| `apartLimit` | Required horizontal wrist distance after the clap |
| `requiredClaps` | Complete claps required to cast rain |
| `clapSequenceTimeout` | Time allowed to complete the clap sequence |
| `rainingCooldown` | Minimum time between rain actions |
| `rainingViewportY` | Vertical placement line in normalized viewport coordinates |
| `debugMouseRaining` | Enables mouse rain |

### BodyGestureFanning

| Setting | Purpose |
|---|---|
| `raisedThreshold` | Distance each wrist must rise above a shoulder |
| `minWaveDistance` | Minimum horizontal movement for a reversal |
| `requiredDirectionChanges` | Reversals required to recognize a wave |
| `waveSequenceTimeout` | Time allowed to complete the wave |

## UDP Packet Format

`UDPReceiver` accepts one UDP datagram containing 33 MediaPipe landmark pairs:

```text
[x0,y0,x1,y1,...,x31,y31,x32,y32]
```

Only the bracketed list format is accepted. Coordinate values must use invariant
integer parsing; for example:

```text
[640,360,620,340,-1,-1,...]
```

The receiver requires exactly 66 comma-separated coordinate values. An invalid
packet leaves the latest valid pose state unused until valid data arrives again.

## Troubleshooting

### Unity receives no pose data

- Confirm the sender is running.
- Confirm Unity and the sender use port `5052`.
- Enable `UDPReceiver.printToConsole` temporarily to verify incoming packets.
- If Unity and the sender are on different computers, use the Unity computer's LAN
  IP address instead of `127.0.0.1`.
- Allow the Unity Editor or build to accept local network traffic in the operating
  system firewall and privacy settings.
- Check Unity Console for a packet parsing error.

### Packets arrive but gestures do not trigger

- Confirm `webcamResolution` matches the sender's frame width and height.
- Confirm the sender is delivering all 33 landmarks.
- Keep `mirrorHorizontal` enabled when the sender image is mirrored.
- Increase `packetTimeoutSeconds` if the sender has a low frame rate.
- Verify that required shoulders and wrists are visible rather than `-1,-1`.
- Adjust gesture thresholds gradually in the Inspector.

### The player is backwards or a hand maps to the wrong side

Toggle `mirrorHorizontal` on `BodyTracking`, `BodyGesturePlanting`,
`BodyGestureRaining`, and `BodyGestureFanning`. The components should use the same
mirror setting for consistent movement.

### Unity reports that a Manager component is missing

Open `Assets/Scenes/PrototypeScene.unity` and locate the scene object named
`Manager`. It should contain `UDPReceiver`, `BodyTracking`, `BodyGesturePlanting`,
`BodyGestureFanning`, and `BodyGestureRaining`.

The scene should also contain a `Main Camera`, `TreeManager`, and `RainController`.
The gesture components require the camera and manager instances available to the
scene.

## Project Structure

```text
Assets/
  Scenes/
    PrototypeScene.unity
  Scripts/
    Camera Scripts/
      UDPReceiver.cs
      BodyTracking.cs
      BodyGesturePlanting.cs
      BodyGestureRaining.cs
      BodyGestureFanning.cs
    Tree Scripts/
      TreeManager.cs
      TreeEntity.cs
      RainController.cs
      PlantButton.cs
    Smoke Scripts/
      SmokeManager.cs
      SmokeVisual.cs
  Prefabs/
  Sprites/
  Sounds/
Packages/
ProjectSettings/
```

## Building

1. Open **File > Build Profiles** or **File > Build Settings**.
2. Add `Assets/Scenes/PrototypeScene.unity` if it is not already listed.
3. Select the target platform.
4. Allow webcam and local-network permissions for the resulting application.
5. Start the pose sender.
6. Launch the build.

The build and the pose sender can run on the same computer or on separate computers
on the same network.
