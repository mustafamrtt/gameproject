using UnityEngine;

public class LaserController : ProjectileController
{

    protected override bool Hit(float force, Collider other)
    {
        Rigidbody targetRb = other.attachedRigidbody;
        if (!targetRb) return false;

        Vector3 moveDir = targetRb.linearVelocity.sqrMagnitude > 0.1f
            ? targetRb.linearVelocity.normalized
            : targetRb.transform.forward;

        Vector3 brakeForce = -moveDir * _force;

        Vector3 hopForce = Vector3.up * _force;

        targetRb.AddForce(brakeForce + hopForce, ForceMode.Impulse);
        return true;
    }
}