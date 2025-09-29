// Assets/Scripts/Cartas/CardData.cs
using System.Collections.Generic;
using UnityEngine;

public enum CardKind { Base, Habilidad, Evento }
public enum Area { PM, SI, PAIM, TD }               // Producción, Interactivos, Procesamiento, Transformación
public enum Project { ReconocimientoFacial, Videojuego, AppEducativa, CortoAnimado, Administracion }

[CreateAssetMenu(menuName="Cards/CardData", fileName="Card_")]
public class CardData : ScriptableObject
{
    [Header("Info")]
    public string displayName;
    public CardKind kind;
    public Area area;

    [Header("Puntos base / habilidad")]
    public int basePoints;                 // para cartas base
    public int abilityPoints;              // para habilidades
    public List<Area> abilityAffectsAreas; // a qué áreas se puede aplicar la habilidad (ej. SI, PM)

    [Header("Proyecto (bonus/malus)")]
    public List<Project> bonusProjects;    // +10 si el proyecto activo está aquí
    public List<Project> malusProjects;    // -5  si el proyecto activo está aquí

    [Header("Visual")]
    public GameObject visualPrefab;
    public Vector3 visualLocalPosition = Vector3.zero;
    public Vector3 visualLocalEuler = Vector3.zero;
    public Vector3 visualLocalScale = Vector3.one * 0.1f;
}
