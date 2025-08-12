using UnityEngine;

public class ObstacleTileDelegator : MonoBehaviour
{
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.transform.name != "Player Vehicle")
        {
            return;
        }
        
        LavaManager.Instance.EndCurrentRun();
    }
}