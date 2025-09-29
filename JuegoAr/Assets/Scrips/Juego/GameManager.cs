// Assets/Scripts/Juego/GameManager.cs
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System.Collections;
using System.Linq;

public class GameManager : MonoBehaviour
{
    [Header("Refs")]
    [SerializeField] private GameObject cardBasePrefab;
    [SerializeField] private DragOnBoardMulti drag;
    // REMOVIDO: [SerializeField] private ProjectData activeProject;
    [SerializeField] private Transform uiAnchor;

    [Header("Aleatorización de Proyectos")]
    [SerializeField] private ProjectRandomizer projectRandomizer;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI txtMensaje;

    [Header("Mazos Jugador 1")]
    [SerializeField] private List<CardData> p1BaseDeck = new();
    [SerializeField] private List<CardData> p1SkillDeck = new();

    [Header("Mazos Jugador 2")]
    [SerializeField] private List<CardData> p2BaseDeck = new();
    [SerializeField] private List<CardData> p2SkillDeck = new();

    [Header("Parámetros")]
    [SerializeField] private int startLife = 100;
    [SerializeField] private int startingBase = 1;
    [SerializeField] private int startingSkill = 2;
    [SerializeField] private float handZOffset = 0.15f;
    [SerializeField] private float handSpacing = 0.08f;
    [SerializeField] private int maxSkillsPerBase = 2;
    [SerializeField] private int cardsToConsolidate = 6;

    #region Mensajes (UI)
    public string LastResultMessage { get; private set; } = "";
    public System.Action<string> OnShowMessage;
    #endregion

    // ===== Estado =====
    private BoardAnchor _board;
    private bool _alreadyInit = false;

    private int _currentPlayer = 1;
    private int _round = 1;
    private int _skillsPlayedThisTurn = 0;
    private bool _basePlayedThisTurn = false;

    private int _p1Life, _p2Life;
    private int _p1Banked = 0, _p2Banked = 0;

    public System.Action OnStateChanged;

    // manos
    private readonly List<CardController> _p1Hand = new();
    private readonly List<CardController> _p2Hand = new();
    private readonly Dictionary<CardController, int> _owner = new();

    // mesa
    private readonly List<CardController> _p1Bases = new();
    private readonly List<CardController> _p2Bases = new();
    private readonly Dictionary<CardController, List<CardController>> _skillsOnBase = new();

    // === control de cartas ya usadas para evitar repeticiones por jugador ===
    private readonly HashSet<CardData> _p1UsedCards = new();
    private readonly HashSet<CardData> _p2UsedCards = new();

    // ===== MAZOS ALEATORIOS SIN REPETICIÓN =====
    private List<CardData> _p1BaseDeckShuffled = new();
    private List<CardData> _p1SkillDeckShuffled = new();
    private List<CardData> _p2BaseDeckShuffled = new();
    private List<CardData> _p2SkillDeckShuffled = new();

    private int _p1BaseIndex = 0;
    private int _p1SkillIndex = 0;
    private int _p2BaseIndex = 0;
    private int _p2SkillIndex = 0;

    // ===== PROYECTO ACTIVO (privado, sin Inspector) =====
    private ProjectData activeProject;

    // ===== API HUD =====
    public int GetLife(int player) => (player == 1 ? _p1Life : _p2Life);
    public int GetTurnNumber() => _round;
    public int GetCurrentPlayer() => _currentPlayer;
    public int GetOwner(CardController card)
    {
        if (card == null) return -1;
        return _owner.TryGetValue(card, out var p) ? p : -1;
    }
    public int GetScorePreview(int player) =>
        (player == 1 ? _p1Banked : _p2Banked) + ComputeTotalPoints(player);

