# World

Switching between reality and the liminal world.

## Main
- WorldService: holds the current WorldState, Reality or Liminal. RequestShift starts a flicker and switches the world at the pattern TeleportAt time.
- WorldVariantSector: turns on the reality or the liminal object depending on the state.
- WorldShiftButton: a test button that switches the world.

## Resources
- Configurations/WorldConfig.asset: the start state and flicker patterns.

## Dependencies
Lighting, Interaction.
