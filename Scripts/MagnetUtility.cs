using System;
using System.Reflection;
using UnityEngine;

namespace UltraMagnet.Scripts;

internal static class MagnetUtility
{
    private static readonly Type CustomGravityType = Type.GetType("CustomGravity, Assembly-CSharp");
    private static readonly PropertyInfo CustomGravityUseProp = CustomGravityType?.GetProperty("useGravity");

    internal static Behaviour GetCustomGravityComponent(GameObject go)
    {
        if (CustomGravityType == null || go == null)
        {
            return null;
        }

        return go.GetComponent(CustomGravityType) as Behaviour;
    }

    internal static bool GetUseGravity(Rigidbody rb, ref Behaviour customGravity)
    {
        if (rb == null)
        {
            return false;
        }

        if (CustomGravityType != null)
        {
            if (customGravity == null)
            {
                customGravity = rb.GetComponent(CustomGravityType) as Behaviour;
            }

            if (customGravity != null && customGravity.enabled && CustomGravityUseProp != null)
            {
                return (bool)CustomGravityUseProp.GetValue(customGravity);
            }
        }

        return rb.useGravity;
    }

    internal static void SetUseGravity(Rigidbody rb, ref Behaviour customGravity, bool useGravity)
    {
        if (rb == null)
        {
            return;
        }

        if (CustomGravityType != null)
        {
            if (customGravity == null)
            {
                customGravity = rb.GetComponent(CustomGravityType) as Behaviour;
            }

            if (customGravity != null && customGravity.enabled && CustomGravityUseProp != null)
            {
                CustomGravityUseProp.SetValue(customGravity, useGravity);
                return;
            }
        }

        rb.useGravity = useGravity;
    }

    internal static float GetMagnetRadius(Magnet magnet)
    {
        if (magnet == null)
        {
            return 0f;
        }

        SphereCollider col = magnet.col != null ? magnet.col : magnet.GetComponent<SphereCollider>();
        if (col == null || !col.enabled)
        {
            return 0f;
        }

        return Mathf.Max(0f, col.radius);
    }

    internal static bool TryFindNearestMagnet(Vector3 position, Magnet exclude, out Magnet nearest, out Vector3 nearestPos)
    {
        nearest = null;
        nearestPos = Vector3.zero;

        ObjectTracker tracker = MonoSingleton<ObjectTracker>.Instance;
        if (tracker == null || tracker.magnetList == null || tracker.magnetList.Count == 0)
        {
            return false;
        }

        float bestSqrDist = float.PositiveInfinity;
        var magnets = tracker.magnetList;

        for (int i = 0; i < magnets.Count; i++)
        {
            Magnet mag = magnets[i];
            if (mag == null || mag == exclude || !mag.isActiveAndEnabled || !mag.gameObject.activeInHierarchy)
            {
                continue;
            }

            float radius = GetMagnetRadius(mag);
            if (radius <= 0f)
            {
                continue;
            }

            Vector3 magPos = mag.transform.position;
            float sqrDist = (magPos - position).sqrMagnitude;
            if (sqrDist <= radius * radius && sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                nearest = mag;
                nearestPos = magPos;
            }
        }

        return nearest != null;
    }
}
