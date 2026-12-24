using UnityEngine;

public class CamFollow : MonoBehaviour
{

    [SerializeField]private Transform playerPos;


    private void LateUpdate()
    {
        transform.position = Vector3.Lerp(playerPos.position, transform.position, 0.7f);
    }
}
