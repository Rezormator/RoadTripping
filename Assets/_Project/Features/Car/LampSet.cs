using UnityEngine;

public class LampSet
{
    private readonly Light[] _lights;
    private readonly float[] _intensities;

    public LampSet(params Light[] lights)
    {
        _lights = lights;
        _intensities = new float[lights.Length];

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] != null)
                _intensities[i] = lights[i].intensity;
        }
    }

    public void Apply(float level)
    {
        for (int i = 0; i < _lights.Length; i++)
        {
            if (_lights[i] == null)
                continue;

            _lights[i].enabled = level > 0f;
            _lights[i].intensity = _intensities[i] * level;
        }
    }
}