    // ===== Init =====
        public void Init(BoardAnchor board)
    {
        if (_alreadyInit && _board == board) return;
        _alreadyInit = true;

        if (cardBasePrefab == null || drag == null)
        {
            Debug.LogError("[GM] Falta asignar CardBasePrefab / DragOnBoardMulti.");
            return;
        }

        // Validar ProjectRandomizer
        if (projectRandomizer == null)
        {
            Debug.LogError("[GM] projectRandomizer NO está asignado en el Inspector!");
            return;
        }

        // Obtener y clonar proyecto aleatorio
        ProjectData randomProject = projectRandomizer.GetRandomizedProject();
        if (randomProject == null)
        {
            Debug.LogError("[GM] No se pudo obtener un proyecto aleatorio.");
            return;
        }

        activeProject = randomProject.Clone();

        Debug.Log($"[GM] Proyecto activo: {activeProject.displayName} (Bonus: +{activeProject.bonusValue}, Malus: {activeProject.malusValue})");

        _board = board;
        drag.SetBoard(board);

        drag.CardSnapped -= OnCardSnapped;
        drag.CardSnapped += OnCardSnapped;

        _p1Life = _p2Life = startLife;
        _p1Banked = _p2Banked = 0;
        _round = 1; _currentPlayer = 1;
        _basePlayedThisTurn = false; _skillsPlayedThisTurn = 0;
        LastResultMessage = "";

        _p1Hand.Clear(); _p2Hand.Clear();
        _p1Bases.Clear(); _p2Bases.Clear();
        _owner.Clear(); _skillsOnBase.Clear();
        _p1UsedCards.Clear(); _p2UsedCards.Clear();

        // ===== INICIALIZAR MAZOS ALEATORIOS =====
        InitializeShuffledDecks();

        DealHand(1, startingBase, startingSkill);
        DealHand(2, startingBase, startingSkill);

        // >>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>
        // MOSTRAR PROYECTO EN EL TXT MENSAJE AL FINAL
        if (txtMensaje != null)
        {
            string projectName = string.IsNullOrEmpty(activeProject.displayName) 
                ? activeProject.project.ToString() // Usa el enum como fallback
                : activeProject.displayName;

            txtMensaje.text = $"<color=white><b>Proyecto:</b> {projectName}</color>\n<color=green><b>Bonus:</b> +{activeProject.bonusValue}</color> | <color=red><b>Malus:</b> {activeProject.malusValue}</color>";
        }
        else
        {
            Debug.LogError("[UI] txtMensaje NO está asignado en el Inspector!");
        }
        // <<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<

        Notify();
    }

    // ===== INICIALIZACIÓN DE MAZOS ALEATORIOS =====
    void InitializeShuffledDecks()
    {
        // Mazo Base Jugador 1
        _p1BaseDeckShuffled = new List<CardData>(p1BaseDeck);
        ShuffleDeck(_p1BaseDeckShuffled);
        _p1BaseIndex = 0;
        Debug.Log($"[MAZOS] Jugador 1 - Mazo Base: {_p1BaseDeckShuffled.Count} cartas mezcladas");

        // Mazo Habilidad Jugador 1
        _p1SkillDeckShuffled = new List<CardData>(p1SkillDeck);
        ShuffleDeck(_p1SkillDeckShuffled);
        _p1SkillIndex = 0;
        Debug.Log($"[MAZOS] Jugador 1 - Mazo Habilidad: {_p1SkillDeckShuffled.Count} cartas mezcladas");

        // Mazo Base Jugador 2
        _p2BaseDeckShuffled = new List<CardData>(p2BaseDeck);
        ShuffleDeck(_p2BaseDeckShuffled);
        _p2BaseIndex = 0;
        Debug.Log($"[MAZOS] Jugador 2 - Mazo Base: {_p2BaseDeckShuffled.Count} cartas mezcladas");

        // Mazo Habilidad Jugador 2
        _p2SkillDeckShuffled = new List<CardData>(p2SkillDeck);
        ShuffleDeck(_p2SkillDeckShuffled);
        _p2SkillIndex = 0;
        Debug.Log($"[MAZOS] Jugador 2 - Mazo Habilidad: {_p2SkillDeckShuffled.Count} cartas mezcladas");
    }

