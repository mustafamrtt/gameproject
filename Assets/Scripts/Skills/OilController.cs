using System.Collections;
using UnityEngine;

public class OilController : MonoBehaviour
{
    [SerializeField] private float _duration = 5.0f;
    [SerializeField] private float _spinDuration = 1.2f;
    private bool _isSpinning;
    
    private void Start()
    {
        StartCoroutine(ExistanceRoutine());
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_isSpinning) return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb != null && rb.TryGetComponent<CarController>(out _))
        {
            other.GetComponentInParent<CarAIAgent>()?.NotifyOilHit();
            StartCoroutine(SpinRoutine(rb, _spinDuration));
        }
    }

    private IEnumerator SpinRoutine(Rigidbody targetRb, float duration)
    {
        _isSpinning = true;
        float elapsed = 0f;
        Vector3 startEuler = targetRb.rotation.eulerAngles;
        float spinDirection = Random.value > 0.5f ? 360f : -360f;

        if (Audio.Skill.Instance != null)
        {
            Audio.Skill.Instance.PlayOilTrigger(transform.position);
        }

        while (elapsed < duration)
        {
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float currentY = startEuler.y + Mathf.SmoothStep(0f, spinDirection, t);

            Vector3 currentEuler = targetRb.rotation.eulerAngles;
            targetRb.MoveRotation(Quaternion.Euler(currentEuler.x, currentY, currentEuler.z));

            yield return new WaitForFixedUpdate();
        }

        _isSpinning = false;
    }
    
    private IEnumerator ExistanceRoutine()
    {
        yield return new WaitForSeconds(_duration);
        Destroy(gameObject);
    }
}