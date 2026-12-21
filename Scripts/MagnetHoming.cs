using UnityEngine;

namespace UltraMagnet.Scripts;

public class MagnetHoming : MonoBehaviour
{
    private const float CenterEpsilonSqr = 0.04f;
    private const float MinTurnRate = 180f;
    private const float TurnRatePerSpeed = 2.5f;

    private Rigidbody _rb;
    private Harpoon _harpoon;
    private Magnet _ownMagnet;
    private Behaviour _customGravity;

    private bool _overrodeGravity;
    private bool _savedUseGravity;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _harpoon = GetComponent<Harpoon>();
        _ownMagnet = GetComponentInChildren<Magnet>(true);
        _customGravity = MagnetUtility.GetCustomGravityComponent(gameObject);
    }

    private void OnDisable()
    {
        RestoreGravityIfNeeded();
    }

    private void OnDestroy()
    {
        RestoreGravityIfNeeded();
    }

    private bool IsMagnetHarpoon()
    {
        return _harpoon != null && !_harpoon.drill && (_ownMagnet != null || _harpoon.magnet != null);
    }

    private void FixedUpdate()
    {
        if (_harpoon == null || _rb == null)
        {
            return;
        }

        bool enabledForThis = IsMagnetHarpoon()
            ? Plugin.MagnetMagnetEnabled
            : Plugin.HarpoonMagnetEnabled;

        if (!enabledForThis || _harpoon.stopped || _harpoon.hit || _rb.isKinematic)
        {
            RestoreGravityIfNeeded();
            return;
        }

        Magnet exclude = _ownMagnet != null ? _ownMagnet : _harpoon.magnet;
        if (!MagnetUtility.TryFindNearestMagnet(_rb.position, exclude, out _, out Vector3 targetPos))
        {
            RestoreGravityIfNeeded();
            return;
        }

        if (!_overrodeGravity && MagnetUtility.GetUseGravity(_rb, ref _customGravity))
        {
            _savedUseGravity = true;
            _overrodeGravity = true;
            MagnetUtility.SetUseGravity(_rb, ref _customGravity, false);
        }

        Vector3 toMagnet = targetPos - _rb.position;
        if (toMagnet.sqrMagnitude < CenterEpsilonSqr)
        {
            return;
        }

        Vector3 vel = _rb.velocity;
        float speed = vel.magnitude;
        if (speed < 1f)
        {
            speed = _harpoon.drill ? 250f : 100f;
        }

        Quaternion currentRot = vel.sqrMagnitude > 1f
            ? Quaternion.LookRotation(vel)
            : transform.rotation;
        Quaternion targetRot = Quaternion.LookRotation(toMagnet);
        float turnRate = Mathf.Max(MinTurnRate, speed * TurnRatePerSpeed);

        Quaternion nextRot = Quaternion.RotateTowards(currentRot, targetRot, Time.fixedDeltaTime * turnRate);
        transform.rotation = nextRot;
        _rb.velocity = (nextRot * Vector3.forward) * speed;
    }

    private void RestoreGravityIfNeeded()
    {
        if (!_overrodeGravity)
        {
            return;
        }

        if (_rb != null && !_rb.isKinematic && (_harpoon == null || (!_harpoon.stopped && !_harpoon.hit)))
        {
            MagnetUtility.SetUseGravity(_rb, ref _customGravity, _savedUseGravity);
        }

        _overrodeGravity = false;
        _savedUseGravity = false;
    }
}
