using UnityEngine;

[CreateAssetMenu(menuName = "Cards/CardData", fileName = "CardData_")]
public class CardData : ScriptableObject
{
    [Header("Info")]
    public string id = "card_001";
    public string displayName = "Carta Base";
    public int cost = 1;
    public int attack = 1;
    public int defense = 1;

    [Header("Visual")]
    public GameObject visualPrefab;                 // modelo/arte intercambiable
    public Vector3 visualLocalPosition = Vector3.zero;
    public Vector3 visualLocalEuler = Vector3.zero; // rota si tu modelo no queda “plano”
    public Vector3 visualLocalScale = Vector3.one * 0.1f; // aprox 10 cm
}
