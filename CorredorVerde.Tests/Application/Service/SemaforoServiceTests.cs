using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    public class SemaforoServiceTests
    {
        [Fact(DisplayName = "RN01 · Norte-Sul e Leste-Oeste nunca ficam verdes juntos, nem em 1 hora de simulação")]
        [Trait("Requisito", "RN01")]
        [Trait("Requisito", "RNF01")]
        public void Avancar_NuncaDeixaDuasDirecoesVerdes_DuranteUmaHoraDeSimulacao()
        {
            // Arrange: em C7, duas viaturas pedem corredor em direções diferentes
            var cenario = CidadeFactory.Criar();
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.NS, criticidade: 2, ordem: 1);
            cenario.Reservar("C7", IdsDasViaturas.BombeirosPatrulha, Eixo.LO, criticidade: 1, ordem: 2);
            var vezesComDoisVerdes = 0;

            // Act: 36.000 passos de 0,1 s = 1 hora
            for (var i = 0; i < (int)(TemposDeTeste.UmaHoraSeg / TemposDeTeste.PassoSeg); i++)
            {
                cenario.Avancar(TemposDeTeste.PassoSeg);
                vezesComDoisVerdes += cenario.ContarCruzamentosComDoisVerdes();
            }

            // Assert
            Assert.Equal(0, vezesComDoisVerdes);
        }

        [Fact(DisplayName = "RN02 · Mesmo quando o corredor pede a troca, o verde passa 2 s no amarelo antes do vermelho")]
        [Trait("Requisito", "RN02")]
        public void Avancar_PassaPorAmareloDeDoisSegundos_AntesDoVermelho()
        {
            // Arrange: C7 com verde para Norte-Sul
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);

            // Act: chega uma ambulância pelo Leste-Oeste
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);
            cenario.Semaforo.Atualizar(cenario.PegarCruzamento("C7"));

            // Assert: na hora, o Norte-Sul vai para amarelo (não pula direto para vermelho)
            Assert.Equal(Luz.Amarelo, cenario.LuzDe("C7", Eixo.NS));

            // Assert: com 1,9 s ainda é amarelo
            cenario.Avancar(TemposDeTeste.AmareloSeg - TemposDeTeste.PassoSeg);
            Assert.Equal(Luz.Amarelo, cenario.LuzDe("C7", Eixo.NS));

            // Assert: com 2 s o Norte-Sul fecha e o Leste-Oeste abre
            cenario.Avancar(TemposDeTeste.PassoSeg);
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C7", Eixo.NS));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C7", Eixo.LO));
        }

        [Fact(DisplayName = "RN03 · Sem emergência, o semáforo fica 8 s verde e 2 s amarelo em cada direção")]
        [Trait("Requisito", "RN03")]
        [Trait("Requisito", "UC02")]
        public void Avancar_AlternaOitoSegundosDeVerdeEDoisDeAmarelo_QuandoNaoHaCorredor()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C1", Eixo.NS);

            // Act + Assert: 7,9 s → Norte-Sul ainda verde
            cenario.Avancar(TemposDeTeste.VerdeSeg - TemposDeTeste.PassoSeg);
            Assert.Equal(Luz.Verde, cenario.LuzDe("C1", Eixo.NS));

            // Act + Assert: 8 s → Norte-Sul amarelo
            cenario.Avancar(TemposDeTeste.PassoSeg);
            Assert.Equal(Luz.Amarelo, cenario.LuzDe("C1", Eixo.NS));

            // Act + Assert: 10 s → a vez do Leste-Oeste
            cenario.Avancar(TemposDeTeste.AmareloSeg);
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C1", Eixo.NS));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C1", Eixo.LO));

            // Act + Assert: 18 s → Leste-Oeste amarelo
            cenario.Avancar(TemposDeTeste.VerdeSeg);
            Assert.Equal(Luz.Amarelo, cenario.LuzDe("C1", Eixo.LO));
        }

        [Fact(DisplayName = "RN07 · Só pode atravessar no verde; vermelho e amarelo seguram a viatura na faixa")]
        [Trait("Requisito", "RN07")]
        public void PodeAtravessar_DeveNegar_QuandoVermelhoOuAmarelo()
        {
            // Arrange: C7 verde para Norte-Sul (logo, vermelho para Leste-Oeste)
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);

            // Act
            var noVerde = cenario.Semaforo.PodeAtravessar("C7", Eixo.NS, IdsDasViaturas.AmbulanciaPatrulha);
            var noVermelho = cenario.Semaforo.PodeAtravessar("C7", Eixo.LO, IdsDasViaturas.AmbulanciaPatrulha);
            cenario.PegarCruzamento("C7").Semaforo.EmAmarelo = true;
            var noAmarelo = cenario.Semaforo.PodeAtravessar("C7", Eixo.NS, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert
            Assert.True(noVerde.Pode);
            Assert.False(noVermelho.Pode);
            Assert.False(noAmarelo.Pode);
        }

        [Fact(DisplayName = "RN13 · Semáforo em falha fica piscante, e a viatura passa com cautela")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RN07")]
        public void PodeAtravessar_DevePermitirComCautela_QuandoSemaforoEstaEmFalha()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C7");

            // Act
            var resposta = cenario.Semaforo.PodeAtravessar("C7", Eixo.NS, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert
            Assert.True(resposta.Pode);
            Assert.True(resposta.Cautela);
            Assert.Equal(Luz.Piscante, resposta.Luz);
        }

        [Fact(DisplayName = "RNF12 · Os tempos do semáforo vêm da configuração, sem mudar o código")]
        [Trait("Requisito", "RNF12")]
        public void Avancar_DeveUsarOsTemposDoAppsettings_QuandoConfiguracaoMuda()
        {
            // Arrange: 5 s de verde e 1 s de amarelo, em vez de 8 e 2
            var cenario = CidadeFactory.Criar(opcoes =>
            {
                opcoes.VerdeSeg = 5;
                opcoes.AmareloSeg = 1;
            });
            cenario.SemaforoComeca("C1", Eixo.NS);

            // Act + Assert: com 5 s já é amarelo
            cenario.Avancar(5.0);
            Assert.Equal(Luz.Amarelo, cenario.LuzDe("C1", Eixo.NS));

            // Act + Assert: 1 s depois, a vez do Leste-Oeste
            cenario.Avancar(1.0);
            Assert.Equal(Luz.Verde, cenario.LuzDe("C1", Eixo.LO));
        }

        [Fact(DisplayName = "RN12 · No conflito vence a criticidade mais grave (1); no empate, quem foi registrado primeiro")]
        [Trait("Requisito", "RN12")]
        public void Vencedor_DevePriorizarMaiorCriticidade_EDepoisOMaisAntigo()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            var c13 = cenario.PegarCruzamento("C13");

            // Act + Assert: sem reserva, ninguém vence
            Assert.Null(cenario.Semaforo.Vencedor(c13));

            // Act + Assert: criticidade 1 vence a 2, mesmo registrada depois
            cenario.Reservar("C13", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 2, ordem: 1);
            cenario.Reservar("C13", IdsDasViaturas.BombeirosPatrulha, Eixo.NS, criticidade: 1, ordem: 2);
            Assert.Equal(IdsDasViaturas.BombeirosPatrulha, cenario.Semaforo.Vencedor(c13)?.ViaturaId);

            // Act + Assert: com as duas em criticidade 2, vence a ordem 1
            c13.Reservas.Clear();
            cenario.Reservar("C13", IdsDasViaturas.BombeirosPatrulha, Eixo.NS, criticidade: 2, ordem: 2);
            cenario.Reservar("C13", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 2, ordem: 1);
            Assert.Equal(IdsDasViaturas.AmbulanciaPatrulha, cenario.Semaforo.Vencedor(c13)?.ViaturaId);
        }

        [Fact(DisplayName = "RN06 · Com corredor, o verde vai para a direção da viatura e fica parado ali")]
        [Trait("Requisito", "RN06")]
        public void Atualizar_DeveAbrirOVerdeParaADirecaoDoCorredor_ESegurarAteLiberar()
        {
            // Arrange: C7 verde para Norte-Sul; a ambulância vem pelo Leste-Oeste
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);

            // Act + Assert: depois dos 2 s de amarelo, o verde é do Leste-Oeste
            cenario.Avancar(TemposDeTeste.AmareloSeg + TemposDeTeste.PassoSeg);
            Assert.Equal(Luz.Verde, cenario.LuzDe("C7", Eixo.LO));

            // Act + Assert: 30 s depois continua verde (no normal trocaria em 8 s)
            cenario.Avancar(TemposDeTeste.EsperaLongaSeg);
            Assert.Equal(Luz.Verde, cenario.LuzDe("C7", Eixo.LO));
        }

        [Fact(DisplayName = "RN08 · Quando a reserva sai, o cruzamento volta a alternar no ciclo normal")]
        [Trait("Requisito", "RN08")]
        public void Liberar_DeveTirarAReserva_EVoltarAoCicloNormal()
        {
            // Arrange: C7 em corredor para o Leste-Oeste
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);
            cenario.Avancar(TemposDeTeste.AmareloSeg + TemposDeTeste.PassoSeg);

            // Act
            var liberou = cenario.Semaforo.Liberar(cenario.PegarCruzamento("C7"), IdsDasViaturas.AmbulanciaPatrulha);
            cenario.Avancar(TemposDeTeste.CicloSeg + 2 * TemposDeTeste.PassoSeg);

            // Assert: sem reserva, depois de 10 s (8 verde + 2 amarelo) a vez volta ao Norte-Sul
            Assert.True(liberou);
            Assert.Equal("nenhuma", cenario.ReservasComoTexto("C7"));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C7", Eixo.NS));
        }
    }
}
