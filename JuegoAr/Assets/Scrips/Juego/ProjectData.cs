// Assets/Scripts/Juego/ProjectData.cs
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Game/Project", fileName = "Project_")]
public class ProjectData : ScriptableObject
{
    public Project project;
    public string displayName;
    public int bonusValue = 10;
    public int malusValue = -5;

    // Áreas favorecidas / penalizadas (útil cuando no listas proyecto por carta)
    public List<Area> bonusAreas;
    public List<Area> malusAreas;

    public ProjectData Clone()
{
    // Crea una instancia en tiempo de ejecución (no persistente)
    ProjectData clone = Instantiate(this);
    // Opcional: desactivar la persistencia para evitar advertencias
    // (no es necesario en la mayoría de los casos)
    return clone;
}
}

