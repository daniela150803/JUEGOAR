using UnityEngine;

public class CardController : MonoBehaviour
{
    [SerializeField] private Transform visualSlot;

    // ← HAZLA PÚBLICA para que GameManager pueda leerla
    public CardData Data { get; private set; }

    GameObject _visualInstance;
    Animator _anim;

    public void SetData(CardData d)
    {
        Data = d;                  // ← guarda el dato público
        LoadVisual();
    }

    public void LoadVisual()
    {
        if (visualSlot == null || Data == null || Data.visualPrefab == null) return;

        if (_visualInstance != null) Destroy(_visualInstance);

        _visualInstance = Instantiate(Data.visualPrefab, visualSlot);
        _visualInstance.transform.localPosition    = Data.visualLocalPosition;
        _visualInstance.transform.localEulerAngles = Data.visualLocalEuler;
        _visualInstance.transform.localScale       = Data.visualLocalScale;

        _anim = _visualInstance.GetComponent<Animator>();
        if (_anim == null) _anim = _visualInstance.AddComponent<Animator>();
        // si usas animaciones desde CardData, asigna el controller aquí
        // if (Data.animatorController != null) _anim.runtimeAnimatorController = Data.animatorController;
    }

    // (Opcional) hooks si quieres disparar animaciones
    public void OnDragStart() { /* if (_anim) _anim.SetTrigger(...); */ }
    public void OnDrop()      { /* if (_anim) _anim.SetTrigger(...); */ }
}
