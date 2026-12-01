using System.Net;
using CorredorVerde.Application.DTO.Response;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.API
{
    public class CruzamentoApiTests
    {
        [Fact(DisplayName = "RN13 · Em falha, o pode-atravessar diz à maquete que passe com cautela e por quanto tempo parar na faixa")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF12")]
        public async Task PodeAtravessar_DeveDevolverACautelaEOTempoDeParada_QuandoOSemaforoEstaEmFalha()
        {
            // Arrange: o semáforo de C7 está em falha
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            api.Cidade.Cruzamentos["C7"].Semaforo.EmFalha = true;

            // Act
            var respostaHttp = await clienteHttp.GetAsync(RotasDaApi.PodeAtravessar("C7") + "?eixo=NS");

            // Assert: o tempo de parada é o CautelaSeg do appsettings
            Assert.Equal(HttpStatusCode.OK, respostaHttp.StatusCode);
            var resposta = await ApiFactory.Ler<PodeAtravessarResponse>(respostaHttp);
            Assert.True(resposta?.Cautela);
            Assert.Equal(api.Cidade.Config.CautelaSeg, resposta?.CautelaSeg);
        }
    }
}
