# Player

First person player: movement, crouching, looking around and sitting in the car.

## Main
- PlayerService, PlayerMovementService, PlayerCrouchService, PlayerLookService: player logic.
- PlayerView: player root in the scene. Implements IPlayerSeating, IPlayerEye and ILoopTraveler.
- PlayerBodyView: the player body.
- IPlayerInput, PlayerInputReader: input. BlockedPlayerInput is used while input is blocked, for example on pause.
- ILookBlocker: blocks looking around, for example while shifting gears.
- PlayerInstaller: registers the services in Zenject.

## Resources
- Prefabs/Player.prefab.
- Configurations/PlayerMovementConfig.asset.
