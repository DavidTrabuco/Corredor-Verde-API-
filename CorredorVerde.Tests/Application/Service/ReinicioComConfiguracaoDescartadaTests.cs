using CorredorVerde.Domain;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Options;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // RNF12: a malha e as viaturas vêm do appsettings. O que não cabe na malha é descartado,
    // mas o descarte aparece no log de eventos em vez de acontecer em silêncio.
    public class ReinicioComConfiguracaoDescartadaTests
    {
        [Fact(DisplayName = "RNF12 · Hospital configurado num cruzamento que não existe é descartado com aviso no log")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_DeveDescartarComAviso_QuandoOHospitalEstaNumCruzamentoInexistente()
        {
            // Arrange: o Hospital Norte aponta para um cruzamento que não existe
            var cenario = CidadeFactory.Criar(opcoes => opcoes.Hospitais[0].Cruzamento = LugaresDeTeste.CruzamentoForaDaMalha);

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert: sobrou só o Hospital Sul, e o descarte foi avisado
            var hospital = Assert.Single(cenario.Cidade.Hospitais);
            Assert.Equal(LugaresDeTeste.NomeDoHospitalSul, hospital.Nome);
            cenario.ConferirNoLog(Tags.RNF12, LugaresDeTeste.NomeDoHospitalNorte, LugaresDeTeste.CruzamentoForaDaMalha);
        }

        [Fact(DisplayName = "RNF12 · Base configurada num cruzamento que não existe é descartada com aviso no log")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_DeveDescartarComAviso_QuandoABaseEstaNumCruzamentoInexistente()
        {
            // Arrange
            var cenario = CidadeFactory.Criar(opcoes => BaseDosBombeirosEm(opcoes, LugaresDeTeste.CruzamentoForaDaMalha));

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert: a base não entra na malha (a maquete não desenha uma base fora do mapa) e o descarte foi avisado
            Assert.DoesNotContain(cenario.Cidade.Bases, b => b.Tipo == TipoViatura.Bombeiros);
            cenario.ConferirNoLog(Tags.RNF12, LugaresDeTeste.NomeDoQuartel, LugaresDeTeste.CruzamentoForaDaMalha);
        }

        [Fact(DisplayName = "RNF12 · Viatura cujo tipo não tem base válida começa no primeiro cruzamento, com um aviso por viatura")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_DeveAvisarNoLog_QuandoOTipoDaViaturaNaoTemBaseValida()
        {
            // Arrange: sem base válida para os bombeiros, BOM-01 e BOM-02 ficam sem base
            var cenario = CidadeFactory.Criar(opcoes => BaseDosBombeirosEm(opcoes, LugaresDeTeste.CruzamentoForaDaMalha));

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert: as duas começam no primeiro cruzamento e cada uma foi avisada
            Assert.Equal(LugaresDeTeste.PrimeiroCruzamento, cenario.PegarViatura(IdsDasViaturas.BombeirosPatrulha).Cruzamento);
            Assert.Equal(LugaresDeTeste.PrimeiroCruzamento, cenario.PegarViatura(IdsDasViaturas.BombeirosReserva).Cruzamento);
            cenario.ConferirNoLog(Tags.RNF12, IdsDasViaturas.BombeirosPatrulha, $"começa em {LugaresDeTeste.PrimeiroCruzamento}");
            cenario.ConferirNoLog(Tags.RNF12, IdsDasViaturas.BombeirosReserva, $"começa em {LugaresDeTeste.PrimeiroCruzamento}");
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
            Assert.Equal(0, cenario.QuantosLogsCom(Tags.RNF12));
        }

        private static void BaseDosBombeirosEm(SimulacaoOptions opcoes, string cruzamento)
        {
            foreach (var baseConfigurada in opcoes.Bases)
            {
                if (baseConfigurada.Tipo == TipoViatura.Bombeiros)
                    baseConfigurada.Cruzamento = cruzamento;
            }
        }
    }
}
