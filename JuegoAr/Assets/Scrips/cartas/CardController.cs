using UnityEngine;

public class CardController : MonoBehaviour
{
    [SerializeField] private Transform visualSlot; // asigna VisualSlot
    [SerializeField] private CardData data;        // opcional: por si quieres arrastrar una por defecto

    GameObject _visualInstance;

    public void SetData(CardData d)
    {
        data = d;
        LoadVisual();
    }

    public void LoadVisual()
    {
        if (visualSlot == null || data == null || data.visualPrefab == null) return;

        if (_visualInstance != null) Destroy(_visualInstance);

        _visualInstance = Instantiate(data.visualPrefab, visualSlot);
        _visualInstance.transform.localPosition   = data.visualLocalPosition;
        _visualInstance.transform.localEulerAngles= data.visualLocalEuler;
        _visualInstance.transform.localScale      = data.visualLocalScale;
    }
}
