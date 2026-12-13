using System;
using UnityEngine;

public class SkillContainer : MonoBehaviour
{
    [SerializeField] private float _rotationSpeed = 1.0f;
    [SerializeField] private string _skillName;
    public string skillName => _skillName;

    public event Action OnCollected;

    private bool _collected;

    private void Update()
    {
        transform.Rotate(Vector3.one * _rotationSpeed);
    }

    public void OnTriggerEnter(Collider other)
    {
        if (_collected || other.isTrigger) return;

        CarController controller = other.GetComponentInParent<CarController>();
        if (controller != null && controller.TryAcquireSkill(_skillName))
        {
            other.GetComponentInParent<CarAIAgent>()?.NotifySkillCollected();
            _collected = true;
            OnCollected?.Invoke();
            Destroy(gameObject);
        }
    }
}