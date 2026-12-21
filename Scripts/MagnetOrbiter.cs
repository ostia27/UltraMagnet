using UnityEngine;

namespace UltraMagnet.Scripts;

public enum OrbiterKind
{
    Coin,
    Cannonball,
    Grenade,
    Projectile
}

public class MagnetOrbiter : MonoBehaviour
{
    private const float CenterEpsilonSqr = 0.04f;
    private const float MinCoinOrbitSpeed = 15f;
    private const float TargetCoinOrbitSpeed = 25f;

    public OrbiterKind kind;

    private Rigidbody _rb;
    private Behaviour _customGravity;
    private Coin _coin;
    private Cannonball _cannonball;
    private Grenade _grenade;
    private Projectile _projectile;

    private bool _isMagnetized;
    private bool _overrodeGravity;
    private bool _savedUseGravity;
    private bool _overrodeHoming;
    private HomingType _savedHomingType;
    private int _orbitDirection = 1;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
        _customGravity = MagnetUtility.GetCustomGravityComponent(gameObject);
        _coin = GetComponent<Coin>();
        _cannonball = GetComponent<Cannonball>();
        _grenade = GetComponent<Grenade>();
        _projectile = GetComponent<Projectile>();
    }

    private void OnEnable()
    {
        _isMagnetized = false;
        _overrodeGravity = false;
        _overrodeHoming = false;
    }

    private void OnDisable()
    {
        ReleaseFromMagnet(restoreGravity: CanRestoreGravity(), rescheduleCoinDelete: false);
    }

    private void OnDestroy()
    {
        ReleaseFromMagnet(restoreGravity: CanRestoreGravity(), rescheduleCoinDelete: false);
    }

    private bool IsEnabledByConfig() => kind switch
    {
        OrbiterKind.Coin => Plugin.CoinMagnetEnabled,
        OrbiterKind.Cannonball => Plugin.CannonballMagnetEnabled,
        OrbiterKind.Grenade => Plugin.GrenadeMagnetEnabled,
        OrbiterKind.Projectile => Plugin.ProjectileMagnetEnabled,
        _ => false
    };

    private bool IsValidState()
    {
        if (_rb == null || _rb.isKinematic)
        {
            return false;
        }

        return kind switch
        {
            OrbiterKind.Coin => _coin != null && !_coin.shot,
            OrbiterKind.Cannonball => _cannonball != null && !_cannonball.broken,
            OrbiterKind.Grenade => _grenade != null && !_grenade.rocket && !_grenade.exploded,
            OrbiterKind.Projectile => _projectile != null && !_projectile.decorative && !_projectile.hittingPlayer && _projectile.active,
            _ => false
        };
    }

    private bool CanRestoreGravity()
    {
        if (_rb == null || _rb.isKinematic)
        {
            return false;
        }

        if (kind == OrbiterKind.Coin && _coin != null && _coin.shot)
        {
            return false;
        }

        if (kind == OrbiterKind.Cannonball && _cannonball != null && _cannonball.launched)
        {
            return false;
        }

        return true;
    }

    private void FixedUpdate()
    {
        if (!IsEnabledByConfig())
        {
            ReleaseFromMagnet(restoreGravity: CanRestoreGravity(), rescheduleCoinDelete: true);
            return;
        }

        if (!IsValidState())
        {
            ReleaseFromMagnet(restoreGravity: false, rescheduleCoinDelete: false);
            return;
        }

        if (!MagnetUtility.TryFindNearestMagnet(_rb.position, null, out _, out Vector3 magnetPos))
        {
            ReleaseFromMagnet(restoreGravity: CanRestoreGravity(), rescheduleCoinDelete: true);
            return;
        }

        if (!_isMagnetized)
        {
            EnterMagnet();
        }
        else if (MagnetUtility.GetUseGravity(_rb, ref _customGravity))
        {
            // Handle cases like Cannonball.Bounce() re-enabling gravity while inside magnet range
            _savedUseGravity = true;
            _overrodeGravity = true;
            MagnetUtility.SetUseGravity(_rb, ref _customGravity, false);
        }

        // Keep coin alive on magnet even if another mod (e.g. CoinJumper OnBounce) re-schedules GetDeleted
        if (kind == OrbiterKind.Coin && _coin != null && _coin.IsInvoking(nameof(Coin.GetDeleted)))
        {
            _coin.CancelInvoke(nameof(Coin.GetDeleted));
        }

        SteerOrbit(magnetPos);
    }

    private void EnterMagnet()
    {
        _isMagnetized = true;

        bool currentGravity = MagnetUtility.GetUseGravity(_rb, ref _customGravity);
        if (currentGravity)
        {
            _savedUseGravity = true;
            _overrodeGravity = true;
            MagnetUtility.SetUseGravity(_rb, ref _customGravity, false);
        }

        if (kind == OrbiterKind.Coin && _coin != null)
        {
            _coin.CancelInvoke(nameof(Coin.GetDeleted));
        }
        else if (kind == OrbiterKind.Projectile && _projectile != null && _projectile.homingType != HomingType.None)
        {
            _savedHomingType = _projectile.homingType;
            _projectile.homingType = HomingType.None;
            _overrodeHoming = true;
        }
    }

    internal void ReleaseFromMagnet(bool restoreGravity, bool rescheduleCoinDelete)
    {
        if (!_isMagnetized && !_overrodeGravity && !_overrodeHoming)
        {
            return;
        }

        bool wasMagnetized = _isMagnetized;
        _isMagnetized = false;

        if (_overrodeGravity)
        {
            if (restoreGravity && _rb != null && !_rb.isKinematic)
            {
                MagnetUtility.SetUseGravity(_rb, ref _customGravity, _savedUseGravity);
            }

            _overrodeGravity = false;
            _savedUseGravity = false;
        }

        if (_overrodeHoming)
        {
            if (_projectile != null)
            {
                _projectile.homingType = _savedHomingType;
            }

            _overrodeHoming = false;
        }

        if (wasMagnetized && rescheduleCoinDelete && kind == OrbiterKind.Coin && _coin != null && !_coin.shot)
        {
            _coin.CancelInvoke(nameof(Coin.GetDeleted));
            _coin.Invoke(nameof(Coin.GetDeleted), 5f);
        }
    }

    private void SteerOrbit(Vector3 magnetPos)
    {
        Vector3 pos = _rb.position;
        Vector3 toMagnet = magnetPos - pos;
        Vector3 vel = _rb.velocity;
        float speed = vel.magnitude;

        if (kind == OrbiterKind.Cannonball && _cannonball != null && _cannonball.launched)
        {
            speed = _cannonball.speed;
        }
        else if (kind == OrbiterKind.Projectile && _projectile != null && speed < 0.1f && _projectile.speed > 0f)
        {
            speed = _projectile.speed;
        }
        else if (kind == OrbiterKind.Coin && speed < MinCoinOrbitSpeed)
        {
            speed = Mathf.MoveTowards(speed, TargetCoinOrbitSpeed, 60f * Time.fixedDeltaTime);
        }
        else if (speed < 1f)
        {
            speed = Mathf.MoveTowards(speed, 15f, 40f * Time.fixedDeltaTime);
        }

        if (toMagnet.sqrMagnitude < CenterEpsilonSqr)
        {
            Vector3 fallbackDir = vel.sqrMagnitude > 1e-4f ? vel.normalized : transform.forward;
            ApplyVelocity(fallbackDir * speed);
            return;
        }

        // Determine orbit direction in horizontal XZ plane without vertical velocity bias
        Vector3 perpXZ = new Vector3(vel.z, 0f, -vel.x);
        Vector3 toMagnetXZ = new Vector3(toMagnet.x, 0f, toMagnet.z);
        if (perpXZ.sqrMagnitude > 1e-4f && toMagnetXZ.sqrMagnitude > 1e-4f)
        {
            _orbitDirection = Vector3.Dot(toMagnetXZ, perpXZ) > 0f ? -1 : 1;
        }

        float spinAngle = Mathf.Clamp(Plugin.SpinningAngle, 0f, 89f);
        Vector3 desiredDir = (Quaternion.Euler(0f, spinAngle * _orbitDirection, 0f) * toMagnet).normalized;
        ApplyVelocity(desiredDir * speed);
    }

    private void ApplyVelocity(Vector3 newVelocity)
    {
        _rb.velocity = newVelocity;

        bool syncForward = kind == OrbiterKind.Projectile
            || (kind == OrbiterKind.Cannonball && _cannonball != null && _cannonball.launched);

        if (syncForward && newVelocity.sqrMagnitude > 1e-4f)
        {
            transform.rotation = Quaternion.LookRotation(newVelocity);
        }
    }
}
