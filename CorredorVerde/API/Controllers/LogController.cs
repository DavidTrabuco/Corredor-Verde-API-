using CorredorVerde.Domain;
using CorredorVerde.Application.DTO.Response;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CorredorVerde.API.Controllers
{
    [ApiController]
    [Route("api/v1/log")]
    public class LogController(ILogEventosService logService) : ControllerBase
    {
        private readonly ILogEventosService _logService = logService;

        // UC10, RN14: com "desde", só os eventos depois desse número; sem ele, os 300 mais recentes
        [HttpGet]
        public IActionResult Listar([FromQuery] int? desde)
        {
            return Ok(_logService.Listar(desde).Select(EventoLogResponse.De));
        }

        // RNF05: o log não pode ser editado nem apagado; qualquer evento é recusado, e a resposta diz qual foi pedido
        [HttpPut("{seq}")]
        [HttpDelete("{seq}")]
        public IActionResult Alterar(string seq)
        {
            _logService.Registrar([Tags.API, Tags.RNF05],
                $"{Request.Method} {Request.Path} → 405: o log de eventos não pode ser alterado.",
                TipoEvento.Api);

            Response.Headers.Allow = HttpMethods.Get;
            return Problem(
                statusCode: StatusCodes.Status405MethodNotAllowed,
                title: "Método não permitido",
                detail: $"O log de eventos é somente leitura: o evento {seq} não pode ser alterado.");
        }
    }
}
