using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // RNF12: a malha e as viaturas vêm do appsettings. O que não cabe na malha é descartado,
    // mas o descarte aparece no log de eventos em vez de acontecer em silêncio.
    public class ReinicioComConfiguracaoDescartadaTests
    {
        [Fact(DisplayName = "RNF12 · Hospital configurado num cruzamento que não existe é descartado com aviso no log")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_DeveAvisarNoLog_QuandoOHospitalEstaNumCruzamentoInexistente()
        {
            // Arrange: o primeiro hospital aponta para C99, que não existe numa malha de 20 cruzamentos
            var cenario = CidadeFactory.Criar(opcoes => opcoes.Hospitais[0].Cruzamento = "C99");

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert: sobrou só o outro hospital, e o descarte foi avisado uma vez
            Assert.Single(cenario.Cidade.Hospitais);
            Assert.Equal(1, cenario.QuantosLogsCom("RNF12"));
        }

        [Fact(DisplayName = "RNF12 · Viatura cujo tipo não tem base válida começa em C1, com um aviso por viatura")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_DeveAvisarNoLog_QuandoOTipoDaViaturaNaoTemBaseValida()
        {
            // Arrange: a base dos bombeiros aponta para C99; BOM-01 e BOM-02 ficam sem base
            var cenario = CidadeFactory.Criar(opcoes =>
            {
                foreach (var baseConfigurada in opcoes.Bases)
                {
                    if (baseConfigurada.Tipo == TipoViatura.Bombeiros)
                        baseConfigurada.Cruzamento = "C99";
                }
            });

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert: as duas começam em C1 e cada uma foi avisada
            Assert.Equal("C1", cenario.PegarViatura(IdsDasViaturas.BombeirosPatrulha).Cruzamento);
            Assert.Equal("C1", cenario.PegarViatura(IdsDasViaturas.BombeirosReserva).Cruzamento);
            Assert.Equal(2, cenario.QuantosLogsCom("RNF12"));
        }

        [Fact(DisplayName = "RNF12 · Com a configuração toda válida, o reinício não avisa nada")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_NaoDeveAvisar_QuandoAConfiguracaoEstaValida()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert
            Assert.Equal(0, cenario.QuantosLogsCom("RNF12"));
        }
    }
}
