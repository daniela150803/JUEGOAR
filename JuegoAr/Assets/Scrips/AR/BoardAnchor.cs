// Assets/Scripts/Board/BoardAnchor.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

public class BoardAnchor : MonoBehaviour
{
    [Header("Grid")]
    [Min(1)] public int rows = 1;
    [Min(1)] public int cols = 6;

    [Tooltip("Separación entre celdas (m).")]
    [SerializeField] float slotGap = 0.02f;

    [Tooltip("Altura del collider en Y.")]
    [SerializeField] float slotColliderHeight = 0.003f;

    [Header("Tags/Layers")]
    [SerializeField] string slotTag = "Slot";
    [SerializeField] string slotLayerName = "Slot";

    [Header("Visual de Slot")]
    public bool keepCardAspect = true;
    [Range(0.4f, 0.9f)] public float cardAspect = 3f / 4f;  // ancho/alto: 0.75 = carta 3:4
    [Range(0.5f, 1f)]  public float visualPadding = 0.9f;   // margen dentro de la celda
    [Range(0.5f, 1.6f)] public float visualScale = 1.2f;    // ← ¡Agrandar aquí!

    [Tooltip("Permitir que el tamaño visual exceda los límites de la celda.")]
    public bool allowOverlap = false;

    [Tooltip("Escalar también el collider al tamaño visual (si no, usa tamaño de celda).")]
    public bool expandColliderWithVisual = true;

    [Tooltip("Material para slots del jugador A (verde).")]
    public Material allySlotMat;
    [Tooltip("Material para slots del jugador B (rojo).")]
    public Material enemySlotMat;

    [HideInInspector] public Vector2 boardSize;
    [HideInInspector] public List<Transform> slots = new();

    int _slotLayer = -1;

    void Awake()
    {
        _slotLayer = LayerMask.NameToLayer(slotLayerName);
        if (_slotLayer < 0)
            Debug.LogWarning($"[BoardAnchor] La Layer '{slotLayerName}' no existe.");
    }

    public void InitializeFromTrackedImage(ARTrackedImage tracked)
    {
        boardSize = tracked.size;
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        transform.localScale = Vector3.one;

        GenerateGrid();
    }

    public void GenerateGrid()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);
        slots.Clear();

        if (boardSize == Vector2.zero)
        {
            Debug.LogWarning("[BoardAnchor] boardSize = 0. ¿Llamaste InitializeFromTrackedImage?");
            return;
        }

        // Tamaño de celda
        float cellW = Mathf.Max(0.01f, (boardSize.x - (cols + 1) * slotGap) / cols);
        float cellH = Mathf.Max(0.01f, (boardSize.y - (rows + 1) * slotGap) / rows);

        // Origen (esquina inferior-izquierda)
        float startX = -boardSize.x * 0.5f + slotGap + cellW * 0.5f;
        float startZ = -boardSize.y * 0.5f + slotGap + cellH * 0.5f;

        // Tamaño visual base (con padding)
        float visW = cellW * visualPadding;
        float visH = cellH * visualPadding;

        // Mantener aspect ratio (ancho/alto = cardAspect)
        if (keepCardAspect)
        {
            // Ajuste para que visW:visH ≈ cardAspect sin salirse del padding
            float wantW = visH * cardAspect;
            float wantH = visW / cardAspect;

            if (wantW <= visW) visW = wantW;   // encaja por ancho a partir del alto
            else visH = wantH;                 // encaja por alto a partir del ancho
        }

        // Escala extra para agrandar
        visW *= visualScale;
        visH *= visualScale;

        // Si no permitimos solapar, cap al tamaño de celda
        if (!allowOverlap)
        {
            visW = Mathf.Min(visW, cellW);
            visH = Mathf.Min(visH, cellH);
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                var slot = new GameObject($"Slot_{r}_{c}");
                slot.transform.SetParent(transform, false);

                float x = startX + c * (cellW + slotGap);
                float z = startZ + r * (cellH + slotGap);
                slot.transform.localPosition = new Vector3(x, 0f, z);

                if (!string.IsNullOrEmpty(slotTag)) slot.tag = slotTag;
                if (_slotLayer >= 0) slot.layer = _slotLayer;

                // Collider
                var col = slot.AddComponent<BoxCollider>();
                if (expandColliderWithVisual)
                    col.size = new Vector3(visW, slotColliderHeight, visH);
                else
                    col.size = new Vector3(cellW, slotColliderHeight, cellH);
                col.center = Vector3.zero;

                // Visual (quad)
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Quad";
                quad.transform.SetParent(slot.transform, false);
                quad.transform.localRotation = Quaternion.Euler(90, 0, 0);
                quad.transform.localScale = new Vector3(visW, visH, 1f);

                var mr = quad.GetComponent<MeshRenderer>();
                bool isLeftSide = (c < cols / 2f);
                mr.material = isLeftSide ? allySlotMat : enemySlotMat;

                Destroy(quad.GetComponent<Collider>()); // que el quad no capture raycasts

                slots.Add(slot.transform);
            }
        }
    }

    public Bounds GetLocalBounds()
    {
        var size = new Vector3(boardSize.x, 0.001f, boardSize.y);
        return new Bounds(Vector3.zero, size);
    }
}
