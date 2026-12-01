using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CorredorVerde.Application.DTO.Response;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Interfaces;
using CorredorVerde.Infrastructure.Simulacao;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace CorredorVerde.Tests.TestSupport
{
    // Sobe a API inteira (Program.cs, controllers, filtros e tratamento de erros) na memória.
    // O relógio automático é tirado: o tempo só anda quando o teste manda (Avancar), e assim o resultado nunca varia.
    public class ApiFactory : WebApplicationFactory<Program>
    {
        // Os enums saem como texto ("Verde", "Emergencia"), igual à API
        public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(RetirarORelogio);
        }

        // A cidade de verdade, para montar o cenário ou conferir o resultado por dentro
        public Cidade Cidade => Services.GetRequiredService<Cidade>();

        // Faz o tempo andar, do mesmo jeito que o relógio da API faria
        public void Avancar(double segundos) => Services.GetRequiredService<ITemporizadorService>().Avancar(segundos);

        // Lê o corpo da resposta já como objeto
        public static Task<T?> Ler<T>(HttpResponseMessage resposta) => resposta.Content.ReadFromJsonAsync<T>(Json);

        // Os atalhos abaixo conferem o status antes de devolver, para a preparação do teste nunca falhar em silêncio

        // Registra uma emergência pela API, como a maquete (precisa dar 201)
        public static async Task<OcorrenciaResponse> RegistrarEmergencia(HttpClient clienteHttp, TipoViatura tipo, string cruzamento, int criticidade)
        {
            var respostaHttp = await clienteHttp.PostAsJsonAsync(RotasDaApi.Ocorrencias, new { tipo = tipo.ToString(), cruzamento, criticidade });
            Assert.Equal(HttpStatusCode.Created, respostaHttp.StatusCode);
            return await Ler<OcorrenciaResponse>(respostaHttp) ?? throw new InvalidOperationException("O registro voltou sem corpo.");
        }

        // Lê o estado como a maquete (precisa dar 200)
        public static async Task<EstadoResponse> LerEstado(HttpClient clienteHttp)
        {
            var respostaHttp = await clienteHttp.GetAsync(RotasDaApi.Estado);
            Assert.Equal(HttpStatusCode.OK, respostaHttp.StatusCode);
            return await Ler<EstadoResponse>(respostaHttp) ?? throw new InvalidOperationException("O estado voltou sem corpo.");
        }

        // Procura a viatura pelo id (e não pela posição na lista, que pode mudar)
        public static ViaturaResponse ViaturaDe(EstadoResponse estado, string idDaViatura) =>
            estado.Viaturas.Find(v => v.Id == idDaViatura) ?? throw new InvalidOperationException($"{idDaViatura} não está no estado.");

        private static void RetirarORelogio(IServiceCollection servicos)
        {
            foreach (var registro in servicos.Where(s => s.ImplementationType == typeof(RelogioSimulacaoWorker)).ToList())
                servicos.Remove(registro);
        }
    }
}
