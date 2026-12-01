using System.Text;
using System.Text.Json;
using CorredorVerde.Domain;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.API
{
    // A maquete pode mostrar as chamadas da API no log; cada uma leva o caso de uso que acionou
    public class RegistroDeChamadasApiTests
    {
        public static TheoryData<string, string, string[]> ChamadasEAsTags => new()
        {
            { RotasDaApi.Saida(IdsDasViaturas.AmbulanciaPatrulha), Json(new { de = LugaresDeTeste.BaseDoSamu, para = "C12" }), [Tags.API, Tags.UC01] },
            { RotasDaApi.Chegada(IdsDasViaturas.AmbulanciaPatrulha), Json(new { cruzamento = "C12" }), [Tags.API, Tags.UC01] },
            { RotasDaApi.Ocorrencias, Json(new { tipo = nameof(TipoViatura.Ambulancia), cruzamento = "C15", criticidade = 1 }), [Tags.API, Tags.UC03] },
            { RotasDaApi.Falha("C7"), Json(new { ativa = true }), [Tags.API, Tags.UC09] },
            { RotasDaApi.ControleDaSimulacao, Json(new { pausado = true }), [Tags.API] }
        };

        [Theory(DisplayName = "RN14 · Cada POST que dá certo vai para o log como chamada da API, com o caso de uso que ele aciona")]
        [MemberData(nameof(ChamadasEAsTags))]
        [Trait("Requisito", "RN14")]
        public async Task Post_DeveIrParaOLogComAsTagsDoCasoDeUso(string rota, string corpoJson, string[] tagsEsperadas)
        {
            // Arrange
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();

            // Act
            await clienteHttp.PostAsync(rota, new StringContent(corpoJson, Encoding.UTF8, "application/json"));

            // Assert: uma chamada no log, com as tags do caso de uso
            var chamada = Assert.Single(api.Cidade.Log, evento => evento.Tipo == TipoEvento.Api);
            Assert.Equal(tagsEsperadas, chamada.Tags);
        }

        private static string Json(object corpo) => JsonSerializer.Serialize(corpo);
    }
}
