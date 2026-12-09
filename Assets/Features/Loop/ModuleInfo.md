# Loop

The endless road. When the player reaches the end of a sector, the lights blink and the player is quietly teleported back.

## Main
- LoopService: tracks the active sector and runs the teleport together with a flicker from Lighting.
- LoopSector: a road sector with its entry and exit points. ExitConditionMet turns the loop off.
- SectorRoad: the road geometry of a sector.
- ILoopTraveler: anything that gets teleported, the player and the car.

## Resources
- Prefabs/RoadSector.prefab.
- Configurations/LoopConfig.asset.
- Art lives in Global/Art/Loop.

## Dependencies
Lighting, Player, Car.