    // ===== MEZCLAR MAZOS =====
    void ShuffleDeck(List<CardData> deck)
    {
        for (int i = 0; i < deck.Count; i++)
        {
            CardData temp = deck[i];
            int randomIndex = Random.Range(i, deck.Count);
            deck[i] = deck[randomIndex];
            deck[randomIndex] = temp;
        }
    }

    // ===== REINICIAR MAZOS CUANDO SE ACABAN =====
    void ReshuffleDeckIfNeeded(int player, bool isBaseDeck)
    {
        if (player == 1)
        {
            if (isBaseDeck && _p1BaseIndex >= _p1BaseDeckShuffled.Count)
            {
                Debug.Log("[MAZOS] ¡Mazo Base Jugador 1 agotado! Mezclando de nuevo...");
                ShuffleDeck(_p1BaseDeckShuffled);
                _p1BaseIndex = 0;
            }
            else if (!isBaseDeck && _p1SkillIndex >= _p1SkillDeckShuffled.Count)
            {
                Debug.Log("[MAZOS] ¡Mazo Habilidad Jugador 1 agotado! Mezclando de nuevo...");
                ShuffleDeck(_p1SkillDeckShuffled);
                _p1SkillIndex = 0;
            }
        }
        else
        {
            if (isBaseDeck && _p2BaseIndex >= _p2BaseDeckShuffled.Count)
            {
                Debug.Log("[MAZOS] ¡Mazo Base Jugador 2 agotado! Mezclando de nuevo...");
                ShuffleDeck(_p2BaseDeckShuffled);
                _p2BaseIndex = 0;
            }
            else if (!isBaseDeck && _p2SkillIndex >= _p2SkillDeckShuffled.Count)
            {
                Debug.Log("[MAZOS] ¡Mazo Habilidad Jugador 2 agotado! Mezclando de nuevo...");
                ShuffleDeck(_p2SkillDeckShuffled);
                _p2SkillIndex = 0;
            }
        }
    }

    void OnDestroy()
    {
        if (drag != null) drag.CardSnapped -= OnCardSnapped;
    }

    // ===== Turnos =====
    public void EndTurn()
    {
        if (_currentPlayer == 1)
        {
            // Jugador 2 roba 1 carta de habilidad al inicio de su turno
            SpawnInHand(2, DrawFrom(2, false));
            ReflowHand(2);

            _currentPlayer = 2;
            _basePlayedThisTurn = false;
            _skillsPlayedThisTurn = 0;

            Notify();
            return;
        }

        CalculateEndOfRoundDamage();

        if (CheckForWinner())
        {
            Notify();
            return;
        }

        _round++;

        // Jugador 1 roba 1 carta de habilidad al inicio de su turno
        SpawnInHand(1, DrawFrom(1, false));
        ReflowHand(1);

        _currentPlayer = 1;
        _basePlayedThisTurn = false;
        _skillsPlayedThisTurn = 0;

        Notify();
    }

    void CalculateEndOfRoundDamage()
    {
        int p1Points = ComputeTotalPoints(1);
        int p2Points = ComputeTotalPoints(2);

        if (p1Points == p2Points)
        {
            LastResultMessage = $"Turno {_round}: Empate! P1: {p1Points} vs P2: {p2Points} - Sin daño";
            if (txtMensaje) txtMensaje.text = LastResultMessage;
            return;
        }

        const int fixedDamage = 25; // Daño fijo

        if (p1Points > p2Points)
        {
            _p2Life -= fixedDamage;
            LastResultMessage = $"Turno {_round}: P1 gana! {p1Points} vs {p2Points} - P2 pierde {fixedDamage} vida (Vida restante: {_p2Life})";
        }
        else
        {
            _p1Life -= fixedDamage;
            LastResultMessage = $"Turno {_round}: P2 gana! {p2Points} vs {p1Points} - P1 pierde {fixedDamage} vida (Vida restante: {_p1Life})";
        }

        if (txtMensaje) txtMensaje.text = LastResultMessage;
        OnShowMessage?.Invoke(LastResultMessage);
    }

