using System.Diagnostics;
using _03101_Proyecto2.Web.Models;
using _03101_Proyecto2.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace _03101_Proyecto2.Web.Controllers;

public sealed class HomeController(IndicadoresApiClient indicadoresApi) : Controller
{
    /// <summary>
    /// Dashboard (HU-06). Los indicadores se piden a la API en cada carga y la respuesta no se guarda
    /// en caché, de modo que al refrescar la página siempre muestran los datos actuales (CA-06.2).
    /// </summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await indicadoresApi.ObtenerAsync(ct));

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
