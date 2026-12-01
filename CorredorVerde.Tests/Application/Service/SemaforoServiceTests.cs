using CorredorVerde.Domain;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    public class SemaforoServiceTests
    {
        // Tempos diferentes dos do appsettings, para o teste da RNF12
        private const double VerdeConfigurado = 5;
        private const double AmareloConfigurado = 1;

        [Fact(DisplayName = "RN01 · Norte-Sul e Leste-Oeste nunca ficam verdes juntos, nem em 1 hora de simulação")]
        [Trait("Requisito", "RN01")]
        [Trait("Requisito", "RNF01")]
        public void Avancar_NuncaDeixaDuasDirecoesVerdes_DuranteUmaHoraDeSimulacao()
        {
            // Arrange: em C7, duas viaturas pedem corredor em direções diferentes
            var cenario = CidadeFactory.Criar();
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.NS, criticidade: 2, ordem: 1);
            cenario.Reservar("C7", IdsDasViaturas.BombeirosPatrulha, Eixo.LO, criticidade: 1, ordem: 2);
            var passosEmUmaHora = (int)(TemposDeTeste.UmaHoraSeg / TemposDeTeste.PassoSeg);
            var vezesComDoisVerdes = 0;

            // Act: 1 hora, um passo do relógio por vez, contando a cada passo os cruzamentos com dois verdes
            for (var passo = 0; passo < passosEmUmaHora; passo++)
            {
                cenario.Avancar(TemposDeTeste.PassoSeg);
                vezesComDoisVerdes += cenario.ContarCruzamentosComDoisVerdes();
            }

            // Assert
            Assert.Equal(0, vezesComDoisVerdes);
        }

        // C7 está verde para o Norte-Sul quando a ambulância pede o Leste-Oeste; o tempo conta a partir do pedido
        [Theory(DisplayName = "RN02 · Mesmo quando o corredor pede a troca, o verde passa 2 s no amarelo antes do vermelho")]
        [InlineData(0, Luz.Amarelo, Luz.Vermelho)]
        [InlineData(TemposDeTeste.AmareloSeg - TemposDeTeste.PassoSeg, Luz.Amarelo, Luz.Vermelho)]
        [InlineData(TemposDeTeste.AmareloSeg, Luz.Vermelho, Luz.Verde)]
        [Trait("Requisito", "RN02")]
        public void Avancar_PassaPorAmareloDeDoisSegundos_AntesDoVermelho(double segundosDepoisDoPedido, Luz norteSul, Luz lesteOeste)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);
            cenario.Semaforo.Atualizar(cenario.PegarCruzamento("C7"));

            // Act
            cenario.Avancar(segundosDepoisDoPedido);

            // Assert
            Assert.Equal(norteSul, cenario.LuzDe("C7", Eixo.NS));
            Assert.Equal(lesteOeste, cenario.LuzDe("C7", Eixo.LO));
        }

        // O tempo conta a partir do começo do verde do Norte-Sul em C1
        [Theory(DisplayName = "RN03 · Sem emergência, o semáforo fica 8 s verde e 2 s amarelo em cada direção")]
        [InlineData(TemposDeTeste.VerdeSeg - TemposDeTeste.PassoSeg, Eixo.NS, Luz.Verde)]
        [InlineData(TemposDeTeste.VerdeSeg, Eixo.NS, Luz.Amarelo)]
        [InlineData(TemposDeTeste.CicloSeg, Eixo.NS, Luz.Vermelho)]
        [InlineData(TemposDeTeste.CicloSeg, Eixo.LO, Luz.Verde)]
        [InlineData(TemposDeTeste.CicloSeg + TemposDeTeste.VerdeSeg, Eixo.LO, Luz.Amarelo)]
        [Trait("Requisito", "RN03")]
        [Trait("Requisito", "UC02")]
        public void Avancar_AlternaOitoSegundosDeVerdeEDoisDeAmarelo_QuandoNaoHaCorredor(double segundos, Eixo eixo, Luz luzEsperada)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C1", Eixo.NS);

            // Act
            cenario.Avancar(segundos);

            // Assert
            Assert.Equal(luzEsperada, cenario.LuzDe("C1", eixo));
        }

        // C7 está verde para o Norte-Sul, então o Leste-Oeste está no vermelho
        [Theory(DisplayName = "RN07 · Só pode atravessar no verde; vermelho e amarelo seguram a viatura na faixa")]
        [InlineData(Eixo.NS, false, true)]
        [InlineData(Eixo.LO, false, false)]
        [InlineData(Eixo.NS, true, false)]
        [Trait("Requisito", "RN07")]
        public void PodeAtravessar_SoDeveDeixarPassar_QuandoAViaturaEstaNoVerde(Eixo eixo, bool emAmarelo, bool podeEsperado)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.PegarCruzamento("C7").Semaforo.EmAmarelo = emAmarelo;

            // Act
            var resposta = cenario.Semaforo.PodeAtravessar("C7", eixo, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert
            Assert.Equal(podeEsperado, resposta.Pode);
        }

        [Fact(DisplayName = "RN07 · A viatura em emergência parada no vermelho vai para o log uma vez só por cruzamento")]
        [Trait("Requisito", "RN07")]
        [Trait("Requisito", "UC01")]
        public void PodeAtravessar_DeveAvisarAEsperaUmaVezSo_QuandoAViaturaEmEmergenciaPerguntaDeNovo()
        {
            // Arrange: AMB-01 em emergência, já parada no vermelho de C7 (verde para o Norte-Sul)
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C6", ate: "C15", criticidade: 1);
            cenario.Semaforo.PodeAtravessar("C7", Eixo.LO, IdsDasViaturas.AmbulanciaPatrulha);

            // Act: a maquete pergunta de novo, ainda no vermelho
            cenario.Semaforo.PodeAtravessar("C7", Eixo.LO, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert: um aviso só
            Assert.Equal(1, cenario.QuantosLogsCom(Tags.RN07));
            cenario.ConferirNoLog(Tags.RN07, $"{IdsDasViaturas.AmbulanciaPatrulha} parou na faixa de C7", "vermelho para Leste-Oeste");
        }

        [Fact(DisplayName = "RN07 · Viatura fora de emergência parada no vermelho não vai para o log")]
        [Trait("Requisito", "RN07")]
        public void PodeAtravessar_NaoDeveAvisarAEspera_QuandoAViaturaEstaEmPatrulha()
        {
            // Arrange: AMB-01 em patrulha; C7 com verde para o Norte-Sul
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);

            // Act
            cenario.Semaforo.PodeAtravessar("C7", Eixo.LO, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert
            Assert.Equal(0, cenario.QuantosLogsCom(Tags.RN07));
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

        [Fact(DisplayName = "RN13 · No semáforo em falha, a resposta diz quanto tempo esperar na faixa, como pede a configuração")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF12")]
        public void PodeAtravessar_DeveInformarOTempoDeCautelaDaConfiguracao_QuandoSemaforoEstaEmFalha()
        {
            // Arrange: 3 s de cautela, em vez de 1
            const double cautelaConfigurada = 3;
            var cenario = CidadeFactory.Criar(opcoes => opcoes.CautelaSeg = cautelaConfigurada);
            cenario.ColocarEmFalha("C7");

            // Act
            var resposta = cenario.Semaforo.PodeAtravessar("C7", Eixo.NS, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert
            Assert.Equal(cautelaConfigurada, resposta.CautelaSeg);
        }

        // O tempo conta a partir do começo do verde do Norte-Sul em C1
        [Theory(DisplayName = "RNF12 · Os tempos do semáforo vêm da configuração, sem mudar o código")]
        [InlineData(VerdeConfigurado, Eixo.NS, Luz.Amarelo)]
        [InlineData(VerdeConfigurado + AmareloConfigurado, Eixo.LO, Luz.Verde)]
        [Trait("Requisito", "RNF12")]
        public void Avancar_DeveUsarOsTemposDaConfiguracao_QuandoElesMudam(double segundos, Eixo eixo, Luz luzEsperada)
        {
            // Arrange: 5 s de verde e 1 s de amarelo, em vez de 8 e 2
            var cenario = CidadeFactory.Criar(opcoes =>
            {
                opcoes.VerdeSeg = VerdeConfigurado;
                opcoes.AmareloSeg = AmareloConfigurado;
            });
            cenario.SemaforoComeca("C1", Eixo.NS);

            // Act
            cenario.Avancar(segundos);

            // Assert
            Assert.Equal(luzEsperada, cenario.LuzDe("C1", eixo));
        }

        [Fact(DisplayName = "RN12 · Sem reserva no cruzamento, ninguém tem prioridade")]
        [Trait("Requisito", "RN12")]
        public void Vencedor_DeveSerNinguem_QuandoNaoHaReserva()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var vencedor = cenario.Semaforo.Vencedor(cenario.PegarCruzamento("C13"));

            // Assert
            Assert.Null(vencedor);
        }

        [Fact(DisplayName = "RN12 · No conflito vence a criticidade mais grave (1), mesmo registrada depois")]
        [Trait("Requisito", "RN12")]
        public void Vencedor_DevePriorizarACriticidadeMaisGrave()
        {
            // Arrange: a ambulância (criticidade 2) foi registrada antes dos bombeiros (criticidade 1)
            var cenario = CidadeFactory.Criar();
            cenario.Reservar("C13", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 2, ordem: 1);
            cenario.Reservar("C13", IdsDasViaturas.BombeirosPatrulha, Eixo.NS, criticidade: 1, ordem: 2);

            // Act
            var vencedor = cenario.Semaforo.Vencedor(cenario.PegarCruzamento("C13"));

            // Assert
            Assert.Equal(IdsDasViaturas.BombeirosPatrulha, vencedor?.ViaturaId);
        }

        [Fact(DisplayName = "RN12 · Com a mesma criticidade, vence a ocorrência registrada primeiro")]
        [Trait("Requisito", "RN12")]
        public void Vencedor_DevePriorizarORegistradoPrimeiro_QuandoACriticidadeEmpata()
        {
            // Arrange: as duas com criticidade 2; a ambulância tem a ordem 1, mas foi reservada por último
            var cenario = CidadeFactory.Criar();
            cenario.Reservar("C13", IdsDasViaturas.BombeirosPatrulha, Eixo.NS, criticidade: 2, ordem: 2);
            cenario.Reservar("C13", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 2, ordem: 1);

            // Act
            var vencedor = cenario.Semaforo.Vencedor(cenario.PegarCruzamento("C13"));

            // Assert
            Assert.Equal(IdsDasViaturas.AmbulanciaPatrulha, vencedor?.ViaturaId);
        }

        // C7 está verde para o Norte-Sul quando a ambulância reserva o Leste-Oeste
        [Theory(DisplayName = "RN06 · Com corredor, o verde vai para a direção da viatura e fica parado ali")]
        [InlineData(TemposDeTeste.AmareloSeg + TemposDeTeste.PassoSeg)]
        [InlineData(TemposDeTeste.AmareloSeg + TemposDeTeste.PassoSeg + TemposDeTeste.EsperaLongaSeg)]
        [Trait("Requisito", "RN06")]
        public void Atualizar_DeveDarOVerdeAoCorredorESegurar_EnquantoHaReserva(double segundos)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);

            // Act: depois dos 2 s de amarelo, e também muito depois disso (no ciclo normal trocaria em 8 s)
            cenario.Avancar(segundos);

            // Assert
            Assert.Equal(Luz.Verde, cenario.LuzDe("C7", Eixo.LO));
        }

        [Fact(DisplayName = "RN08 · Liberar tira a reserva da viatura do cruzamento")]
        [Trait("Requisito", "RN08")]
        public void Liberar_DeveTirarAReservaDaViatura()
        {
            // Arrange: C7 em corredor para o Leste-Oeste
            var cenario = CidadeFactory.Criar();
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);

            // Act
            var liberou = cenario.Semaforo.Liberar(cenario.PegarCruzamento("C7"), IdsDasViaturas.AmbulanciaPatrulha);

            // Assert
            Assert.True(liberou);
            Assert.Empty(cenario.ReservasDe("C7"));
        }

        [Fact(DisplayName = "RN08 · Liberar uma viatura que não reservou o cruzamento não muda nada")]
        [Trait("Requisito", "RN08")]
        public void Liberar_NaoDeveMudarNada_QuandoAViaturaNaoReservouOCruzamento()
        {
            // Arrange: só a ambulância reservou C7
            var cenario = CidadeFactory.Criar();
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);

            // Act
            var liberou = cenario.Semaforo.Liberar(cenario.PegarCruzamento("C7"), IdsDasViaturas.BombeirosPatrulha);

            // Assert
            Assert.False(liberou);
            Assert.Equal([(IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO)], cenario.ReservasDe("C7"));
        }

        [Fact(DisplayName = "RN08 · Sem reserva, o cruzamento volta a alternar no ciclo normal")]
        [Trait("Requisito", "RN08")]
        [Trait("Requisito", "RN03")]
        public void Avancar_DeveVoltarAoCicloNormal_DepoisQueAReservaSai()
        {
            // Arrange: C7 deu o verde ao corredor do Leste-Oeste, e a ambulância já passou (reserva liberada)
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);
            cenario.Avancar(TemposDeTeste.AmareloSeg + TemposDeTeste.PassoSeg);
            cenario.Semaforo.Liberar(cenario.PegarCruzamento("C7"), IdsDasViaturas.AmbulanciaPatrulha);

            // Act: um ciclo inteiro (8 s de verde + 2 s de amarelo), com dois passos de folga
            cenario.Avancar(TemposDeTeste.CicloSeg + 2 * TemposDeTeste.PassoSeg);

            // Assert: a vez voltou ao Norte-Sul
            Assert.Equal(Luz.Verde, cenario.LuzDe("C7", Eixo.NS));
        }

        [Fact(DisplayName = "RN08 · Quando a reserva sai, o ciclo recomeça do zero: quem estava verde ainda tem os 8 s inteiros")]
        [Trait("Requisito", "RN08")]
        [Trait("Requisito", "RN03")]
        public void Liberar_DeveRecomecarOCicloDoZero_DepoisDeUmCorredorLongo()
        {
            // Arrange: o corredor segurou o verde do Leste-Oeste por muito mais que 8 s, e a reserva acabou de sair
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.Reservar("C7", IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO, criticidade: 1, ordem: 1);
            cenario.Avancar(TemposDeTeste.AmareloSeg + TemposDeTeste.PassoSeg + TemposDeTeste.EsperaLongaSeg);
            cenario.Semaforo.Liberar(cenario.PegarCruzamento("C7"), IdsDasViaturas.AmbulanciaPatrulha);

            // Act: quase 8 s depois da liberação
            cenario.Avancar(TemposDeTeste.VerdeSeg - 2 * TemposDeTeste.PassoSeg);

            // Assert: o verde do Leste-Oeste não trocou de repente só porque já estava aceso havia muito tempo
            Assert.Equal(Luz.Verde, cenario.LuzDe("C7", Eixo.LO));
        }
    }
}
