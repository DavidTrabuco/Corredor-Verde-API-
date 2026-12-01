using CorredorVerde.Domain;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // A volta à base (RN15) começa quando a viatura de reserva termina o serviço. Daí em diante,
    // cada saída e chegada que a maquete avisa pelo ViaturaService segue para o RetornoService.
    // Sem falha, a volta de C11 até o Quartel (C20) passa por C12, C13, C14, C15 e C20.
    public class RetornoServiceTests
    {
        // A coluna do meio inteira em falha separa C11 do Quartel
        private static readonly string[] ColunaDoMeio = ["C3", "C8", "C13", "C18"];

        [Fact(DisplayName = "RN15 · A viatura de reserva volta para a base sem corredor verde")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC05")]
        public void TerminarServico_DeveVoltarParaABaseSemCorredor_QuandoAViaturaEDeReserva()
        {
            // Arrange: BOM-02 (reserva) está atendendo em C15, vizinho do Quartel
            var cenario = CidadeFactory.Criar();
            var reserva = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosReserva, de: "C15", ate: "C15", criticidade: 2);

            // Act: terminam os 4 s de atendimento
            cenario.Frota.FimDoAtendimento(reserva);

            // Assert: sem ocorrência, volta pelo caminho mais curto e não reserva nenhum cruzamento
            Assert.Equal(ModoViatura.Retorno, reserva.Modo);
            Assert.Null(reserva.Ocorrencia);
            Assert.Equal(LugaresDeTeste.QuartelDosBombeiros, reserva.Destino);
            Assert.Equal([LugaresDeTeste.QuartelDosBombeiros], reserva.Rota.Cruzamentos());
            Assert.True(cenario.NenhumCruzamentoReservado());
            cenario.ConferirNoLog(Tags.RN15, IdsDasViaturas.BombeirosReserva, $"volta para o {LugaresDeTeste.NomeDoQuartel}", "sem corredor verde");
        }

        [Fact(DisplayName = "RN15 · Ao chegar na base, a viatura de reserva fica de reserva, parada e sem rota")]
        [Trait("Requisito", "RN15")]
        public void Chegada_DeveFicarDeReserva_QuandoAViaturaChegaNaBase()
        {
            // Arrange: BOM-02 está voltando de C15 para o Quartel
            var cenario = CidadeFactory.Criar();
            var reserva = cenario.ColocarReservaVoltandoParaABase("C15");

            // Act
            cenario.Frota.Chegada(IdsDasViaturas.BombeirosReserva, LugaresDeTeste.QuartelDosBombeiros);

            // Assert
            Assert.Equal(ModoViatura.Reserva, reserva.Modo);
            Assert.Null(reserva.Destino);
            Assert.Empty(reserva.Rota);
            cenario.ConferirNoLog(Tags.RN15, IdsDasViaturas.BombeirosReserva, $"chegou ao {LugaresDeTeste.NomeDoQuartel}", "ficou de reserva");
        }

        [Fact(DisplayName = "RN15 · Quem termina o serviço na própria base fica de reserva na hora")]
        [Trait("Requisito", "RN15")]
        public void TerminarServico_DeveFicarDeReservaNaHora_QuandoOAtendimentoFoiNaPropriaBase()
        {
            // Arrange: a ocorrência do BOM-02 foi no próprio Quartel
            var cenario = CidadeFactory.Criar();
            var reserva = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosReserva,
                de: LugaresDeTeste.QuartelDosBombeiros, ate: LugaresDeTeste.QuartelDosBombeiros, criticidade: 2);

            // Act
            cenario.Frota.FimDoAtendimento(reserva);

            // Assert: não tem caminho a fazer
            Assert.Equal(ModoViatura.Reserva, reserva.Modo);
            Assert.Empty(reserva.Rota);
        }

        [Fact(DisplayName = "RN15 · Seguindo a rota de volta, cada cruzamento alcançado sai da rota")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC01")]
        public void Chegada_DeveTirarOCruzamentoDaRota_QuandoAViaturaSegueAVolta()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            var reserva = cenario.ColocarReservaVoltandoParaABase("C11");

            // Act: chega ao primeiro cruzamento da volta
            cenario.Frota.Chegada(IdsDasViaturas.BombeirosReserva, "C12");

            // Assert
            Assert.Equal(["C13", "C14", "C15", LugaresDeTeste.QuartelDosBombeiros], reserva.Rota.Cruzamentos());
        }

        [Fact(DisplayName = "RN15 · Quem volta para a base e pega outra rua tem o caminho de volta refeito")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC07")]
        public void Saida_DeveRefazerOCaminhoDeVolta_QuandoAViaturaPegaOutraRua()
        {
            // Arrange: BOM-02 está voltando de C15 para o Quartel
            var cenario = CidadeFactory.Criar();
            var reserva = cenario.ColocarReservaVoltandoParaABase("C15");

            // Act: em vez de ir para o Quartel, a viatura sai para C14
            cenario.Frota.Saida(IdsDasViaturas.BombeirosReserva, de: "C15", para: "C14");

            // Assert: continua voltando, a rota nova começa em C14 e nenhum cruzamento foi reservado
            Assert.Equal(ModoViatura.Retorno, reserva.Modo);
            Assert.Equal(["C14", "C15", LugaresDeTeste.QuartelDosBombeiros], reserva.Rota.Cruzamentos());
            Assert.True(cenario.NenhumCruzamentoReservado());
        }

        [Fact(DisplayName = "RN15 · Quem volta para a base e chega a um cruzamento fora da rota tem o caminho refeito a partir dali")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC07")]
        public void Chegada_DeveRefazerOCaminhoDeVolta_QuandoAViaturaChegaForaDaRota()
        {
            // Arrange: BOM-02 está voltando de C11; a rota pede C12 primeiro
            var cenario = CidadeFactory.Criar();
            var reserva = cenario.ColocarReservaVoltandoParaABase("C11");

            // Act: a viatura aparece em C6, ao norte de C11, que não está na rota
            cenario.Frota.Chegada(IdsDasViaturas.BombeirosReserva, "C6");

            // Assert: a volta é refeita a partir de C6, pelo menor caminho até o Quartel
            Assert.Equal(cenario.Malha.MenorCaminho("C6", LugaresDeTeste.QuartelDosBombeiros), reserva.Rota.Cruzamentos());
        }

        [Fact(DisplayName = "RN13 · Sem caminho de volta, a reserva fica sem rota e marca a nova tentativa para daqui a 1 s")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void TerminarServico_DeveFicarSemRota_QuandoAsFalhasBloqueiamAVolta()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var reserva = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosReserva, de: "C11", ate: "C11", criticidade: 2);

            // Act
            cenario.Frota.FimDoAtendimento(reserva);

            // Assert
            Assert.True(reserva.SemRota);
            Assert.Empty(reserva.Rota);
            Assert.Equal(Viatura.EsperaParaNovaTentativaSeg, reserva.ProximaTentativaSeg);
        }

        [Fact(DisplayName = "RN13 · Antes de 1 s, quem voltava sem caminho ainda não tenta de novo")]
        [Trait("Requisito", "RN13")]
        public void Avancar_NaoDeveTentarAVoltaDeNovo_AntesDaHoraMarcada()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var reserva = cenario.ColocarReservaVoltandoParaABase("C11");

            // Act: metade da espera
            cenario.Temporizador.Avancar(Viatura.EsperaParaNovaTentativaSeg / 2);

            // Assert
            Assert.True(reserva.SemRota);
        }

        [Fact(DisplayName = "RN13 · Na nova tentativa, a volta passa com cautela pelos semáforos em falha")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void Avancar_DevePassarPelaFalha_QuandoAVoltaAindaNaoTemDesvio()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var reserva = cenario.ColocarReservaVoltandoParaABase("C11");

            // Act: passa a espera e mais um passo do relógio
            cenario.Temporizador.Avancar(Viatura.EsperaParaNovaTentativaSeg + TemposDeTeste.PassoSeg);

            // Assert: o caminho de volta atravessa a coluna em falha por C13
            Assert.False(reserva.SemRota);
            Assert.Equal(["C12", "C13", "C14", "C15", LugaresDeTeste.QuartelDosBombeiros], reserva.Rota.Cruzamentos());
        }

        [Fact(DisplayName = "RN13 · Se a falha que fecha a coluna está no caminho de volta, a rota antiga é apagada")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC09")]
        public void Definir_DeveApagarARotaDeVolta_QuandoAFalhaBloqueiaOUnicoCaminho()
        {
            // Arrange: a volta passa por C13; os outros cruzamentos da coluna já estão em falha
            var cenario = CidadeFactory.Criar();
            var reserva = cenario.ColocarReservaVoltandoParaABase("C11");
            cenario.ColocarEmFalha("C3", "C8", "C18");

            // Act: C13 também falha
            cenario.Falhas.Definir("C13", ativa: true);

            // Assert: sem caminho, a rota que passava por C13 some
            Assert.True(reserva.SemRota);
            Assert.Empty(reserva.Rota);
        }

        [Fact(DisplayName = "UC09 · Ao desligar a falha, quem voltava sem caminho tenta de novo na hora")]
        [Trait("Requisito", "UC09")]
        [Trait("Requisito", "RN13")]
        public void Definir_DeveRefazerAVolta_QuandoAFalhaQueBloqueavaEDesligada()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var reserva = cenario.ColocarReservaVoltandoParaABase("C11");

            // Act
            cenario.Falhas.Definir("C13", ativa: false);

            // Assert
            Assert.False(reserva.SemRota);
            Assert.Equal(["C12", "C13", "C14", "C15", LugaresDeTeste.QuartelDosBombeiros], reserva.Rota.Cruzamentos());
        }

        [Fact(DisplayName = "RN13 · Quem voltava sem caminho e entra numa rua tenta a volta de novo a partir dela")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC07")]
        public void Saida_DeveTentarAVoltaDeNovo_QuandoAViaturaEstavaSemCaminho()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var reserva = cenario.ColocarReservaVoltandoParaABase("C11");

            // Act: a viatura sai de C11 para C12
            cenario.Frota.Saida(IdsDasViaturas.BombeirosReserva, de: "C11", para: "C12");

            // Assert: já é a nova tentativa, então passa com cautela pela falha
            Assert.False(reserva.SemRota);
            Assert.Equal(["C12", "C13", "C14", "C15", LugaresDeTeste.QuartelDosBombeiros], reserva.Rota.Cruzamentos());
        }

        [Fact(DisplayName = "RN15 · Sem base cadastrada no cruzamento, o aviso da volta cita o próprio cruzamento")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "RNF12")]
        public void TerminarServico_DeveCitarOCruzamento_QuandoABaseNaoEstaCadastrada()
        {
            // Arrange: sem base dos bombeiros na configuração, BOM-02 começa e "mora" no primeiro cruzamento
            var cenario = CidadeFactory.Criar(opcoes => opcoes.Bases.RemoveAll(b => b.Tipo == TipoViatura.Bombeiros));
            var reserva = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosReserva, de: "C15", ate: "C15", criticidade: 2);

            // Act
            cenario.Frota.FimDoAtendimento(reserva);

            // Assert
            cenario.ConferirNoLog(Tags.RN15, IdsDasViaturas.BombeirosReserva, $"volta para a base {LugaresDeTeste.PrimeiroCruzamento}");
        }
    }
}
