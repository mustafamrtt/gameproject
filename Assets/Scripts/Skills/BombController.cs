using UnityEngine;

public class BombController : ProjectileController
{
    public Transform target;
    private void Awake()
    {
        _withAudio = true;
    }
    protected override void Move()
    {
        if(!target){ Destroy(gameObject); return; }

        Vector3 dir = (target.position - transform.position).normalized;
        transform.forward = dir;
        transform.position += dir * _speed * Time.deltaTime;
    }
    
}
