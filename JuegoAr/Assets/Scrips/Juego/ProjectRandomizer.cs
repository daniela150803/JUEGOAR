// Assets/Scripts/Juego/ProjectRandomizer.cs
using System.Collections.Generic;
using UnityEngine;

public class ProjectRandomizer : MonoBehaviour
{
    [Header("Proyectos Disponibles")]
    [SerializeField] private List<ProjectData> allProjects = new List<ProjectData>();
    
    [Header("Configuración de Aleatorización")]
    [SerializeField] private bool randomizeOnStart = true;
    [SerializeField] private int minBonusAreas = 1;
    [SerializeField] private int maxBonusAreas = 3;
    [SerializeField] private int minMalusAreas = 1;
    [SerializeField] private int maxMalusAreas = 2;
    [SerializeField] private bool allowDuplicateAreas = false;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = true;

    // Lista de todas las áreas disponibles del enum
    private readonly List<Area> allAreas = new List<Area> { Area.PM, Area.SI, Area.PAIM, Area.TD };

    void Start()
    {
        if (randomizeOnStart)
        {
            RandomizeAllProjects();
        }
    }

    /// <summary>
    /// Aleatoriza todos los proyectos en la lista allProjects
    /// </summary>
    [ContextMenu("Aleatorizar Proyectos")]
    public void RandomizeAllProjects()
    {
        if (allProjects == null || allProjects.Count == 0)
        {
            Debug.LogWarning("[ProjectRandomizer] No hay proyectos asignados para aleatorizar.");
            return;
        }

        foreach (var project in allProjects)
        {
            if (project != null)
            {
                RandomizeProject(project);
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"[ProjectRandomizer] Se aleatorizaron {allProjects.Count} proyectos.");
            LogProjectDetails();
        }
    }

    
        /// <summary>
    /// Aleatoriza un proyecto específico
    /// </summary>
    public void RandomizeProject(ProjectData project)
    {
        if (project == null) return;

        // Aleatorizar áreas de bonus
        project.bonusAreas = GetRandomAreas(minBonusAreas, maxBonusAreas);
        
        // Aleatorizar áreas de malus
        project.malusAreas = GetRandomAreas(minMalusAreas, maxMalusAreas);

        // Asegurar que el displayName no esté vacío
        if (string.IsNullOrEmpty(project.displayName))
        {
            project.displayName = project.project.ToString();
        }

        // Asegurar que no haya áreas duplicadas entre bonus y malus si no se permite
        if (!allowDuplicateAreas)
        {
            RemoveDuplicateAreas(project);
        }

        if (showDebugLogs)
        {
            Debug.Log($"[ProjectRandomizer] Proyecto '{project.displayName}' aleatorizado:");
            Debug.Log($"  Bonus: {string.Join(", ", project.bonusAreas)}");
            Debug.Log($"  Malus: {string.Join(", ", project.malusAreas)}");
        }
    }

    /// <summary>
    /// Obtiene una lista aleatoria de áreas
    /// </summary>
    private List<Area> GetRandomAreas(int minCount, int maxCount)
    {
        int count = Random.Range(minCount, maxCount + 1);
        count = Mathf.Clamp(count, 0, allAreas.Count);
        
        List<Area> availableAreas = new List<Area>(allAreas);
        List<Area> selectedAreas = new List<Area>();

        for (int i = 0; i < count && availableAreas.Count > 0; i++)
        {
            int randomIndex = Random.Range(0, availableAreas.Count);
            Area selectedArea = availableAreas[randomIndex];
            selectedAreas.Add(selectedArea);
            
            if (!allowDuplicateAreas)
            {
                availableAreas.RemoveAt(randomIndex);
            }
        }

        return selectedAreas;
    }

    /// <summary>
    /// Remueve áreas duplicadas entre bonus y malus
    /// </summary>
    private void RemoveDuplicateAreas(ProjectData project)
    {
        if (project.bonusAreas == null || project.malusAreas == null) return;

        // Crear copias para no modificar las listas originales durante la iteración
        List<Area> bonusAreas = new List<Area>(project.bonusAreas);
        List<Area> malusAreas = new List<Area>(project.malusAreas);

        foreach (var area in bonusAreas)
        {
            if (malusAreas.Contains(area))
            {
                project.malusAreas.Remove(area);
                if (showDebugLogs)
                {
                    Debug.Log($"[ProjectRandomizer] Removida área duplicada '{area}' del malus del proyecto '{project.displayName}'");
                }
            }
        }
    }

    /// <summary>
    /// Obtiene un proyecto aleatorio de la lista
    /// </summary>
    public ProjectData GetRandomProject()
    {
        if (allProjects == null || allProjects.Count == 0)
        {
            Debug.LogWarning("[ProjectRandomizer] No hay proyectos disponibles.");
            return null;
        }

        int randomIndex = Random.Range(0, allProjects.Count);
        return allProjects[randomIndex];
    }

