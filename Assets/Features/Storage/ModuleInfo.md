# Storage

Packing items into the car on a grid, like tetris in the trunk.

## Main
- StoragePlacementService: shows where the held item will go, handles rotation and checks if it fits.
- StorageArea, StorageGrid, StorageTiles: a storage zone and its grid with levels.
- StorableItem: the item footprint on the grid.
- StorageBlocker: blocked cells.
- CarStorageZones: the storage zones of the car.
- StoragePlacementView: placement highlight.

## Resources
- Prefabs/TrunkTestRig.prefab: a test trunk used in the FeatureTesting scene.
- Configurations/StorageConfig.asset.
- Shaders/StorageOverlay.shader. Its material lives in Global/Art/Shaders/Storage.

## Dependencies
Carry, Interaction, Player.
