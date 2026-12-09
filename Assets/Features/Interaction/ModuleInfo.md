# Interaction

Interacting with objects: a ray from the camera, hints and the crosshair dot.

## Main
- InteractionService: finds the object under the crosshair and runs its interaction.
- IInteractable: the base interface. Its HintKey gives the hint text, for example hint.open.
- IHoldInteractable needs the button held. IFallbackInteractable is used when nothing else is targeted. IHandsInteractable needs free hands.
- IRequiresLineOfSight, IInteractBlocker: line of sight checks and blocking.
- InteractionView, InteractionDotView: crosshair visuals.
- InteractionInstaller: registers the services in Zenject.

## Resources
- Prefabs/InteractionDot.prefab.
- Configurations/InteractionConfig.asset: distance, layer masks and tolerances.

## Dependencies
Player, UI.