    bool CheckForWinner()
    {
        if (_p1Life <= 0 && _p2Life <= 0)
        {
            LastResultMessage = "¡Empate! Ambos jugadores quedaron sin vida.";
        }
        else if (_p1Life <= 0)
        {
            LastResultMessage = "¡Jugador 2 gana! Jugador 1 se quedó sin vida.";
        }
        else if (_p2Life <= 0)
        {
            LastResultMessage = "¡Jugador 1 gana! Jugador 2 se quedó sin vida.";
        }
        else
        {
            return false;
        }

        OnShowMessage?.Invoke(LastResultMessage);
        if (txtMensaje) txtMensaje.text = LastResultMessage;
        return true;
    }

    // ===== Robar / Instanciar en mano =====
    void DealHand(int player, int nBase, int nSkill)
    {
        for (int i = 0; i < nBase; i++) SpawnInHand(player, DrawFrom(player, true));
        for (int i = 0; i < nSkill; i++) SpawnInHand(player, DrawFrom(player, false));
        ReflowHand(player);
    }

    // ===== NUEVO SISTEMA DE ROBAR CARTAS SIN REPETICIÓN =====
    CardData DrawFrom(int player, bool baseDeck)
    {
        // Verificar si necesitamos mezclar el mazo de nuevo
        ReshuffleDeckIfNeeded(player, baseDeck);

        if (player == 1)
        {
            if (baseDeck)
            {
                if (_p1BaseIndex < _p1BaseDeckShuffled.Count)
                {
                    CardData card = _p1BaseDeckShuffled[_p1BaseIndex];
                    _p1BaseIndex++;
                    Debug.Log($"[ROBAR] Jugador 1 roba Base: {card.displayName} ({_p1BaseIndex}/{_p1BaseDeckShuffled.Count})");
                    return card;
                }
            }
            else
            {
                if (_p1SkillIndex < _p1SkillDeckShuffled.Count)
                {
                    CardData card = _p1SkillDeckShuffled[_p1SkillIndex];
                    _p1SkillIndex++;
                    Debug.Log($"[ROBAR] Jugador 1 roba Habilidad: {card.displayName} ({_p1SkillIndex}/{_p1SkillDeckShuffled.Count})");
                    return card;
                }
            }
        }
        else
        {
            if (baseDeck)
            {
                if (_p2BaseIndex < _p2BaseDeckShuffled.Count)
                {
                    CardData card = _p2BaseDeckShuffled[_p2BaseIndex];
                    _p2BaseIndex++;
                    Debug.Log($"[ROBAR] Jugador 2 roba Base: {card.displayName} ({_p2BaseIndex}/{_p2BaseDeckShuffled.Count})");
                    return card;
                }
            }
            else
            {
                if (_p2SkillIndex < _p2SkillDeckShuffled.Count)
                {
                    CardData card = _p2SkillDeckShuffled[_p2SkillIndex];
                    _p2SkillIndex++;
                    Debug.Log($"[ROBAR] Jugador 2 roba Habilidad: {card.displayName} ({_p2SkillIndex}/{_p2SkillDeckShuffled.Count})");
                    return card;
                }
            }
        }

        Debug.LogWarning($"[ROBAR] No hay cartas disponibles para Jugador {player} ({(baseDeck ? "Base" : "Habilidad")})");
        return null;
    }

    void SpawnInHand(int player, CardData data)
    {
        if (data == null) return;

        var go = Instantiate(cardBasePrefab, _board.transform);
        var ctrl = go.GetComponent<CardController>();
        ctrl.SetData(data);

        float z = (player == 1
            ? -_board.boardSize.y * 0.5f - handZOffset
            : +_board.boardSize.y * 0.5f + handZOffset);

        go.transform.localPosition = new Vector3(0f, 0f, z);
        drag.RegisterCard(go.transform);
        _owner[ctrl] = player;

        if (player == 1) _p1Hand.Add(ctrl); else _p2Hand.Add(ctrl);
    }

