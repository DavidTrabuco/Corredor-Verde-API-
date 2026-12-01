using System.Net;
using CorredorVerde.Domain;
using CorredorVerde.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace CorredorVerde.Tests.API
{
    public class LogApiTests
    {
        public static TheoryData<string> MetodosQueMexemNoLog => [HttpMethod.Put.Method, HttpMethod.Delete.Method];

        [Theory(DisplayName = "RNF05 · O log é somente leitura: PUT e DELETE devolvem 405")]
        [MemberData(nameof(MetodosQueMexemNoLog))]
        [Trait("Requisito", "RNF05")]
        public async Task Alterar_DeveDevolver405_QuandoTentaMexerNoLog(string metodoHttp)
        {
            // Arrange
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            const int seq = 1;
            var caminho = RotasDaApi.EventoDoLog(seq);

            // Act
            var respostaHttp = await clienteHttp.SendAsync(new HttpRequestMessage(new HttpMethod(metodoHttp), caminho));

            // Assert: 405, só GET permitido, e a tentativa fica registrada no log
            Assert.Equal(HttpStatusCode.MethodNotAllowed, respostaHttp.StatusCode);
            Assert.Equal([HttpMethod.Get.Method], respostaHttp.Content.Headers.Allow);
            var detalhesDoErro = await ApiFactory.Ler<ProblemDetails>(respostaHttp);
            Assert.Contains($"somente leitura: o evento {seq} não pode ser alterado", detalhesDoErro?.Detail);
            var tentativa = api.Cidade.Log[^1];
            Assert.Contains(Tags.RNF05, tentativa.Tags);
            Assert.Contains($"{metodoHttp} {caminho} → 405", tentativa.Mensagem);
        }
    }
}
