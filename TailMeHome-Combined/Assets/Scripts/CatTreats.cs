using UnityEngine;

public class CatTreat : MonoBehaviour
{
    public float hungerRestore = 25f;

    void OnTriggerEnter(Collider other)
    {
        CatStats stats = other.GetComponentInParent<CatStats>();

        if (stats == null) return;

        Debug.Log("Treat collider triggered!");

        stats.RestoreHunger(hungerRestore);
        Debug.Log("Treat restored hunger!");

        Destroy(gameObject);
        Debug.Log("Treat destroyed!");
    }
}