# UI

The interface: UI root, control hints, hand slots and the pause menu.

## Main
- UIRoot, UIView: the root and the base class for views.
- InputHintsView, InputHintRow, InputHint, IInputHintSource: control hints. Each system adds its own hints through IInputHintSource.
- HintLearning: hides permanent hints once the player has used the action a few times.
- HandSlotsView: what is in the hands.
- PauseMenuView: pause and volume.
- UIInstaller: registers the views in Zenject.

## Resources
- Prefabs/UIRoot.prefab, InputHintsView.prefab, InputHintRow.prefab, HandSlotsView.prefab, PauseMenuView.prefab.

## Dependencies
Localization, Audio, and Global/Scripts for pause and cursor.
