// Assets/Scripts/UI/GameHUD.cs
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class GameHUD : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] public GameManager gm;
    [SerializeField] public TextMeshProUGUI txtP1;
    [SerializeField] public TextMeshProUGUI txtP2;
    [SerializeField] public TextMeshProUGUI txtTurno;
    [SerializeField] public Button btnFinTurno;
    [SerializeField] private GameObject root; // panel raíz del HUD (Canvas o panel principal)

    void Awake()
    {
        // Botón Fin de turno
        if (btnFinTurno != null)
            btnFinTurno.onClick.AddListener(() => { if (gm != null) gm.EndTurn(); });

        // Fallback del root
        if (root == null) root = gameObject;

        // 🔒 Importante: que el HUD NO bloquee toques (solo botones quedan interactivos)
        foreach (var g in GetComponentsInChildren<Graphic>(true))
        {
            bool interactivo =
                g.GetComponentInParent<Button>() != null ||
                g.GetComponentInParent<Toggle>() != null ||
                g.GetComponentInParent<Slider>() != null;

            g.raycastTarget = interactivo; // textos e imágenes NO bloquean; botones SÍ
        }
    }

    void OnEnable()
    {
        if (gm != null) gm.OnStateChanged += Refresh;
        Refresh(); // primer pintado por si Init ya corrió
    }

    void OnDisable()
    {
        if (gm != null) gm.OnStateChanged -= Refresh;
    }

    // Público por si quieres llamarlo desde otros scripts
    public void Refresh()
    {
        if (gm == null) return;

        int p1Vida = gm.GetLife(1);
        int p2Vida = gm.GetLife(2);
        int p1Pts  = gm.GetScorePreview(1);
        int p2Pts  = gm.GetScorePreview(2);
        int turno  = gm.GetTurnNumber();

        if (txtP1)    txtP1.text    = $"P1  Vida: {p1Vida}  |  Puntos: {p1Pts}";
        if (txtP2)    txtP2.text    = $"P2  Vida: {p2Vida}  |  Puntos: {p2Pts}";
        if (txtTurno) txtTurno.text = $"Turno: {turno}";
    }

    // Mostrar/ocultar HUD (lo llama ImageTrackingHandler según Tracking)
    public void SetVisible(bool visible)
    {
        if (root != null) root.SetActive(visible);
    }
}
