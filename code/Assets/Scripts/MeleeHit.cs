using System.Collections.Generic;
using UnityEngine;

public static class MeleeHit
{
    public static DamageableHealth FindTarget(Transform attacker, Vector2 origin, Vector2 direction,
        float reach, List<RaycastHit2D> hits)
    {
        float nearestDistance = float.PositiveInfinity;
        DamageableHealth nearestTarget = null;
        var filter = new ContactFilter2D { useTriggers = true };
        Physics2D.Raycast(origin, direction, filter, hits, reach);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider.transform.IsChildOf(attacker))
                continue;

            var target = hit.collider.GetComponentInParent<DamageableHealth>();
            bool canDamage = target != null && target.isActiveAndEnabled && target.CurrentHealth > 0;
            if (hit.collider.isTrigger && !canDamage)
                continue;
            if (hit.distance > nearestDistance || (hit.distance == nearestDistance && canDamage))
                continue;

            nearestDistance = hit.distance;
            nearestTarget = canDamage ? target : null;
        }

        return nearestTarget;
    }
}
