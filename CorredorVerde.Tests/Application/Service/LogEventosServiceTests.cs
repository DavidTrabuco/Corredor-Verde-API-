using CorredorVerde.Application.Service;
using CorredorVerde.Domain;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    public class LogEventosServiceTests
    {
        [Fact(DisplayName = "RN14 · Cada evento do log ganha um número em sequência e guarda as regras que cumpre")]
        [Trait("Requisito", "RN14")]
        public void Registrar_DeveNumerarOsEventosEGuardarAsTags()
        {
            // Arrange: já existe um evento no log
            var cenario = CidadeFactory.Criar();
            var primeiro = cenario.Log.Registrar([Tags.RN06], "Corredor aberto.");

            // Act: as tags são as regras que o evento cumpre (é por elas que a maquete conta cada regra)
            var segundo = cenario.Log.Registrar([Tags.RN12, Tags.UC08], "Conflito resolvido.", TipoEvento.Alerta);

            // Assert
            Assert.Equal(primeiro.Seq + 1, segundo.Seq);
            Assert.Equal([Tags.RN12, Tags.UC08], segundo.Tags);
            Assert.Equal(TipoEvento.Alerta, segundo.Tipo);
        }

        [Fact(DisplayName = "RN14 · O evento guarda o momento da simulação em que aconteceu")]
        [Trait("Requisito", "RN14")]
        public void Registrar_DeveGuardarOTempoSimuladoDoEvento()
        {
            // Arrange: a simulação está em 41,2 s
            const double agoraSeg = 41.2;
            var cenario = CidadeFactory.Criar();
            cenario.Cidade.TempoSeg = agoraSeg;

            // Act
            var evento = cenario.Log.Registrar([Tags.RN15], "Viatura escolhida.");

            // Assert
            Assert.Equal(agoraSeg, evento.TempoSeg);
        }

        [Fact(DisplayName = "RN14 · A memória guarda os 3000 eventos mais recentes; os mais antigos saem")]
        [Trait("Requisito", "RN14")]
        public void Registrar_DeveDescartarOsMaisAntigos_QuandoPassaDoLimiteGuardado()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: um evento além do limite
            for (var i = 0; i <= LogEventosService.LimiteGuardado; i++)
                cenario.Log.Registrar([Tags.RN06], "Evento de teste.");

            // Assert: ficou o limite, e o primeiro (número 1) saiu
            Assert.Equal(LogEventosService.LimiteGuardado, cenario.Cidade.Log.Count);
            Assert.Equal(2, cenario.Cidade.Log[0].Seq);
        }

        [Fact(DisplayName = "UC10 · A maquete pede “só os eventos depois do número 3” e recebe o 4 e o 5")]
        [Trait("Requisito", "UC10")]
        public void Listar_DeveRetornarSoOsEventosDepoisDoSeqInformado_EmOrdemCrescente()
        {
            // Arrange: 5 eventos, numerados de 1 a 5
            const int totalDeEventos = 5;
            const int desde = 3;
            var cenario = CidadeFactory.Criar();
            for (var i = 0; i < totalDeEventos; i++)
                cenario.Log.Registrar([Tags.RN06], "Evento de teste.");

            // Act
            var lista = cenario.Log.Listar(desde);

            // Assert
            Assert.Equal([4, 5], lista.Numeros());
        }

        [Fact(DisplayName = "UC10 · Sem “desde”, a maquete recebe só os 300 eventos mais recentes, em ordem")]
        [Trait("Requisito", "UC10")]
        public void Listar_DeveRetornarOsMaisRecentes_QuandoNaoInformaDesde()
        {
            // Arrange: um evento além do que a listagem devolve
            var cenario = CidadeFactory.Criar();
            for (var i = 0; i <= LogEventosService.LimiteListagem; i++)
                cenario.Log.Registrar([Tags.RN06], "Evento de teste.");

            // Act
            var lista = cenario.Log.Listar();

            // Assert: o mais antigo ficou de fora, e a lista vai do 2 ao último
            Assert.Equal(LogEventosService.LimiteListagem, lista.Count);
            Assert.Equal(2, lista[0].Seq);
            Assert.Equal(LogEventosService.LimiteListagem + 1, lista[^1].Seq);
        }
    }
}
