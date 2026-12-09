# Carry

Carrying items in the hands and pushing the car.

## Main
- CarryService: what the player holds in the left hand, the right hand or both.
- Carryable: an item that can be picked up. CarrySize Small needs one hand, Large needs both.
- IUsable: an item in hand that can be used, like the flashlight or the jerrycan.
- IPickupBlocker: blocks picking up in some situations.
- CarryView: keeps held items in front of the camera.
- CarPushService, CarPushView: pushing the car through CarPushable.
- CarryInstaller: registers the services in Zenject.

## Resources
- Prefabs/CarryBox.prefab: a test box.

## Dependencies
Interaction, Player, UI for hints.
