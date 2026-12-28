using System.Collections;
using UnityEngine;

public class TileDropController : MonoBehaviour
{
    public ItemClass item;

    void OnTriggerEnter2D(Collider2D collision)
    {
        if(collision.CompareTag("Player"))
        {
            if (collision.GetComponent<Inventory>().Add(item))
                Destroy(this.gameObject);
        }
    }
}
