using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // O corredor só abre para uma viatura que tem ocorrência; se faltar, nada pode ficar alterado.
    public class CorredorServiceSemOcorrenciaTests
    {
        [Fact(DisplayName = "RN06 · Viatura sem ocorrência não abre corredor e a cidade fica como estava")]
        [Trait("Requisito", "RN06")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_DeveRecusarSemAlterarNada_QuandoAViaturaNaoTemOcorrencia()
        {
            // Arrange: AMB-01 está em emergência com destino em C15, mas sem ocorrência associada
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha);
            ambulancia.Modo = ModoViatura.Emergencia;
            ambulancia.Destino = "C15";

            // Act
            Assert.Throws<InvalidOperationException>(() => cenario.Corredor.IniciarTrecho(ambulancia));

            // Assert: a rota não foi montada e nenhum cruzamento ficou reservado
            Assert.Empty(ambulancia.Rota);
            Assert.True(cenario.NenhumCruzamentoReservado());
        }
    }
}
