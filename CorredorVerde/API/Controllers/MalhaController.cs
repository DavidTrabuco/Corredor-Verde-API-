using CorredorVerde.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CorredorVerde.API.Controllers
{
    [ApiController]
    [Route("api/v1/malha")]
    public class MalhaController(ISimulacaoService simulacao) : ControllerBase
    {
        private readonly ISimulacaoService _simulacao = simulacao;

        // Cruzamentos, hospitais e bases. A maquete chama uma vez, ao abrir.
        [HttpGet]
        public IActionResult Obter()
        {
            return Ok(_simulacao.Malha());
        }
    }
}
