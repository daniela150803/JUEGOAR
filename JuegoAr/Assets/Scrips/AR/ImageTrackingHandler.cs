// Assets/Scripts/XR/ImageTrackingHandler.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARTrackedImageManager))]
public class ImageTrackingHandler : MonoBehaviour
{
    [Header("Prefab del tablero")]
    [SerializeField] private GameObject boardAnchorPrefab;   // Debe tener componente BoardAnchor

    [Header("Setup con GameManager")]
    [Tooltip("Si está activo, al detectar la imagen se llama a GameManager.Init(board).")]
    [SerializeField] private bool useGameManagerForSetup = true;

    // Internos
    private ARTrackedImageManager _manager;
    private readonly Dictionary<TrackableId, BoardAnchor> _boards = new();
    private readonly HashSet<TrackableId> _inited = new();

    void Awake()
    {
        _manager = GetComponent<ARTrackedImageManager>();
        if (_manager == null) Debug.LogError("[ITH] Falta ARTrackedImageManager.");
    }

    void OnEnable()
    {
        if (_manager == null) return;

#if UNITY_2021_3_OR_NEWER
        if (_manager.referenceLibrary == null)
            Debug.LogError("[ITH] ReferenceLibrary NO asignada en ARTrackedImageManager.");
        else
            Debug.Log($"[ITH] Librería OK. Imágenes: {_manager.referenceLibrary.count}");
#endif

        _manager.trackedImagesChanged += OnChanged;
    }

    void OnDisable()
    {
        if (_manager != null) _manager.trackedImagesChanged -= OnChanged;
    }

    void OnChanged(ARTrackedImagesChangedEventArgs e)
    {
        // No creamos en 'added' si el estado puede ser Limited; esperamos a Tracking en 'updated'
        foreach (var img in e.added) UpdateVisibility(img);

        foreach (var img in e.updated)
        {
            if (img.trackingState == TrackingState.Tracking && !_boards.ContainsKey(img.trackableId))
                CreateBoard(img);

            UpdateVisibility(img);
        }

        foreach (var img in e.removed) RemoveBoard(img);
    }

    void CreateBoard(ARTrackedImage img)
    {
        if (boardAnchorPrefab == null)
        {
            Debug.LogError("[ITH] Falta asignar boardAnchorPrefab.");
            return;
        }

        if (_inited.Contains(img.trackableId)) return; // ya inicializado para este id
        _inited.Add(img.trackableId);

        var boardGO = Instantiate(boardAnchorPrefab, img.transform);
        var board   = boardGO.GetComponent<BoardAnchor>();
        if (board == null)
        {
            Debug.LogError("[ITH] El prefab no tiene componente BoardAnchor.");
            Destroy(boardGO);
            return;
        }

        Debug.Log($"[ITH] Creando Board sobre '{img.referenceImage.name}' (state:{img.trackingState})");
        board.InitializeFromTrackedImage(img);
        _boards[img.trackableId] = board;

        if (useGameManagerForSetup)
        {
            var gm = FindObjectOfType<GameManager>();
            if (gm != null)
            {
                Debug.Log("[ITH] Llamando GameManager.Init(board) …");
                gm.Init(board);
            }
            else
            {
                Debug.LogWarning("[ITH] No hay GameManager en escena. Solo se creó el board.");
            }
        }
    }

    void UpdateVisibility(ARTrackedImage img)
    {
        if (_boards.TryGetValue(img.trackableId, out var board))
        {
            bool visible = img.trackingState == TrackingState.Tracking;
            board.gameObject.SetActive(visible);

            // (Opcional) ocultar/mostrar HUD si usas GameHUD con SetVisible
            var hud = FindObjectOfType<GameHUD>();
            if (hud) hud.SetVisible(visible);
        }
    }

    void RemoveBoard(ARTrackedImage img)
    {
        if (_boards.TryGetValue(img.trackableId, out var board))
        {
            Destroy(board.gameObject);
            _boards.Remove(img.trackableId);
        }
        _inited.Remove(img.trackableId);
    }
}