    void ReflowHand(int player)
    {
        var list = (player == 1 ? _p1Hand : _p2Hand);
        float startX = -(handSpacing * (list.Count - 1)) * 0.5f;
        float z = (player == 1
            ? -_board.boardSize.y * 0.5f - handZOffset
            : +_board.boardSize.y * 0.5f + handZOffset);

        for (int i = 0; i < list.Count; i++)
        {
            list[i].transform.localPosition = new Vector3(startX + i * handSpacing, 0f, z);
        }
    }

    void ReturnToHand(CardController card)
    {
        if (card == null) return;
        if (!_owner.TryGetValue(card, out var player)) player = 1;
        var list = (player == 1 ? _p1Hand : _p2Hand);
        if (!list.Contains(card)) list.Add(card);
        ReflowHand(player);
    }

    // ===== PUNTUACIÓN =====
    int ComputeTotalPoints(int player)
    {
        if (activeProject == null) return 0;

        int total = 0;
        var bases = (player == 1 ? _p1Bases : _p2Bases);

        foreach (var baseCard in bases)
        {
            if (baseCard == null || baseCard.Data == null) continue;
            total += CalculateCardPoints(baseCard);

            if (_skillsOnBase.TryGetValue(baseCard, out var skills) && skills != null)
            {
                foreach (var skillCard in skills)
                {
                    if (skillCard == null || skillCard.Data == null) continue;

                    // Solo suma si el área de la base está en las áreas de formación del proyecto
                    if (activeProject != null && 
                        activeProject.bonusAreas != null && 
                        activeProject.bonusAreas.Contains(baseCard.Data.area))
                    {
                        // Y además, la habilidad debe afectar esa área
                        if (skillCard.Data.abilityAffectsAreas != null &&
                            skillCard.Data.abilityAffectsAreas.Contains(baseCard.Data.area))
                        {
                            total += CalculateCardPoints(skillCard);
                        }
                    }
                }
            }
        }

        return total;
    }

    int CalculateCardPoints(CardController card)
    {
        if (card == null || card.Data == null || activeProject == null) return 0;

        int points = card.Data.kind == CardKind.Base ? card.Data.basePoints : card.Data.abilityPoints;

        if (card.Data.bonusProjects != null && card.Data.bonusProjects.Contains(activeProject.project))
            points += activeProject.bonusValue;

        if (card.Data.malusProjects != null && card.Data.malusProjects.Contains(activeProject.project))
            points += activeProject.malusValue;

        if (activeProject.bonusAreas != null && activeProject.bonusAreas.Contains(card.Data.area))
            points += activeProject.bonusValue;

        if (activeProject.malusAreas != null && activeProject.malusAreas.Contains(card.Data.area))
            points += activeProject.malusValue;

        return points;
    }

