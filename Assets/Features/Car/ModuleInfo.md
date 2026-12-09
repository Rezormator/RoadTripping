# Car

The car: driving, engine, gearbox, fuel, lights, seats and opening parts.

## Main
- CarInstaller: entry point, registers the car services.
- CarDrivingService, CarEngineService, CarGearboxService: driving physics, engine and manual gearbox.
- CarFuelService, CarFuelTank, CarFuelFiller: fuel and refuelling from a jerrycan.
- CarLightsService, CarLightsView, CarInteriorLightsView, InteriorLampSwitch, LampSet: headlights and interior lights.
- CarSeat, CarSeatExit: getting in and out.
- OpenablePart: doors, hood and trunk.
- CarPushable: lets the player push the car, see Carry.
- CarView: car root in the scene, an ILoopTraveler for the loop.
- CarInputReader, ICarInput, CarControlsHints: input and control hints.
- GearShifterView: gear shifter UI.

## Resources
- Prefabs/Car.prefab: the complete car.
- Prefabs/CarLowPoly.prefab: the car model.
- Prefabs/GearShifterView.prefab: gear shifter UI.
- Configurations/CarConfig.asset, GearboxConfig.asset.
- Art lives in Global/Art/Car.

## Dependencies
Interaction, Player, UI, Audio, Loop, Carry, Storage.
