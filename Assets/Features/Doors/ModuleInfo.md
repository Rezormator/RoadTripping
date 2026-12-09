# Doors

Hinged doors that open on interaction.

## Main
- HingedDoor: an IInteractable that opens and closes the door by openAngle around the world up axis. The sign of openAngle sets the direction.
- The handle moves before the door opens. Lever rotates it, Pull slides it.
- When the door closes, the handle jiggles as the latch clicks.
- A door needs a BoxCollider and a kinematic Rigidbody.

## Usage
Add HingedDoor to a door object whose pivot sits on the hinges. Set the handle and its motion type. See the gas station prefabs in Global/Prefabs/GasStation for examples.

## Dependencies
Interaction.
