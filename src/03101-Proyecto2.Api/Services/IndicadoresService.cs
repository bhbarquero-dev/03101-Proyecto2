using _03101_Proyecto2.Api.Data;
using _03101_Proyecto2.Api.Entities;
using _03101_Proyecto2.Contracts.Indicadores;
using Microsoft.EntityFrameworkCore;

namespace _03101_Proyecto2.Api.Services;

/// <summary>
/// Indicadores del dashboard (HU-06). Cada indicador es una consulta de conteo que EF Core traduce a SQL
/// con GROUP BY o COUNT; ninguna entidad se carga en memoria. Los filtros y agrupaciones usan las columnas
/// de los índices compuestos (IdProyecto, IdEstado) e (IdAsignado, IdEstado) de la tabla Tareas.
/// </summary>
public sealed class IndicadoresService(GestionProyectosContext db)
{
    private static readonly int[] EstadosAbiertos = [Estado.Ids.Pendiente, Estado.Ids.EnProgreso];

    public async Task<IndicadoresResponse> ObtenerAsync(int idUsuario, bool esAdministrador, CancellationToken ct)
    {
        // Mismo alcance que el listado de proyectos: todo para el Administrador, lo suyo para el Usuario.
        var proyectos = db.Proyectos.AsNoTracking().Visibles(idUsuario, esAdministrador);
        var tareas = db.Tareas.AsNoTracking().Where(t => proyectos.Any(p => p.Id == t.IdProyecto));

        var proyectosActivos = await proyectos.CountAsync(p => p.IdEstado == Estado.Ids.Activo, ct);

        var conteos = await tareas
            .GroupBy(t => t.IdEstado)
            .Select(g => new { IdEstado = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(c => c.IdEstado, c => c.Cantidad, ct);

        // Se parte del catálogo para que un estado sin tareas aparezca con 0 y no desaparezca del dashboard.
        var tareasPorEstado = await db.Estados.AsNoTracking()
            .Where(e => e.EntidadAplicacion == Estado.Entidades.Tarea)
            .OrderBy(e => e.Id)
            .Select(e => new { e.Id, e.Nombre })
            .ToListAsync(ct);

        var misTareas = await db.Tareas.AsNoTracking()
            .Where(t => t.IdAsignado == idUsuario)
            .GroupBy(t => EstadosAbiertos.Contains(t.IdEstado))
            .Select(g => new { Abierta = g.Key, Cantidad = g.Count() })
            .ToListAsync(ct);

        var avance = await proyectos
            .Where(p => p.IdEstado == Estado.Ids.Activo)
            .OrderBy(p => p.FechaFinEstimada)
            .ThenBy(p => p.Nombre)
            .Select(p => new AvanceProyecto(
                p.Id,
                p.Nombre,
                p.FechaFinEstimada,
                p.Tareas.Count(),
                p.Tareas.Count(t => t.IdEstado == Estado.Ids.Completada)))
            .ToListAsync(ct);

        // Carga de trabajo: tareas no completadas ni canceladas, agrupadas por asignado (sección 7.5 del documento).
        List<CargaUsuario>? carga = null;
        if (esAdministrador)
        {
            carga = await db.Usuarios.AsNoTracking()
                .Where(u => u.Activo)
                .Select(u => new
                {
                    u.Id,
                    u.Nombre,
                    Abiertas = u.TareasAsignadas.Count(t => EstadosAbiertos.Contains(t.IdEstado))
                })
                .OrderByDescending(c => c.Abiertas)
                .ThenBy(c => c.Nombre)
                .Select(c => new CargaUsuario(c.Id, c.Nombre, c.Abiertas))
                .ToListAsync(ct);
        }

        return new IndicadoresResponse(
            proyectosActivos,
            tareasPorEstado.Select(e => new ConteoPorEstado(e.Id, e.Nombre, conteos.GetValueOrDefault(e.Id))).ToList(),
            misTareas.Sum(m => m.Cantidad),
            misTareas.Where(m => m.Abierta).Sum(m => m.Cantidad),
            avance,
            carga);
    }
}
