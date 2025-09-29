// Assets/Scripts/Board/DragOnBoardMulti.cs
using System.Collections.Generic;
using UnityEngine;

public class DragOnBoardMulti : MonoBehaviour
{
    [Header("Comportamiento")]
    [SerializeField] bool lockAfterDrop = false;
    [SerializeField] bool allowSwap = false;
    [SerializeField] float rayDistance = 25f;

    [Header("Refs")]
    [SerializeField] GameManager gm;

    Camera _cam;
    BoardAnchor _board;

    public System.Action<CardController, Transform> CardSnapped;

    readonly Dictionary<Transform, CardController> _slotToCard = new();
    readonly Dictionary<CardController, Transform> _cardToSlot = new();
    readonly HashSet<Transform> _movables = new();
    readonly HashSet<Transform> _lockedCards = new();

    CardController _dragging;
    Vector3 _offsetUp;
    Transform _prevSlot;

    public void SetBoard(BoardAnchor board)
    {
        _board = board;
        _slotToCard.Clear();
        _cardToSlot.Clear();
        _movables.Clear();
        _lockedCards.Clear();
        _dragging = null;
        _prevSlot = null;
    }

    public void RegisterCard(Transform cardRoot)
    {
        if (cardRoot == null) return;
        _movables.Add(cardRoot);
    }

    public void UnregisterCard(Transform cardRoot)
    {
        if (cardRoot == null) return;
        _movables.Remove(cardRoot);
        _lockedCards.Remove(cardRoot);

        var ctrl = cardRoot.GetComponent<CardController>();
        if (ctrl != null)
        {
            if (_cardToSlot.TryGetValue(ctrl, out var slot))
            {
                _cardToSlot.Remove(ctrl);
                if (_slotToCard.TryGetValue(slot, out var who) && who == ctrl)
                    _slotToCard.Remove(slot);
            }
        }
        
        CleanupNulls();
    }

    // **NUEVO MÉTODO MEJORADO: Liberar slot específico**
    public void ForceFreeSlot(Transform slot)
    {
        if (slot == null) return;
        
        if (_slotToCard.TryGetValue(slot, out var card))
        {
            _cardToSlot.Remove(card);
            _slotToCard.Remove(slot);
            Debug.Log($"[Drag] Slot liberado forzadamente: {slot.name}");
        }
    }

    // **NUEVO MÉTODO: Liberar slot por carta**
    public void ForceFreeCard(CardController card)
    {
        if (card == null) return;
        
        if (_cardToSlot.TryGetValue(card, out var slot))
        {
            _cardToSlot.Remove(card);
            _slotToCard.Remove(slot);
            Debug.Log($"[Drag] Carta liberada forzadamente: {card.name}");
        }
    }

    public Transform GetSlotOf(CardController card)
    {
        if (card == null) return null;
        _cardToSlot.TryGetValue(card, out var s);
        return s;
    }

    public void UnlockCard(Transform cardRoot)
    {
        if (cardRoot != null) _lockedCards.Remove(cardRoot);
    }

    public void ClearAll()
    {
        _slotToCard.Clear();
        _cardToSlot.Clear();
        _movables.Clear();
        _lockedCards.Clear();
        _dragging = null;
        _prevSlot = null;
    }

    // **MÉTODO PÚBLICO para limpieza externa**
    public void ForceCleanup()
    {
        CleanupNulls();
        Debug.Log($"[Drag] Limpieza forzada. Slots: {_slotToCard.Count}, Cartas: {_cardToSlot.Count}");
    }

    void Awake()
    {
        _cam = Camera.main;
        if (_cam == null) Debug.LogWarning("[DragMulti] MainCamera no encontrada.");
        if (gm == null) gm = FindObjectOfType<GameManager>();
    }

    void Update()
    {
#if UNITY_EDITOR
        HandleMouse();
#else
        HandleTouch();
#endif
    }

    void HandleTouch()
    {
        if (_board == null || _cam == null) return;
        if (Input.touchCount == 0) return;

        var t0 = Input.GetTouch(0);

        if (t0.phase == TouchPhase.Began)
        {
            TryStartDrag(t0.position);
        }
        else if (t0.phase == TouchPhase.Moved)
        {
            if (_dragging != null) DragTo(t0.position);
        }
        else if (t0.phase == TouchPhase.Ended || t0.phase == TouchPhase.Canceled)
        {
            if (_dragging != null) EndDragAndSnap();
        }
    }

    void HandleMouse()
    {
        if (_board == null || _cam == null) return;

        if (Input.GetMouseButtonDown(0))
            TryStartDrag(Input.mousePosition);

        if (Input.GetMouseButton(0))
        {
            if (_dragging != null) DragTo(Input.mousePosition);
        }

        if (Input.GetMouseButtonUp(0))
        {
            if (_dragging != null) EndDragAndSnap();
        }
    }

