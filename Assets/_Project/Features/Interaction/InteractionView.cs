using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class InteractionView : MonoBehaviour
{
    private static readonly IComparer<RaycastHit> ByDistance =
        Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

    [SerializeField] private Transform viewPoint;

    private readonly RaycastHit[] _hits = new RaycastHit[16];
    private InteractionService _interaction;
    private InteractionConfig _config;
    private IInteractable _lastTarget;
    private float _lostTime;

    [Inject]
    public void Construct(InteractionService interaction, InteractionConfig config)
    {
        _interaction = interaction;
        _config = config;
    }

    private void Update()
    {
        if (_interaction == null)
            return;

        _interaction.Tick(StableTarget(), Time.deltaTime);
    }

    private IInteractable StableTarget()
    {
        IInteractable target = FindTarget();
        if (target != null)
        {
            _lastTarget = target;
            _lostTime = 0f;
            return target;
        }

        _lostTime += Time.deltaTime;
        if (_lastTarget is UnityEngine.Object alive && alive != null && _lostTime < _config.TargetGrace)
            return _lastTarget;

        _lastTarget = null;
        return null;
    }

    private IInteractable FindTarget()
    {
        int count = Physics.RaycastNonAlloc(viewPoint.position, viewPoint.forward, _hits,
                                            _config.Distance, _config.Mask, QueryTriggerInteraction.Ignore);
        Array.Sort(_hits, 0, count, ByDistance);

        Transform blockerRoot = null;
        float blockerDistance = 0f;
        IInteractable fallback = null;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _hits[i];
            if (hit.transform.IsChildOf(transform))
                continue;

            if (blockerRoot != null &&
                (hit.distance - blockerDistance > _config.SurfaceTolerance || hit.transform.root != blockerRoot))
                break;

            IInteractable interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable is IFallbackInteractable)
            {
                fallback ??= interactable;
                continue;
            }

            if (interactable is IRequiresLineOfSight && IsOccluded(hit.distance))
                break;

            if (interactable != null)
                return interactable;

            if (blockerRoot == null)
            {
                blockerRoot = hit.transform.root;
                blockerDistance = hit.distance;
            }
        }

        return fallback;
    }

    private bool IsOccluded(float distance)
    {
        return Physics.Raycast(viewPoint.position, viewPoint.forward, distance, _config.OccluderMask,
                               QueryTriggerInteraction.Ignore);
    }
}
