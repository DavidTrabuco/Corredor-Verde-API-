using System.Net.Http.Json;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.API
{
    // O polling que a maquete faz a cada 250 ms: uma resposta só com semáforos, viaturas e ocorrências.
    public class SimulacaoApiTests
    {
        [Fact(DisplayName = "RNF08 · O polling do estado traz o tempo, os semáforos, as viaturas e as ocorrências numa resposta só")]
        [Trait("Requisito", "RNF08")]
        [Trait("Requisito", "UC01")]
        public async Task Estado_DeveTrazerTudoNumaResposta_QuandoAMaquetePergunta()
        {
            // Arrange: com uma emergência andando e o relógio em 3 s
            const double tempoDecorridoSeg = 3;
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            await ApiFactory.RegistrarEmergencia(clienteHttp, TipoViatura.Ambulancia, "C15", 1);
            api.Avancar(tempoDecorridoSeg);

            // Act
            var estado = await ApiFactory.LerEstado(clienteHttp);

            // Assert: um semáforo por cruzamento, todas as viaturas e a ocorrência registrada
            Assert.Equal(tempoDecorridoSeg, estado.TempoSeg, precision: 1);
            Assert.Equal(api.Cidade.Cruzamentos.Count, estado.Semaforos.Count);
            Assert.Equal(api.Cidade.Viaturas.Count, estado.Viaturas.Count);
            Assert.Single(estado.Ocorrencias);
        }

        [Fact(DisplayName = "RNF08 · O estado mostra a pausa e a velocidade escolhidas nos botões da maquete")]
        [Trait("Requisito", "RNF08")]
        public async Task Estado_DeveMostrarAPausaEAVelocidade_DepoisDosBotoes()
        {
            // Arrange: a maquete pausou e escolheu 2×
            const int velocidadeEscolhida = 2;
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            await clienteHttp.PostAsJsonAsync(RotasDaApi.ControleDaSimulacao, new { pausado = true, velocidade = velocidadeEscolhida });

            // Act
            var estado = await ApiFactory.LerEstado(clienteHttp);

            // Assert
            Assert.True(estado.Pausado);
            Assert.Equal(velocidadeEscolhida, estado.Velocidade);
        }
    }
}
