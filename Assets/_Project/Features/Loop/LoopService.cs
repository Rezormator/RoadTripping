using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class LoopService : ITickable
{
    private readonly LoopConfig _config;
    private readonly ILoopTraveler _traveler;
    private readonly LightFlickerService _flicker;
    private readonly List<LoopSector> _sectors = new();
    private float _teleportTimer = -1f;
    private bool _turnAround;

    public LoopService(LoopConfig config, ILoopTraveler traveler, LightFlickerService flicker)
    {
        _config = config;
        _traveler = traveler;
        _flicker = flicker;
    }

    public LoopSector Active => _sectors.Count > 0 ? _sectors[0] : null;
    public float EndTrigger { get; private set; }
    public float BackTrigger { get; private set; }
    public float ActivationRadius => _config.ActivationRadius;
    public bool IsTeleporting => _teleportTimer >= 0f;

    public void Register(LoopSector sector)
    {
        if (_sectors.Contains(sector))
            return;

        _sectors.Add(sector);
        if (sector == Active)
            RollPoints();
    }

    public void Unregister(LoopSector sector)
    {
        bool wasActive = sector == Active;
        _sectors.Remove(sector);
        if (wasActive && Active != null)
            RollPoints();
    }

    public void Tick()
    {
        LoopSector sector = Active;
        if (sector == null)
            return;

        if (IsTeleporting)
        {
            _teleportTimer -= Time.deltaTime;
            if (_teleportTimer < 0f)
                Teleport(sector);

            return;
        }

        if (sector.ExitConditionMet)
            return;

        if (IsNear(sector.Road, EndTrigger))
            StartBlink(false);
        else if (IsNear(sector.Road, BackTrigger))
            StartBlink(true);
    }

    private bool IsNear(SectorRoad road, float distance)
    {
        float radius = _config.ActivationRadius;
        return (road.FrameAt(distance).position - _traveler.Position).sqrMagnitude <= radius * radius;
    }

    private void StartBlink(bool turnAround)
    {
        _turnAround = turnAround;
        FlickerPattern pattern = _config.Pattern;
        if (pattern != null)
            _flicker.Play(pattern, _config.Lights, LightTargetFilter.Lit, Vector3.zero, 0f, true);

        if (_config.SkyPattern != null)
            _flicker.Play(_config.SkyPattern, _config.SkyLights, LightTargetFilter.Lit, Vector3.zero, 0f, true);

        _teleportTimer = pattern != null ? pattern.TeleportAt : 0f;
    }

    private void Teleport(LoopSector sector)
    {
        SectorRoad road = sector.Road;
        _teleportTimer = -1f;

        Pose from = road.FrameAt(road.DistanceOf(_traveler.Position));
        Pose to = road.FrameAt(sector.StartPoint);
        Quaternion inverse = Quaternion.Inverse(from.rotation);

        Vector3 offset = inverse * (_traveler.Position - from.position);
        offset.z = 0f;
        Quaternion rotation = inverse * _traveler.Rotation;
        Vector3 velocity = inverse * _traveler.Velocity;

        if (_turnAround && (rotation * Vector3.forward).z < 0f)
        {
            Quaternion half = Quaternion.AngleAxis(180f, Vector3.up);
            offset = half * offset;
            rotation = half * rotation;
            velocity = half * velocity;
        }

        _traveler.Teleport(to.position + to.rotation * offset, to.rotation * rotation, to.rotation * velocity);
        Physics.SyncTransforms();
        RollPoints();
    }

    private void RollPoints()
    {
        LoopSector sector = Active;
        if (sector == null)
            return;

        EndTrigger = sector.RollEndTrigger();
        BackTrigger = sector.RollBackTrigger();
    }
}
