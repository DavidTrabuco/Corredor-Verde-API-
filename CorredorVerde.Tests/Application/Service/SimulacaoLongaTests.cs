using CorredorVerde.Domain;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // RNF02: uma hora de simulação com emergências e falhas roda sem exceção e sem violar a RN01 e a RN02.
    // O roteiro é fixo, sem sorteio, para o teste dar sempre o mesmo resultado.
    public class SimulacaoLongaTests
    {
        // A cada 30 s chega uma emergência, a cada 45 s uma falha liga ou desliga, e a cada 2 s a "maquete" anda um quarteirão
        private const double IntervaloDasEmergenciasSeg = 30;
        private const double IntervaloDasFalhasSeg = 45;
        private const double IntervaloDasChegadasSeg = 2;

        private static readonly string[] LocaisDasEmergencias = ["C15", "C8", "C2", "C19", "C6", "C13"];
        private static readonly string[] CruzamentosQueFalham = ["C7", "C13", "C9", "C17"];

        [Fact(DisplayName = "RNF02 · Uma hora com emergências e falhas roda sem erro, nunca acende dois verdes e sempre passa pelo amarelo")]
        [Trait("Requisito", "RNF02")]
        [Trait("Requisito", "RN01")]
        [Trait("Requisito", "RN02")]
        public void Simulacao_DeveRodarUmaHoraSemQuebrarARN01NemARN02_ComEmergenciasEFalhas()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            var passosEmUmaHora = (int)(TemposDeTeste.UmaHoraSeg / TemposDeTeste.PassoSeg);
            var semaforoAntes = FotoDosSemaforos(cenario);
            var vezesComDoisVerdes = 0;
            var trocasSemAmareloCompleto = 0;

            // Act: um passo do relógio por vez, com o roteiro de emergências, falhas e chegadas
            for (var passo = 1; passo <= passosEmUmaHora; passo++)
            {
                cenario.Temporizador.Avancar(TemposDeTeste.PassoSeg);
                if (ChegouAHora(passo, IntervaloDasEmergenciasSeg))
                    RegistrarEmergencia(cenario, passo);
                if (ChegouAHora(passo, IntervaloDasFalhasSeg))
                    TrocarUmaFalha(cenario, passo);
                if (ChegouAHora(passo, IntervaloDasChegadasSeg))
                    AndarUmQuarteirao(cenario);

                vezesComDoisVerdes += cenario.ContarCruzamentosComDoisVerdes();
                trocasSemAmareloCompleto += ContarTrocasSemAmareloCompleto(cenario, semaforoAntes);
                semaforoAntes = FotoDosSemaforos(cenario);
            }

            // Assert: nenhuma violação, e as emergências chegaram a ser atendidas até o fim
            Assert.Equal(0, vezesComDoisVerdes);
            Assert.Equal(0, trocasSemAmareloCompleto);
            Assert.Contains(cenario.Cidade.Ocorrencias, ocorrencia => ocorrencia.Status == StatusOcorrencia.Encerrada);
        }

        private static bool ChegouAHora(int passo, double intervaloSeg) => passo % (int)(intervaloSeg / TemposDeTeste.PassoSeg) == 0;

        // Alterna ambulância e bombeiros; sem viatura livre a API recusa (RNF04) e a simulação continua
        private static void RegistrarEmergencia(CidadeFactory cenario, int passo)
        {
            var vez = passo / (int)(IntervaloDasEmergenciasSeg / TemposDeTeste.PassoSeg);
            var tipo = vez % 2 == 0 ? TipoViatura.Ambulancia : TipoViatura.Bombeiros;
            try
            {
                cenario.Emergencias.Registrar(tipo.ToString(), LocaisDasEmergencias[vez % LocaisDasEmergencias.Length], criticidade: vez % 3 + 1);
            }
            catch (ConflitoException)
            {
            }
        }

        private static void TrocarUmaFalha(CidadeFactory cenario, int passo)
        {
            var vez = passo / (int)(IntervaloDasFalhasSeg / TemposDeTeste.PassoSeg);
            var cruzamento = CruzamentosQueFalham[vez % CruzamentosQueFalham.Length];
            cenario.Falhas.Definir(cruzamento, ativa: !cenario.PegarCruzamento(cruzamento).Semaforo.EmFalha);
        }

        // Quem está em emergência ou voltando para a base chega ao próximo cruzamento da rota
        private static void AndarUmQuarteirao(CidadeFactory cenario)
        {
            foreach (var viatura in cenario.Cidade.Viaturas.Values)
            {
                if (viatura.Modo is ModoViatura.Emergencia or ModoViatura.Retorno && viatura.Rota.Count > 0)
                    cenario.Frota.Chegada(viatura.Id, viatura.Rota[0].Cruzamento);
            }
        }

        // RN02: quando o verde troca de direção, a direção que perdeu o verde estava no amarelo havia pelo menos 2 s.
        // O semáforo que entrou ou saiu da falha fica de fora: ele recomeça o ciclo sem amarelo, de propósito.
        private static int ContarTrocasSemAmareloCompleto(CidadeFactory cenario, Dictionary<string, FotoDoSemaforo> antes)
        {
            var trocas = 0;
            foreach (var cruzamento in cenario.Cidade.Cruzamentos.Values)
            {
                var anterior = antes[cruzamento.Id];
                var agora = cruzamento.Semaforo;
                if (anterior.EmFalha || agora.EmFalha || agora.EixoVerde == anterior.EixoVerde)
                    continue;

                var amareloCompleto = anterior.EmAmarelo
                    && cenario.Cidade.TempoSeg - anterior.DesdeSeg >= TemposDeTeste.AmareloSeg - ToleranciaDeTempo.EpsilonSeg;
                if (!amareloCompleto)
                    trocas++;
            }
            return trocas;
        }

        private static Dictionary<string, FotoDoSemaforo> FotoDosSemaforos(CidadeFactory cenario)
        {
            var foto = new Dictionary<string, FotoDoSemaforo>();
            foreach (var cruzamento in cenario.Cidade.Cruzamentos.Values)
            {
                var semaforo = cruzamento.Semaforo;
                foto[cruzamento.Id] = new FotoDoSemaforo(semaforo.EixoVerde, semaforo.EmAmarelo, semaforo.DesdeSeg, semaforo.EmFalha);
            }
            return foto;
        }

        private record FotoDoSemaforo(Eixo EixoVerde, bool EmAmarelo, double DesdeSeg, bool EmFalha);
    }
}
