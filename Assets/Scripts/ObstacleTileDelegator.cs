using UnityEngine;

public class ObstacleTileDelegator : MonoBehaviour
{
    void OnCollisionEnter2D(Collision2D collision)
    {
        LavaManager.Instance.EndCurrentRun();
    }
}