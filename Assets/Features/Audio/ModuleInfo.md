# Audio

Game volume: the mixer, volume channels and saving the settings.

## Main
- AudioSettingsService: applies channel volumes to GameMixer and saves them in PlayerPrefs.
- VolumeChannel: the list of channels, Master, Ambience and Effects.
- AudioInstaller: registers the service in Zenject.

## Resources
- Configurations/AudioConfig.asset: channels with their mixer parameter, label and default volume.
- Configurations/GameMixer.mixer: the game audio mixer.

## Dependencies
Used by the pause menu in UI and by the engine sound in Car.
