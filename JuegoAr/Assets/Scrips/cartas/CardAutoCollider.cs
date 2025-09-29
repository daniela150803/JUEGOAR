// Assets/Scripts/Cards/CardAutoCollider.cs
using UnityEngine;

[RequireComponent(typeof(CardController))]
public class CardAutoCollider : MonoBehaviour
{
    [SerializeField] bool adjustOnStart = true;

    void Reset() { EnsureCollider(); }
    void Start() { if (adjustOnStart) EnsureCollider(); }

    void EnsureCollider()
    {
        // 1) busca un Renderer visible (en hijos)
        var rend = GetComponentInChildren<Renderer>();
        if (rend == null) return;

        // 2) asegura un BoxCollider en la RAÍZ de la carta
        var col = GetComponent<BoxCollider>();
        if (col == null) col = gameObject.AddComponent<BoxCollider>();

        // 3) ajusta al tamaño del renderer (en espacio local de la carta)
        var bounds = rend.bounds;
        var localCenter = transform.InverseTransformPoint(bounds.center);
        var localSize = transform.InverseTransformVector(bounds.size);

        col.center = new Vector3(localCenter.x, localCenter.y, localCenter.z);
        col.size   = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
    }
}
