using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // O tempo anda com Temporizador.Avancar, o mesmo método que o relógio da API chama a cada 100 ms.
    public class TemporizadorServiceTests
    {
        // A coluna do meio inteira em falha separa C11 de C15
        private static readonly string[] ColunaDoMeio = ["C3", "C8", "C13", "C18"];

        // O tempo conta a partir do começo do verde do Norte-Sul em C1
        [Theory(DisplayName = "UC02 · O relógio também atualiza os semáforos: depois de 8 s de verde vem o amarelo")]
        [InlineData(TemposDeTeste.VerdeSeg - TemposDeTeste.PassoSeg, Luz.Verde)]
        [InlineData(TemposDeTeste.VerdeSeg + TemposDeTeste.PassoSeg, Luz.Amarelo)]
        [Trait("Requisito", "UC02")]
        [Trait("Requisito", "RN02")]
        public void Avancar_DeveAtualizarOsSemaforos_QuandoOVerdeAcaba(double segundos, Luz luzEsperada)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C1", Eixo.NS);

            // Act
            cenario.Temporizador.Avancar(segundos);

            // Assert
            Assert.Equal(luzEsperada, cenario.LuzDe("C1", Eixo.NS));
        }

        [Fact(DisplayName = "UC02 · Um salto grande de tempo não pula nenhuma troca de fase do semáforo")]
        [Trait("Requisito", "UC02")]
        [Trait("Requisito", "RN01")]
        public void Avancar_NaoDevePularFases_QuandoOTempoDaUmSaltoGrande()
        {
            // Arrange: o semáforo de C1 começa agora com verde para Norte-Sul
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C1", Eixo.NS);

            // Act: um ciclo inteiro de uma vez (8 s de verde + 2 s de amarelo)
            cenario.Temporizador.Avancar(TemposDeTeste.CicloSeg);

            // Assert: a fase trocou certinho, e agora o verde é do Leste-Oeste
            Assert.Equal(Luz.Verde, cenario.LuzDe("C1", Eixo.LO));
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C1", Eixo.NS));
        }

        [Fact(DisplayName = "RN09 · Antes de passarem os 4 s, o relógio mantém a viatura em atendimento")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "UC05")]
        public void Avancar_DeveManterOAtendimento_AntesDosQuatroSegundos()
        {
            // Arrange: BOM-01 chegou ao local e começou o atendimento
            var cenario = CidadeFactory.Criar();
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C15", ate: "C15", criticidade: 2);
            cenario.Frota.ChegouAoDestino(bombeiros);

            // Act
            cenario.Temporizador.Avancar(TemposDeTeste.AtendimentoSeg - TemposDeTeste.FolgaSeg);

            // Assert
            Assert.Equal(ModoViatura.Atendimento, bombeiros.Modo);
        }

        [Fact(DisplayName = "RN09 · Passados os 4 s de atendimento, o relógio encerra o atendimento")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "UC05")]
        public void Avancar_DeveEncerrarOAtendimento_QuandoPassamOsQuatroSegundos()
        {
            // Arrange: BOM-01 chegou ao local e começou o atendimento
            var cenario = CidadeFactory.Criar();
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C15", ate: "C15", criticidade: 2);
            var ocorrencia = bombeiros.OcorrenciaAtual();
            cenario.Frota.ChegouAoDestino(bombeiros);

            // Act
            cenario.Temporizador.Avancar(TemposDeTeste.AtendimentoSeg + TemposDeTeste.FolgaSeg);

            // Assert: os bombeiros encerram no local e voltam a patrulhar
            Assert.Equal(StatusOcorrencia.Encerrada, ocorrencia.Status);
            Assert.Equal(ModoViatura.Patrulha, bombeiros.Modo);
        }

        [Fact(DisplayName = "RN13 · Antes de 1 s sem caminho, a viatura ainda espera")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void Avancar_DeveEsperar_AntesDeUmSegundoSemCaminho()
        {
            // Arrange: com a coluna do meio em falha, AMB-01 fica sem rota
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: metade da espera
            cenario.Temporizador.Avancar(Viatura.EsperaParaNovaTentativaSeg / 2);

            // Assert
            Assert.True(ambulancia.SemRota);
        }

        [Fact(DisplayName = "RN13 · Sem desvio, depois de 1 s a viatura tenta de novo e passa com cautela pela falha")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void Avancar_DeveTentarARotaDeNovo_DepoisDeUmSegundoSemCaminho()
        {
            // Arrange: com a coluna do meio em falha, AMB-01 fica sem rota
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: a espera e mais um passo do relógio
            cenario.Temporizador.Avancar(Viatura.EsperaParaNovaTentativaSeg + TemposDeTeste.PassoSeg);

            // Assert: tentou de novo e passou por C13 em falha
            Assert.False(ambulancia.SemRota);
            Assert.Equal(["C12", "C13", "C14", "C15"], ambulancia.Rota.Cruzamentos());
        }
    }
}
