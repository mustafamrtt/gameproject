using System;
using UnityEngine;

public class ProjectileController : MonoBehaviour
{
    [SerializeField] protected float _speed;
    [SerializeField] protected float _destroyRadius;
    protected Vector3 _initialPosition;
    [SerializeField] protected float _force = 250.0f;
    protected bool _withAudio = false;

    public GameObject projectiledFrom;

    // Varsayılan ileri eksen (LaserController için transform.up)
    protected virtual Vector3 ForwardDirection => transform.up;

    protected virtual void Start()
    {
        _initialPosition = transform.position;
    }

    protected void Update()
    {
        Move();
        CheckBounds();
    }

    protected virtual void Move()
    {
        transform.position += ForwardDirection * _speed * Time.deltaTime;
    }

    protected virtual bool Hit(float force, Collider other)
    {
        Rigidbody targetRb = other.attachedRigidbody;
        if (!targetRb) return false;
        Vector3 hitPoint = other.ClosestPoint(transform.position);

        targetRb.AddForceAtPosition(ForwardDirection * force, hitPoint, ForceMode.Impulse);
        return true;
    }

    protected void CheckBounds()
    {
        float delta = (transform.position - _initialPosition).magnitude;
        if (_destroyRadius < delta) Destroy(gameObject);
    }

    protected void OnTriggerEnter(Collider other)
    {
        Rigidbody targetRb = other.attachedRigidbody;
        if (targetRb == null || targetRb.gameObject == projectiledFrom) return;

        if (targetRb.TryGetComponent<CarController>(out _))
        {
            if (Hit(_force, other))
            {
                if (_withAudio && Audio.Skill.Instance != null)
                {
                    Audio.Skill.Instance.PlayBomb(transform.position);
                }
                Destroy(gameObject);
            }
        }
    }
}