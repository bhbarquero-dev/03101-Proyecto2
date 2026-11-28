namespace _03101_Proyecto2.Contracts.Indicadores;

/// <summary>
/// Indicadores del dashboard (GET /api/indicadores, HU-06). El Administrador los recibe sobre todos los
/// proyectos; el Usuario, sobre los proyectos en los que participa (HU-07).
/// </summary>
public sealed record IndicadoresResponse(
    int ProyectosActivos,
    IReadOnlyList<ConteoPorEstado> TareasPorEstado,
    int MisTareas,
    int MisTareasAbiertas,
    IReadOnlyList<AvanceProyecto> AvancePorProyecto,
    IReadOnlyList<CargaUsuario>? CargaPorUsuario);

/// <summary>Cantidad de tareas en un estado; incluye los estados sin tareas, con cantidad 0.</summary>
public sealed record ConteoPorEstado(int IdEstado, string Estado, int Cantidad);

/// <summary>Tareas completadas sobre el total de un proyecto activo.</summary>
public sealed record AvanceProyecto(int IdProyecto, string Proyecto, DateOnly FechaFinEstimada, int TotalTareas, int TareasCompletadas);

/// <summary>Tareas abiertas (pendientes o en progreso) de un usuario activo. Solo la recibe el Administrador.</summary>
public sealed record CargaUsuario(int IdUsuario, string Usuario, int TareasAbiertas);
