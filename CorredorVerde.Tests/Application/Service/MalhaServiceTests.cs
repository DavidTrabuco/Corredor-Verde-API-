using System.Diagnostics;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    public class MalhaServiceTests
    {
        // RNF07: tempo máximo para calcular uma rota na malha de 20 cruzamentos
        private const long LimiteDaRotaMs = 50;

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

            // Act + Assert: a mesma propriedade conferida nos 20 × 20 = 400 pares de cruzamentos
            foreach (var origem in cenario.IdsDosCruzamentos())
            {
                foreach (var destino in cenario.IdsDosCruzamentos())
                    Assert.Equal(cenario.QuarteiroesEntre(origem, destino), cenario.Malha.MenorCaminho(origem, destino)?.Count);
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
            var caminho = cenario.Malha.MenorCaminho("C11", "C13");

            // Assert: sem falha seria C12 e C13
            Assert.Equal(["C6", "C7", "C8", "C13"], caminho);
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

            // Assert: null quer dizer "não tem caminho"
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
            var caminho = cenario.Malha.MenorCaminho("C11", "C13");

            // Assert
            Assert.Equal(["C12", "C13"], caminho);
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
            Assert.InRange(cronometro.ElapsedMilliseconds, 0, LimiteDaRotaMs);
        }

        // C14 fica a 2 quarteirões do Hospital Sul; C2 fica a 1 do Hospital Norte
        [Theory(DisplayName = "RN04 · A ambulância leva o paciente ao hospital mais perto do local")]
        [InlineData("C14", LugaresDeTeste.NomeDoHospitalSul)]
        [InlineData("C2", LugaresDeTeste.NomeDoHospitalNorte)]
        [Trait("Requisito", "RN04")]
        public void HospitalMaisProximo_DeveEscolherOHospitalComMenorCaminho(string local, string hospitalEsperado)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var hospital = cenario.Malha.HospitalMaisProximo(local);

            // Assert
            Assert.Equal(hospitalEsperado, hospital?.Nome);
        }

        [Fact(DisplayName = "RN13 · Sem hospital alcançável desviando das falhas, vale o mais perto passando por elas")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RN04")]
        public void HospitalMaisProximo_DeveAceitarPassarPelasFalhas_QuandoNaoHaOutroJeito()
        {
            // Arrange: os três vizinhos de C15 em falha; passando por eles, o Hospital Sul fica a 3 quarteirões e o Norte a 4
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C10", "C14", "C20");

            // Act
            var hospital = cenario.Malha.HospitalMaisProximo("C15");

            // Assert
            Assert.Equal(LugaresDeTeste.NomeDoHospitalSul, hospital?.Nome);
        }

        [Fact(DisplayName = "RN06 · Cada passo da rota diz por qual eixo a viatura chega (é esse eixo que ganha o verde)")]
        [Trait("Requisito", "RN06")]
        public void MontarRota_DeveInformarOEixoDeChegadaEmCadaCruzamento()
        {
            // Arrange: de C11, sobe para C6 e depois anda para o Leste até C8
            var cenario = CidadeFactory.Criar();

            // Act
            var rota = cenario.Malha.MontarRota("C11", ["C6", "C7", "C8"]);

            // Assert: chega a C6 pelo Norte-Sul e a C7 e C8 pelo Leste-Oeste
            Assert.Equal([Eixo.NS, Eixo.LO, Eixo.LO], rota.Eixos());
        }
    }
}