    /// <summary>
    /// Aleatoriza y devuelve un proyecto aleatorio
    /// </summary>
    public ProjectData GetRandomizedProject()
    {
        ProjectData randomProject = GetRandomProject();
        if (randomProject != null)
        {
            RandomizeProject(randomProject);
        }
        return randomProject;
    }

    /// <summary>
    /// Establece un proyecto aleatorio como activo en el GameManager
    /// </summary>
    public void SetRandomProjectInGameManager()
    {
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null)
        {
            Debug.LogWarning("[ProjectRandomizer] No se encontró GameManager en la escena.");
            return;
        }

        ProjectData randomProject = GetRandomizedProject();
        if (randomProject != null)
        {
            // Necesitarías una forma de establecer el proyecto activo en el GameManager
            // Esto depende de cómo tengas implementado tu GameManager
            SetActiveProjectInGameManager(gameManager, randomProject);
            
            if (showDebugLogs)
            {
                Debug.Log($"[ProjectRandomizer] Proyecto activo establecido a: {randomProject.displayName}");
            }
        }
    }

    /// <summary>
    /// Método para establecer el proyecto activo en el GameManager (debes adaptarlo a tu implementación)
    /// </summary>
    private void SetActiveProjectInGameManager(GameManager gm, ProjectData project)
    {
        // Esta es una implementación genérica - necesitas adaptarla a tu GameManager
        // Busca el campo o propiedad donde se almacena el proyecto activo
        var field = gm.GetType().GetField("activeProject", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        if (field != null)
        {
            field.SetValue(gm, project);
        }
        else
        {
            // Alternativa: si activeProject es público o tiene setter
            // gm.SetActiveProject(project); // Si existe este método
            Debug.LogWarning("[ProjectRandomizer] No se pudo establecer el proyecto activo. Revisa la implementación.");
        }
    }

    /// <summary>
    /// Muestra los detalles de todos los proyectos en la consola
    /// </summary>
    [ContextMenu("Mostrar Detalles de Proyectos")]
    public void LogProjectDetails()
    {
        if (allProjects == null || allProjects.Count == 0)
        {
            Debug.Log("[ProjectRandomizer] No hay proyectos para mostrar.");
            return;
        }

        Debug.Log("=== DETALLES DE PROYECTOS ===");
        foreach (var project in allProjects)
        {
            if (project != null)
            {
                string bonusText = project.bonusAreas != null ? string.Join(", ", project.bonusAreas) : "Ninguna";
                string malusText = project.malusAreas != null ? string.Join(", ", project.malusAreas) : "Ninguna";
                
                Debug.Log($"Proyecto: {project.displayName}");
                Debug.Log($"  Bonus Areas: {bonusText}");
                Debug.Log($"  Malus Areas: {malusText}");
                Debug.Log($"  Bonus Value: +{project.bonusValue}");
                Debug.Log($"  Malus Value: {project.malusValue}");
                Debug.Log("---");
            }
        }
    }

    /// <summary>
    /// Verifica si hay conflictos entre áreas bonus y malus
    /// </summary>
    [ContextMenu("Verificar Conflictos")]
    public void CheckForConflicts()
    {
        if (allProjects == null) return;

        bool hasConflicts = false;
        
        foreach (var project in allProjects)
        {
            if (project != null && project.bonusAreas != null && project.malusAreas != null)
            {
                foreach (var area in project.bonusAreas)
                {
                    if (project.malusAreas.Contains(area))
                    {
                        Debug.LogWarning($"[CONFLICTO] Proyecto '{project.displayName}': Área '{area}' aparece en bonus y malus");
                        hasConflicts = true;
                    }
                }
            }
        }

        if (!hasConflicts)
        {
            Debug.Log("[ProjectRandomizer] No se encontraron conflictos entre áreas bonus y malus.");
        }
    }

    // === Métodos de utilidad para el Inspector ===

    /// <summary>
    /// Agrega un proyecto a la lista (útil desde el Inspector)
    /// </summary>
    public void AddProject(ProjectData project)
    {
        if (project != null && !allProjects.Contains(project))
        {
            allProjects.Add(project);
            Debug.Log($"[ProjectRandomizer] Proyecto '{project.displayName}' agregado a la lista.");
        }
    }

    /// <summary>
    /// Limpia la lista de proyectos
    /// </summary>
    [ContextMenu("Limpiar Lista de Proyectos")]
    public void ClearProjectList()
    {
        allProjects.Clear();
        Debug.Log("[ProjectRandomizer] Lista de proyectos limpiada.");
    }

    /// <summary>
    /// Carga todos los ProjectData desde la carpeta Resources
    /// </summary>
    [ContextMenu("Cargar Proyectos desde Resources")]
    public void LoadProjectsFromResources()
    {
        ProjectData[] projects = Resources.LoadAll<ProjectData>("");
        allProjects.Clear();
        allProjects.AddRange(projects);
        
        Debug.Log($"[ProjectRandomizer] Cargados {projects.Length} proyectos desde Resources.");
    }
}