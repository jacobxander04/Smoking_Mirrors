# Smoking_Mirrors

## Body gesture prototype

Add `BodyGesturePlanting` to the same scene object that has `UDPReceiver`, then assign
the UDP receiver and Main Camera in the inspector. The prototype reads MediaPipe pose
landmarks and plants a tree when the configured hand is raised and held still for the
configured duration.

- `plantingHand`: `Left`, `Right`, or `Either`
- `holdSeconds`: required hold time before planting
- `movementLimit`: normalized viewport movement allowed while holding
- `plantingCooldown`: delay before another gesture can plant
- `debugMousePlanting`: optional mouse fallback for testing

## Rain gesture

Clap twice at chest level. The gesture requires both wrists to move together and apart,
so standing still or simply raising both hands does not cast rain.

Rain protects all trees for the configured `rainProtectionDuration` on `RainController`:
trees cannot catch fire, and existing burn timers pause until the protection ends. The
rain pillar still extinguishes trees it intersects.