    // ===== Snap desde el drag =====
    public void OnCardSnapped(CardController card, Transform slot)
    {
        if (card == null || card.Data == null) return;

        Debug.Log($"[SNAP] Carta '{card.Data.displayName}' colocada en slot");

        if (_p1Hand.Remove(card)) ReflowHand(1);
        if (_p2Hand.Remove(card)) ReflowHand(2);

        if (card.Data.kind == CardKind.Base)
        {
            if (_basePlayedThisTurn)
            {
                Debug.Log("[GM] Ya jugaste 1 base este turno.");
                ReturnToHand(card);
                Notify();
                return;
            }

            // En AR, todas las bases se colocan en la mitad (sobre el libro)
            // Las asignamos al jugador actual
            if (_currentPlayer == 1)
            {
                _p1Bases.Add(card);
                Debug.Log($"[SNAP] Base '{card.Data.displayName}' añadida a Jugador 1 (mitad)");
            }
            else
            {
                _p2Bases.Add(card);
                Debug.Log($"[SNAP] Base '{card.Data.displayName}' añadida a Jugador 2 (mitad)");
            }

            if (!_skillsOnBase.ContainsKey(card)) _skillsOnBase[card] = new List<CardController>();
            _basePlayedThisTurn = true;
        }
        else if (card.Data.kind == CardKind.Habilidad)
        {
            // >>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>
            // REGLA: Si no hay ninguna base en la mesa, NO se puede jugar habilidad
            if (_p1Bases.Count == 0 && _p2Bases.Count == 0)
            {
                Debug.Log("[GM] Primero debes colocar una carta de base.");
                if (txtMensaje != null) txtMensaje.text = "Primero debes colocar una carta de base.";
                ReturnToHand(card);
                Notify();
                return;
            }
            // <<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<<

            if (_skillsPlayedThisTurn >= 2)
            {
                Debug.Log("[GM] Límite de habilidades este turno (2).");
                if (txtMensaje != null) txtMensaje.text = "Límite de habilidades este turno (2).";
                ReturnToHand(card);
                Notify();
                return;
            }

            var baseTarget = FindNearestBaseSameSide(card);
            if (baseTarget == null)
            {
                Debug.Log("[GM] Suelta la habilidad cerca de una base tuya.");
                if (txtMensaje != null) txtMensaje.text = "Suelta la habilidad cerca de una base tuya.";
                ReturnToHand(card);
                Notify();
                return;
            }

            if (!_skillsOnBase.ContainsKey(baseTarget))
                _skillsOnBase[baseTarget] = new List<CardController>();

            if (_skillsOnBase[baseTarget].Count >= maxSkillsPerBase)
            {
                Debug.Log("[GM] Esa base ya tiene el máximo de habilidades.");
                if (txtMensaje != null) txtMensaje.text = "Esa base ya tiene el máximo de habilidades.";
                ReturnToHand(card);
                Notify();
                return;
            }

            _skillsOnBase[baseTarget].Add(card);
            card.transform.SetParent(baseTarget.transform, true);
            _skillsPlayedThisTurn++;
            Debug.Log($"[SNAP] Habilidad '{card.Data.displayName}' añadida a base '{baseTarget.Data.displayName}'");
        }

        // Calcular puntos inmediatos para mostrar feedback
        int puntosCarta = CalculateCardPoints(card);
        int puntosTotales = ComputeTotalPoints(_currentPlayer);
        
        string msg = $"{card.Data.displayName} → {puntosCarta} puntos (Total: {puntosTotales})";
        if (txtMensaje != null) txtMensaje.text = msg;
        Debug.Log($"[UI] {msg}");

        TryConsolidateIfMaxReached();
        Notify();
    }

