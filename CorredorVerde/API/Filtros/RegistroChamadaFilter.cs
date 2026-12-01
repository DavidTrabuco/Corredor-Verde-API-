using CorredorVerde.API.Controllers;
using CorredorVerde.Domain;
using System.Text.Json;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace CorredorVerde.API.Filtros
{
    // Toda chamada POST que deu certo vai para o log de eventos como tipo "Api"
    // (a maquete mostra essas linhas só quando o usuário liga "mostrar chamadas da API").
    public class RegistroChamadaFilter(ILogEventosService log) : IAsyncActionFilter
    {
        private readonly ILogEventosService _log = log;

        public async Task OnActionExecutionAsync(ActionExecutingContext contexto, ActionExecutionDelegate proximo)
        {
            var executado = await proximo();

            var request = contexto.HttpContext.Request;
            // Erros já vão para o log pelo GlobalExceptionHandler
            if (!HttpMethods.IsPost(request.Method) || executado.Exception is not null)
                return;

            var status = (executado.Result as IStatusCodeActionResult)?.StatusCode ?? contexto.HttpContext.Response.StatusCode;
            var corpo = contexto.ActionArguments.Values.FirstOrDefault(a => a is not null && a is not string);
            var json = corpo is null ? "" : " " + JsonSerializer.Serialize(corpo, corpo.GetType(), JsonSerializerOptions.Web);
            var caminho = request.Path.Value ?? string.Empty;

            _log.Registrar(TagsDe(contexto.ActionDescriptor), $"POST {caminho}{json} → {status}", TipoEvento.Api);
        }

        // O caso de uso sai do controller que atendeu (e não do texto da URL, que pode mudar sem o compilador avisar)
        private static string[] TagsDe(ActionDescriptor acao)
        {
            var controller = (acao as ControllerActionDescriptor)?.ControllerTypeInfo.AsType();
            if (controller == typeof(ViaturaController))
                return [Tags.API, Tags.UC01];
            if (controller == typeof(OcorrenciaController))
                return [Tags.API, Tags.UC03];
            if (controller == typeof(CruzamentoController))
                return [Tags.API, Tags.UC09];
            return [Tags.API];
        }
    }
}
