# Smoking_Mirrors

## Body gesture prototype

Add `BodyGesturePlanting` to the same scene object that has `UDPReceiver`, then assign
the UDP receiver and Main Camera in the inspector. The prototype reads MediaPipe pose
landmarks and plants a tree when the configured wrist is raised above its shoulder
and held still for the configured duration.

- `plantingHand`: `Left`, `Right`, or `Either`
- `holdSeconds`: required hold time before planting
- `movementLimit`: normalized viewport movement allowed while holding
- `plantingCooldown`: delay before another gesture can plant
- `debugMousePlanting`: optional mouse fallback for testing
