using Unity.VisualScripting;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    public GameObject _player;
    public float speed;

    public GameObject _child;

    private void Awake()
    {

    }


    // Update is called once per frame
    void Update()
    {
        Follow();

    }
    private void Follow()
    {
        gameObject.transform.position = Vector3.Lerp(transform.position, _child.transform.position, Time.deltaTime * speed);
        gameObject.transform.LookAt(_player.gameObject.transform.position);
    }
}
