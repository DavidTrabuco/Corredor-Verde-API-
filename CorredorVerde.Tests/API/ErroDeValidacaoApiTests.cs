using System.Net;
using System.Text;
using System.Text.Json;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace CorredorVerde.Tests.API
{
    // RNF04: quando o próprio framework recusa o pedido (parâmetro faltando, valor de outro tipo, JSON quebrado, corpo vazio),
    // o 400 sai com ProblemDetails e o "detail" em português, nunca com o texto em inglês do framework.
    public class ErroDeValidacaoApiTests
    {
        // Pedaços típicos das mensagens em inglês do framework; nenhum pode aparecer no "detail"
        private static readonly string[] TrechosEmIngles =
            ["A value for", "was not provided", "is not valid", "is invalid", "invalid start", "The ", "field is required", "could not be converted", "non-empty"];

        public static TheoryData<string, string, string?> PedidosQueOFrameworkRecusa => new()
        {
            // Falta o eixo
            { HttpMethod.Get.Method, RotasDaApi.PodeAtravessar("C7"), null },
            // Eixo que não existe
            { HttpMethod.Get.Method, RotasDaApi.PodeAtravessar("C7") + "?eixo=DIAGONAL", null },
            // JSON cortado no meio
            { HttpMethod.Post.Method, RotasDaApi.Saida(IdsDasViaturas.AmbulanciaPatrulha), "{ \"de\": " },
            // Criticidade que não é número
            { HttpMethod.Post.Method, RotasDaApi.Ocorrencias,
                JsonSerializer.Serialize(new { tipo = nameof(TipoViatura.Ambulancia), cruzamento = "C15", criticidade = "alta" }) },
            // Corpo vazio
            { HttpMethod.Post.Method, RotasDaApi.Ocorrencias, "" },
            // Faltam os dois cruzamentos da saída
            { HttpMethod.Post.Method, RotasDaApi.Saida(IdsDasViaturas.AmbulanciaPatrulha), "{}" }
        };

        [Theory(DisplayName = "RNF04 · Pedido recusado pelo framework vira 400 com o detalhe em português")]
        [MemberData(nameof(PedidosQueOFrameworkRecusa))]
        [Trait("Requisito", "RNF04")]
        public async Task Requisicao_DeveDevolver400EmPortugues_QuandoOFrameworkRecusaOPedido(string metodo, string caminho, string? corpoJson)
        {
            // Arrange
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            var requisicaoHttp = new HttpRequestMessage(new HttpMethod(metodo), caminho);
            if (corpoJson is not null)
                requisicaoHttp.Content = new StringContent(corpoJson, Encoding.UTF8, "application/json");

            // Act
            var respostaHttp = await clienteHttp.SendAsync(requisicaoHttp);

            // Assert: 400 com ProblemDetails e nenhum trecho em inglês no detalhe
            Assert.Equal(HttpStatusCode.BadRequest, respostaHttp.StatusCode);
            var detalhe = (await ApiFactory.Ler<ProblemDetails>(respostaHttp))?.Detail;
            Assert.False(string.IsNullOrWhiteSpace(detalhe));
            Assert.DoesNotContain(TrechosEmIngles, trecho => detalhe.Contains(trecho));
        }
    }
}
