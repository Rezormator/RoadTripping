# Lighting

Light flicker: patterns, zones and light groups.

## Main
- LightFlickerService: plays a FlickerPattern on lights of the chosen groups within a radius.
- FlickerLight: a component on a light. LightGroup sets its group: Street, Car, Flashlight or Sky.
- FlickerZone: a trigger that makes lights flicker when the player enters.
- FlickerPattern: a ScriptableObject with the flicker curve. Loop and World use its TeleportAt time.
- LightTargetFilter: which lights are affected, All, Lit or Unlit.
- Scripts/Editor: inspectors for FlickerPattern and FlickerZone.

## Resources
- Configurations/FlickerPattern_Fade, FlickerPattern_FadeSky, FlickerPattern_Loop, FlickerPattern_Strobe.

## Dependencies
Player through IPlayerEye.
