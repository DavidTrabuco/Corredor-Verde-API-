using System.Diagnostics;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    public class MalhaServiceTests
    {
        [Theory(DisplayName = "RNF04 · Cruzamento em branco é recusado com uma mensagem que pede o cruzamento, sem espaço sobrando")]
        [InlineData("")]
        [InlineData("   ")]
        [Trait("Requisito", "RNF04")]
        public void ObterCruzamento_DeveRecusar_QuandoOIdEstaEmBranco(string idEmBranco)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Malha.ObterCruzamento(idEmBranco));

            // Assert: a mensagem pede o cruzamento (antes saía "Cruzamento  não existe", com dois espaços)
            Assert.Contains("Informe o cruzamento", erro.Message);
            Assert.DoesNotContain("  ", erro.Message);
        }
        [Fact(DisplayName = "RN05 · De qualquer cruzamento para qualquer outro, a rota tem o menor número de quarteirões")]
        [Trait("Requisito", "RN05")]
        public void MenorCaminho_DeveTerOMenorNumeroDeQuarteiroes_ParaTodosOsPares()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act + Assert: testa os 20 × 20 = 400 pares de cruzamentos
            foreach (var origem in cenario.IdsDosCruzamentos())
            {
                foreach (var destino in cenario.IdsDosCruzamentos())
                {
                    var caminho = cenario.Malha.MenorCaminho(origem, destino);

                    Assert.NotNull(caminho);
                    Assert.Equal(cenario.QuarteiroesEntre(origem, destino), caminho.Count);
                }
            }
        }

        [Fact(DisplayName = "RN05 · Com C12 em falha, a rota de C11 a C13 dá a volta por cima")]
        [Trait("Requisito", "RN05")]
        [Trait("Requisito", "RN13")]
        public void MenorCaminho_DeveDesviar_QuandoCruzamentoEstaEmFalha()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C12");

            // Act
            var caminho = cenario.CaminhoComoTexto("C11", "C13");

            // Assert: sem falha seria "C12 → C13"
            Assert.Equal("C6 → C7 → C8 → C13", caminho);
        }

        [Fact(DisplayName = "RN13 · Se todos os vizinhos do destino estão em falha, não existe caminho")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void MenorCaminho_DeveRetornarNulo_QuandoDestinoEstaCercadoPorFalhas()
        {
            // Arrange: C15 só tem três vizinhos, C10, C14 e C20
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C10", "C14", "C20");

            // Act
            var caminho = cenario.Malha.MenorCaminho("C11", "C15");

            // Assert: null = "não tem caminho"
            Assert.Null(caminho);
        }

        [Fact(DisplayName = "RN05 · O destino pode estar em falha; só os cruzamentos do meio do caminho são evitados")]
        [Trait("Requisito", "RN05")]
        public void MenorCaminho_DeveAceitarDestinoEmFalha_QuandoEleEOProprioDestino()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C13");

            // Act
            var caminho = cenario.CaminhoComoTexto("C11", "C13");

            // Assert
            Assert.Equal("C12 → C13", caminho);
        }

        [Fact(DisplayName = "RNF07 · Calcular a rota mais longa da malha (C1 até C20) leva no máximo 50 ms")]
        [Trait("Requisito", "RNF07")]
        public void MenorCaminho_DeveLevarAteCinquentaMs_NaMalhaDeVinteCruzamentos()
        {
            // Arrange: a primeira chamada só "aquece" o código, que o .NET compila na primeira vez
            var cenario = CidadeFactory.Criar();
            cenario.Malha.MenorCaminho("C1", "C20");
            var cronometro = new Stopwatch();

            // Act
            cronometro.Start();
            cenario.Malha.MenorCaminho("C1", "C20");
            cronometro.Stop();

            // Assert
            Assert.True(cronometro.ElapsedMilliseconds <= 50);
        }

        [Fact(DisplayName = "RN04 · A ambulância leva o paciente ao hospital mais perto do local")]
        [Trait("Requisito", "RN04")]
        public void HospitalMaisProximo_DeveEscolherOHospitalComMenorCaminho()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: C14 fica a 2 quarteirões do Hospital Sul; C2 fica a 1 do Hospital Norte
            var hospitalDeC14 = cenario.Malha.HospitalMaisProximo("C14");
            var hospitalDeC2 = cenario.Malha.HospitalMaisProximo("C2");

            // Assert
            Assert.Equal("Hospital Sul", hospitalDeC14?.Nome);
            Assert.Equal("Hospital Norte", hospitalDeC2?.Nome);
        }

        [Fact(DisplayName = "RN06 · Cada passo da rota diz por qual eixo a viatura chega (é esse eixo que ganha o verde)")]
        [Trait("Requisito", "RN06")]
        public void MontarRota_DeveInformarOEixoDeChegadaEmCadaCruzamento()
        {
            // Arrange: de C11 a C8 o caminho é C6 → C7 → C8
            var cenario = CidadeFactory.Criar();
            var caminho = cenario.Malha.MenorCaminho("C11", "C8");
            Assert.NotNull(caminho);

            // Act
            var rota = cenario.Malha.MontarRota("C11", caminho);

            // Assert: sobe para C6 (Norte-Sul) e depois anda para o Leste até C8 (Leste-Oeste)
            Assert.Equal(Eixo.NS, rota[0].Eixo);
            Assert.Equal(Eixo.LO, rota[1].Eixo);
            Assert.Equal(Eixo.LO, rota[2].Eixo);
        }
    }
}
