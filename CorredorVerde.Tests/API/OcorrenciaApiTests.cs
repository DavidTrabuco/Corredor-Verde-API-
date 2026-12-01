using System.Net;
using System.Net.Http.Json;
using CorredorVerde.Application.DTO.Response;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;
using Microsoft.AspNetCore.Mvc;

namespace CorredorVerde.Tests.API
{
    public class OcorrenciaApiTests
    {
        [Fact(DisplayName = "UC03 · Registrar uma emergência devolve 201 com a viatura escolhida e o hospital")]
        [Trait("Requisito", "UC03")]
        [Trait("Requisito", "RN04")]
        public async Task Registrar_DeveDevolver201_QuandoOsDadosSaoValidos()
        {
            // Arrange
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();

            // Act
            var respostaHttp = await clienteHttp.PostAsJsonAsync(RotasDaApi.Ocorrencias,
                new { tipo = nameof(TipoViatura.Ambulancia), cruzamento = "C15", criticidade = 1 });

            // Assert: 201 com a primeira ocorrência da simulação, despachada para a AMB-01, a caminho, com hospital
            Assert.Equal(HttpStatusCode.Created, respostaHttp.StatusCode);
            var ocorrencia = await ApiFactory.Ler<OcorrenciaResponse>(respostaHttp);
            Assert.Equal("OC-001", ocorrencia?.Id);
            Assert.Equal(IdsDasViaturas.AmbulanciaPatrulha, ocorrencia?.ViaturaId);
            Assert.Equal("C15", ocorrencia?.Cruzamento);
            Assert.Equal(StatusOcorrencia.ACaminho, ocorrencia?.Status);
            Assert.Equal(LugaresDeTeste.NomeDoHospitalSul, ocorrencia?.Hospital);
        }

        [Fact(DisplayName = "RNF04 · Cruzamento que não existe vira 400 e nenhuma ocorrência é criada")]
        [Trait("Requisito", "RNF04")]
        public async Task Registrar_DeveDevolver400_QuandoOCruzamentoNaoExiste()
        {
            // Arrange
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();

            // Act
            var respostaHttp = await clienteHttp.PostAsJsonAsync(RotasDaApi.Ocorrencias,
                new { tipo = nameof(TipoViatura.Ambulancia), cruzamento = LugaresDeTeste.CruzamentoForaDaMalha, criticidade = 1 });

            // Assert
            Assert.Equal(HttpStatusCode.BadRequest, respostaHttp.StatusCode);
            var detalhesDoErro = await ApiFactory.Ler<ProblemDetails>(respostaHttp);
            Assert.Contains($"Cruzamento {LugaresDeTeste.CruzamentoForaDaMalha} não existe", detalhesDoErro?.Detail);
            Assert.Empty(api.Cidade.Ocorrencias);
        }

        [Fact(DisplayName = "UC03 · Sem viatura livre do tipo pedido, a API devolve 409")]
        [Trait("Requisito", "UC03")]
        [Trait("Requisito", "RNF04")]
        public async Task Registrar_DeveDevolver409_QuandoNaoHaViaturaLivre()
        {
            // Arrange: as duas ambulâncias já estão em emergência
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            await ApiFactory.RegistrarEmergencia(clienteHttp, TipoViatura.Ambulancia, "C15", 1);
            await ApiFactory.RegistrarEmergencia(clienteHttp, TipoViatura.Ambulancia, "C8", 1);

            // Act: terceiro pedido de ambulância
            var respostaHttp = await clienteHttp.PostAsJsonAsync(RotasDaApi.Ocorrencias,
                new { tipo = nameof(TipoViatura.Ambulancia), cruzamento = "C5", criticidade = 1 });

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, respostaHttp.StatusCode);
            var detalhesDoErro = await ApiFactory.Ler<ProblemDetails>(respostaHttp);
            Assert.Equal("Conflito", detalhesDoErro?.Title);
            Assert.Contains($"{IdsDasViaturas.AmbulanciaPatrulha} e {IdsDasViaturas.AmbulanciaReserva} estão ocupadas", detalhesDoErro?.Detail);
        }
    }
}
