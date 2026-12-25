using System.Collections;
using UnityEngine;

public class TileDropController : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.CompareTag("Player"))
        {
            // todo: add the dropped item to the players inventory
            Destroy(gameObject);
        }
    }
}
