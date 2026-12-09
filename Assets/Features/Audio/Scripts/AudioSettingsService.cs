using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class AudioSettingsService : IInitializable
{
    private const string PrefsPrefix = "volume.";

    private readonly AudioConfig _config;
    private readonly Dictionary<VolumeChannel, float> _volumes = new Dictionary<VolumeChannel, float>();

    public AudioSettingsService(AudioConfig config)
    {
        _config = config;
    }

    public IReadOnlyList<AudioConfig.Channel> Channels => _config.Channels;

    public void Initialize()
    {
        foreach (AudioConfig.Channel channel in _config.Channels)
            Apply(channel, PlayerPrefs.GetFloat(PrefsPrefix + channel.Id, channel.DefaultVolume));
    }

    public float Get(VolumeChannel id) => _volumes.TryGetValue(id, out float volume) ? volume : 1f;

    public void Set(VolumeChannel id, float volume)
    {
        foreach (AudioConfig.Channel channel in _config.Channels)
        {
            if (channel.Id != id)
                continue;

            Apply(channel, volume);
            PlayerPrefs.SetFloat(PrefsPrefix + id, _volumes[id]);
            return;
        }
    }

    public void Save() => PlayerPrefs.Save();

    private void Apply(AudioConfig.Channel channel, float volume)
    {
        volume = Mathf.Clamp01(volume);
        _volumes[channel.Id] = volume;
        float decibels = volume > 0.0001f ? Mathf.Max(20f * Mathf.Log10(volume), _config.MinDecibels) : _config.MinDecibels;
        _config.Mixer.SetFloat(channel.Parameter, decibels);
    }
}