    void TryStartDrag(Vector2 screenPos)
    {
        if (Physics.Raycast(_cam.ScreenPointToRay(screenPos), out var hit, rayDistance))
        {
            var ctrl = hit.collider.GetComponentInParent<CardController>();
            if (ctrl != null && _movables.Contains(ctrl.transform))
            {
                if (_lockedCards.Contains(ctrl.transform)) return;

                if (gm != null)
                {
                    int owner = gm.GetOwner(ctrl);
                    int turn = gm.GetCurrentPlayer();
                    if (owner != -1 && owner != turn) return;
                }

                StartDrag(ctrl);
            }
        }
    }

    void StartDrag(CardController ctrl)
    {
        _dragging = ctrl;

        _prevSlot = null;
        if (_cardToSlot.TryGetValue(ctrl, out var prev))
        {
            _prevSlot = prev;
            _slotToCard.Remove(prev);
            _cardToSlot.Remove(ctrl);
        }

        var r = ctrl.GetComponentInChildren<Renderer>();
        _offsetUp = (r != null) ? Vector3.up * r.bounds.extents.y : Vector3.zero;
    }

    void DragTo(Vector2 screenPos)
    {
        var plane = new Plane(_board.transform.up, _board.transform.position);
        var ray = _cam.ScreenPointToRay(screenPos);

        if (plane.Raycast(ray, out float enter))
        {
            var world = ray.GetPoint(enter);
            var local = _board.transform.InverseTransformPoint(world);
            var b = _board.GetLocalBounds();
            local.x = Mathf.Clamp(local.x, b.min.x, b.max.x);
            local.z = Mathf.Clamp(local.z, b.min.z, b.max.z);
            local.y = 0f;

            _dragging.transform.position = _board.transform.TransformPoint(local) + _offsetUp;
        }
    }

    void EndDragAndSnap()
    {
        CleanupNulls();

        var ordered = GetSlotsByDistance(_dragging.transform.position);
        Transform target = null;

        foreach (var s in ordered)
        {
            if (!_slotToCard.ContainsKey(s)) { target = s; break; }
            if (allowSwap) { target = s; break; }
        }

        if (target == null)
        {
            if (_prevSlot != null) SnapToSlot(_dragging, _prevSlot);
        }
        else
        {
            if (allowSwap && _slotToCard.TryGetValue(target, out var other))
            {
                var otherSlot = _cardToSlot.ContainsKey(other) ? _cardToSlot[other] : null;
                SnapToSlot(_dragging, target);
                if (otherSlot != null) SnapToSlot(other, otherSlot);
                else MoveCardNearEdge(other);
            }
            else
            {
                SnapToSlot(_dragging, target);
            }
        }

        if (lockAfterDrop) _lockedCards.Add(_dragging.transform);
        _dragging = null;
        _prevSlot = null;
    }

    void SnapToSlot(CardController card, Transform slot)
    {
        var r = card.GetComponentInChildren<Renderer>();
        var up = (r != null) ? Vector3.up * r.bounds.extents.y : Vector3.zero;

        card.transform.position = slot.position + up;
        _slotToCard[slot] = card;
        _cardToSlot[card] = slot;

        CardSnapped?.Invoke(card, slot);
    }

    void MoveCardNearEdge(CardController card)
    {
        if (_board == null) return;
        float bottom = -_board.boardSize.y * 0.5f - 0.03f;
        var p = card.transform.localPosition;
        p.x = 0f; p.y = 0f; p.z = bottom;
        card.transform.localPosition = p;
    }

    List<Transform> GetSlotsByDistance(Vector3 fromWorld)
    {
        var list = new List<(Transform s, float d)>(_board.slots.Count);
        foreach (var s in _board.slots)
        {
            if (s == null) continue;
            float d = (s.position - fromWorld).sqrMagnitude;
            list.Add((s, d));
        }
        list.Sort((a, b) => a.d.CompareTo(b.d));

        var ordered = new List<Transform>(list.Count);
        foreach (var t in list) ordered.Add(t.s);
        return ordered;
    }

    // **MÉTODO DE LIMPIEZA MEJORADO**
    void CleanupNulls()
    {
        var deadSlots = new List<Transform>();
        foreach (var kv in _slotToCard)
        {
            if (kv.Key == null || kv.Value == null) deadSlots.Add(kv.Key);
        }
        foreach (var s in deadSlots)
        {
            if (s != null && _slotToCard.TryGetValue(s, out var c) && c != null)
                _cardToSlot.Remove(c);
            _slotToCard.Remove(s);
        }

        var deadCards = new List<CardController>();
        foreach (var kv in _cardToSlot)
        {
            if (kv.Key == null || kv.Value == null) deadCards.Add(kv.Key);
        }
        foreach (var c in deadCards)
        {
            if (c != null && _cardToSlot.TryGetValue(c, out var s) && s != null)
                _slotToCard.Remove(s);
            _cardToSlot.Remove(c);
        }
    }
}