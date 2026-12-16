using UnityEngine;

public class BombController : ProjectileController
{
    public Transform target;
    [SerializeField, Min(0.1f)] private float _lifeTime = 5f;

    protected override Vector3 ForwardDirection => transform.forward;
    private CarAIAgent _agent;

    private void Awake()
    {
        _withAudio = true;
    }

    protected override void Start()
    {
        base.Start();
        Destroy(gameObject, _lifeTime);

        if (target)
        {
            _agent = target.GetComponentInParent<CarAIAgent>();
            if (_agent)
            {
                _agent.OnAgentReset += HandleAgentReset;
            }
        }
    }

    private void OnDestroy()
    {
        if (_agent)
        {
            _agent.OnAgentReset -= HandleAgentReset;
        }
    }

    private void HandleAgentReset(CarAIAgent agent)
    {
        Destroy(gameObject);
    }

    protected override void Move()
    {
        if (!target) { Destroy(gameObject); return; }

        Vector3 dir = (target.position - transform.position).normalized;
        transform.forward = dir;
        transform.position += dir * _speed * Time.deltaTime;
    }
}