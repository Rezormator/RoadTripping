using System.Collections.Generic;
using UnityEngine;

public class LightFlickerService
{
    private readonly List<FlickerLight> _lights = new List<FlickerLight>();

    public void Register(FlickerLight light) => _lights.Add(light);

    public void Unregister(FlickerLight light) => _lights.Remove(light);

    public void Play(FlickerPattern pattern, LightGroup groups, LightTargetFilter filter,
                     Vector3 center, float radius, bool synchronized)
    {
        int sharedSeed = Random.Range(int.MinValue, int.MaxValue);

        foreach (FlickerLight light in _lights)
        {
            if ((light.Group & groups) == 0 || !Matches(light, filter))
                continue;

            if (radius > 0f && (light.transform.position - center).sqrMagnitude > radius * radius)
                continue;

            if (synchronized)
                light.Play(pattern, sharedSeed);
            else
                light.Play(pattern);
        }
    }

    private static bool Matches(FlickerLight light, LightTargetFilter filter)
    {
        switch (filter)
        {
            case LightTargetFilter.Lit:
                return light.IsLit;
            case LightTargetFilter.Unlit:
                return !light.IsLit;
            default:
                return true;
        }
    }
}