    // ===== CONSOLIDACIÓN CORREGIDA =====
    void TryConsolidateIfMaxReached()
    {
        // Filtrar nulos antes de contar
        var p1BasesClean = _p1Bases.Where(b => b != null).ToList();
        var p2BasesClean = _p2Bases.Where(b => b != null).ToList();

        int totalCartas = p1BasesClean.Count + p2BasesClean.Count;

        foreach (var kv in _skillsOnBase.ToList()) // ToList() para evitar modificación durante iteración
        {
            if (kv.Key == null || kv.Value == null)
            {
                // Limpieza defensiva: eliminar entradas inválidas
                _skillsOnBase.Remove(kv.Key);
                continue;
            }

            var skillsClean = kv.Value.Where(s => s != null).ToList();
            totalCartas += skillsClean.Count;

            // Actualizar la lista limpia (opcional, pero seguro)
            _skillsOnBase[kv.Key] = skillsClean;
        }

        Debug.Log($"[CONSOLIDACIÓN] Cartas en mesa: {totalCartas} (límite: {cardsToConsolidate})");

        if (totalCartas < cardsToConsolidate) return;

        Debug.Log($"[CONSOLIDACIÓN] Activada con {cardsToConsolidate} cartas");

        int p1Pts = ComputeTotalPoints(1);
        int p2Pts = ComputeTotalPoints(2);

        List<CardController> allCardsToDestroy = new List<CardController>();

        // Usar listas limpias
        foreach (var b in p1BasesClean)
        {
            allCardsToDestroy.Add(b);
            if (drag != null) drag.ForceFreeSlot(drag.GetSlotOf(b));
            if (_skillsOnBase.TryGetValue(b, out var skills))
            {
                foreach (var s in skills.Where(s => s != null))
                {
                    allCardsToDestroy.Add(s);
                    if (drag != null) drag.ForceFreeSlot(drag.GetSlotOf(s));
                }
            }
        }

        foreach (var b in p2BasesClean)
        {
            allCardsToDestroy.Add(b);
            if (drag != null) drag.ForceFreeSlot(drag.GetSlotOf(b));
            if (_skillsOnBase.TryGetValue(b, out var skills))
            {
                foreach (var s in skills.Where(s => s != null))
                {
                    allCardsToDestroy.Add(s);
                    if (drag != null) drag.ForceFreeSlot(drag.GetSlotOf(s));
                }
            }
        }

        Debug.Log($"[CONSOLIDACIÓN] Total cartas a destruir: {allCardsToDestroy.Count}");

        // Desregistrar del drag system
        foreach (var card in allCardsToDestroy)
        {
            if (card != null && drag != null)
                drag.UnregisterCard(card.transform);
        }

        // Sumar puntos
        _p1Banked += p1Pts;
        _p2Banked += p2Pts;

        // Limpiar listas (ya están limpias, pero resetear)
        _p1Bases.Clear();
        _p2Bases.Clear();
        _skillsOnBase.Clear();

        string msg = $"¡Consolidación! P1: +{p1Pts} (Total: {_p1Banked}) | P2: +{p2Pts} (Total: {_p2Banked})";
        if (txtMensaje != null) txtMensaje.text = msg;
        OnShowMessage?.Invoke(msg);

        Debug.Log($"[CONSOLIDACIÓN] {msg}");

        // Destruir ya
        foreach (var card in allCardsToDestroy)
        {
            if (card != null && card.gameObject != null)
                Destroy(card.gameObject);
        }

        // Y por seguridad también en el siguiente frame
        StartCoroutine(DestroyCardsNextFrame(allCardsToDestroy));

        // Dar nuevas cartas tras consolidación: 1 base + 2 habilidades por jugador
        // Jugador 1
        if (DrawFrom(1, true) is CardData baseP1) SpawnInHand(1, baseP1);
        if (DrawFrom(1, false) is CardData skillP1a) SpawnInHand(1, skillP1a);
        if (DrawFrom(1, false) is CardData skillP1b) SpawnInHand(1, skillP1b);

        // Jugador 2
        if (DrawFrom(2, true) is CardData baseP2) SpawnInHand(2, baseP2);
        if (DrawFrom(2, false) is CardData skillP2a) SpawnInHand(2, skillP2a);
        if (DrawFrom(2, false) is CardData skillP2b) SpawnInHand(2, skillP2b);

        ReflowHand(1);
        ReflowHand(2);

        // Limpieza extra si existe
        var cleanMethod = drag.GetType().GetMethod("CleanupNulls");
        if (cleanMethod != null) cleanMethod.Invoke(drag, null);

        Notify();
    }

    private IEnumerator DestroyCardsNextFrame(List<CardController> cards)
    {
        yield return null;
        foreach (var card in cards)
        {
            if (card != null && card.gameObject != null)
                Destroy(card.gameObject);
        }
        Debug.Log($"[CONSOLIDACIÓN] {cards.Count} cartas destruidas exitosamente");
    }

    bool IsRightSide(CardController c) => c.transform.localPosition.x > 0f;

    CardController FindNearestBaseSameSide(CardController skill)
    {
        var list = IsRightSide(skill) ? _p2Bases : _p1Bases;
        CardController best = null; float bestD = float.MaxValue;

        foreach (var b in list)
        {
            if (b == null) continue;
            float d = (b.transform.position - skill.transform.position).sqrMagnitude;
            if (d < bestD) { bestD = d; best = b; }
        }
        return best;
    }

    void Notify() => OnStateChanged?.Invoke();
}