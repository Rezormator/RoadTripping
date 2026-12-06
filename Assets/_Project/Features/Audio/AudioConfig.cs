using System;
using UnityEngine;
using UnityEngine.Audio;

[CreateAssetMenu(menuName = "RoadTripping/Audio Config")]
public class AudioConfig : ScriptableObject
{
    [Serializable]
    public class Channel
    {
        [field: SerializeField] public VolumeChannel Id { get; private set; }
        [field: SerializeField] public string Parameter { get; private set; }
        [field: SerializeField] public string LabelKey { get; private set; }
        [field: SerializeField, Range(0f, 1f)] public float DefaultVolume { get; private set; } = 1f;
    }

    [field: SerializeField] public AudioMixer Mixer { get; private set; }
    [field: SerializeField] public AudioMixerGroup EffectsGroup { get; private set; }
    [field: SerializeField] public Channel[] Channels { get; private set; }
    [field: SerializeField] public float MinDecibels { get; private set; } = -80f;
}
