using CorredorVerde.Domain;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // A ocorrência é montada à mão (ColocarEmEmergencia), para testar só a viatura.
    // Sem falha, a rota de C11 até C15 é C12, C13, C14 e C15. A volta à base fica no RetornoServiceTests.
    public class ViaturaServiceTests
    {
        [Fact(DisplayName = "RN09 · Ao chegar ao local da emergência, a viatura começa 4 s de atendimento")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "UC05")]
        public void ChegouAoDestino_DeveComecarOAtendimento_QuandoChegaAoLocalDaEmergencia()
        {
            // Arrange: AMB-01 saiu de C11 para a ocorrência em C15, e o relógio está em 10 s
            const double agoraSeg = 10;
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            var ocorrencia = ambulancia.OcorrenciaAtual();
            cenario.Cidade.TempoSeg = agoraSeg;

            // Act: a ambulância chega a C15
            cenario.Frota.ChegouAoDestino(ambulancia);

            // Assert: atende até 4 s depois de agora, e a ocorrência acompanha
            Assert.Equal(ModoViatura.Atendimento, ambulancia.Modo);
            Assert.Equal(agoraSeg + TemposDeTeste.AtendimentoSeg, ambulancia.AtendimentoAteSeg);
            Assert.Equal(StatusOcorrencia.EmAtendimento, ocorrencia.Status);
            cenario.ConferirNoLog(Tags.RN09, $"{IdsDasViaturas.AmbulanciaPatrulha} chegou ao local de {ocorrencia.Id}",
                $"Atendimento de {TemposDeTeste.AtendimentoSeg} s");
        }

        [Fact(DisplayName = "RN09 · Depois dos 4 s no local, a ambulância segue ao hospital mais próximo")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "RN04")]
        [Trait("Requisito", "UC05")]
        public void FimDoAtendimento_DeveSeguirAoHospital_QuandoEAmbulancia()
        {
            // Arrange: AMB-01 está atendendo em C15; o hospital mais perto é o Hospital Sul
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C15", ate: "C15", criticidade: 1);
            var ocorrencia = ambulancia.OcorrenciaAtual();

            // Act: terminam os 4 s de atendimento
            cenario.Frota.FimDoAtendimento(ambulancia);

            // Assert: a ambulância vai para o hospital (trecho 2) e a ocorrência acompanha
            Assert.Equal(ModoViatura.Emergencia, ambulancia.Modo);
            Assert.Equal(Viatura.TrechoAteOHospital, ambulancia.Trecho);
            Assert.Equal(LugaresDeTeste.HospitalSul, ambulancia.Destino);
            Assert.Equal(StatusOcorrencia.ACaminhoHospital, ocorrencia.Status);
            cenario.ConferirNoLog(Tags.RN04, $"{IdsDasViaturas.AmbulanciaPatrulha} segue ao {LugaresDeTeste.NomeDoHospitalSul}");
        }

        [Fact(DisplayName = "RN09 · Ao chegar ao hospital, a ocorrência é encerrada e a ambulância volta a patrulhar")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC05")]
        public void ChegouAoDestino_DeveEncerrarAOcorrencia_QuandoChegaAoHospital()
        {
            // Arrange: AMB-01 (patrulha) está no trecho 2, já no Hospital Sul, com o relógio em 25 s
            const double agoraSeg = 25;
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarIndoAoHospital(IdsDasViaturas.AmbulanciaPatrulha,
                de: LugaresDeTeste.HospitalSul, local: "C15", hospital: LugaresDeTeste.HospitalSul);
            var ocorrencia = ambulancia.OcorrenciaAtual();
            cenario.Cidade.TempoSeg = agoraSeg;

            // Act
            cenario.Frota.ChegouAoDestino(ambulancia);

            // Assert: ocorrência encerrada agora; a ambulância volta a patrulhar dali, sem ocorrência nem destino
            Assert.Equal(StatusOcorrencia.Encerrada, ocorrencia.Status);
            Assert.Equal(agoraSeg, ocorrencia.EncerradaEmSeg);
            Assert.Equal(ModoViatura.Patrulha, ambulancia.Modo);
            Assert.Null(ambulancia.Ocorrencia);
            Assert.Null(ambulancia.Destino);
            cenario.ConferirNoLog(Tags.RN09,
                $"{IdsDasViaturas.AmbulanciaPatrulha} chegou ao {LugaresDeTeste.NomeDoHospitalSul} ({LugaresDeTeste.HospitalSul})", $"{ocorrencia.Id} encerrada");
        }

        [Fact(DisplayName = "RN11 · Os bombeiros encerram a ocorrência no local e não vão ao hospital")]
        [Trait("Requisito", "RN11")]
        [Trait("Requisito", "UC05")]
        public void FimDoAtendimento_DeveEncerrarNoLocal_QuandoSaoBombeiros()
        {
            // Arrange: BOM-01 está atendendo em C15, com o relógio em 20 s
            const double agoraSeg = 20;
            var cenario = CidadeFactory.Criar();
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C15", ate: "C15", criticidade: 2);
            var ocorrencia = bombeiros.OcorrenciaAtual();
            cenario.Cidade.TempoSeg = agoraSeg;

            // Act: terminam os 4 s de atendimento
            cenario.Frota.FimDoAtendimento(bombeiros);

            // Assert: ocorrência encerrada ali mesmo, agora, e os bombeiros voltam a patrulhar
            Assert.Equal(StatusOcorrencia.Encerrada, ocorrencia.Status);
            Assert.Equal(agoraSeg, ocorrencia.EncerradaEmSeg);
            Assert.Equal(ModoViatura.Patrulha, bombeiros.Modo);
            cenario.ConferirNoLog(Tags.RN11, $"{IdsDasViaturas.BombeirosPatrulha} encerrou {ocorrencia.Id} no local", "não seguem ao hospital");
        }

        [Fact(DisplayName = "RN09 · Sem hospital configurado, a ambulância encerra a ocorrência no local")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "UC05")]
        public void FimDoAtendimento_DeveEncerrarNoLocal_QuandoNaoHaHospital()
        {
            // Arrange: AMB-01 está atendendo em C15 e a cidade não tem nenhum hospital
            var cenario = CidadeFactory.Criar();
            cenario.Cidade.Hospitais.Clear();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C15", ate: "C15", criticidade: 1);
            var ocorrencia = ambulancia.OcorrenciaAtual();

            // Act: terminam os 4 s de atendimento
            cenario.Frota.FimDoAtendimento(ambulancia);

            // Assert: a ocorrência é encerrada ali e a ambulância volta a patrulhar
            Assert.Equal(StatusOcorrencia.Encerrada, ocorrencia.Status);
            Assert.Equal(ModoViatura.Patrulha, ambulancia.Modo);
            cenario.ConferirNoLog(Tags.RN09, $"{IdsDasViaturas.AmbulanciaPatrulha} encerrou {ocorrencia.Id} no local", "não há hospital configurado");
        }

        [Fact(DisplayName = "RN09 · Se a viatura já está no cruzamento da ocorrência, o atendimento começa direto")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "UC05")]
        public void IniciarTrecho_DeveComecarOAtendimento_QuandoJaEstaNoDestino()
        {
            // Arrange: BOM-01 já está parado em C15, onde fica a ocorrência
            var cenario = CidadeFactory.Criar();
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C15", ate: "C15", criticidade: 2);
            var ocorrencia = bombeiros.OcorrenciaAtual();

            // Act
            cenario.Frota.IniciarTrecho(bombeiros);

            // Assert: não abriu corredor nenhum e já está atendendo
            Assert.Equal(ModoViatura.Atendimento, bombeiros.Modo);
            Assert.Equal(StatusOcorrencia.EmAtendimento, ocorrencia.Status);
            Assert.True(cenario.NenhumCruzamentoReservado());
        }

        [Fact(DisplayName = "RN10 · Se a viatura entra numa rua fora da rota, o trecho é recalculado e o que saiu do trajeto é liberado")]
        [Trait("Requisito", "RN10")]
        [Trait("Requisito", "UC07")]
        public void Saida_DeveRecalcularARota_QuandoViaturaEntraEmRuaForaDaRota()
        {
            // Arrange: AMB-01 em C11 com o corredor aberto até C15; a rota pede C12 primeiro
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: em vez de ir para C12, a ambulância sobe para C6
            cenario.Frota.Saida(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", para: "C6");

            // Assert: a rota nova começa na rua em que ela está, e C12, C13 e C14 voltam ao ciclo normal
            Assert.Equal(["C6", "C7", "C8", "C9", "C10", "C15"], ambulancia.Rota.Cruzamentos());
            cenario.ConferirNoLog(Tags.RN10, $"{IdsDasViaturas.AmbulanciaPatrulha} saiu da rota em C11", "foi para C6, a rota pedia C12");
            cenario.ConferirNoLog(Tags.RN08, "voltaram ao ciclo normal: C12, C13, C14");
        }

        [Fact(DisplayName = "RN10 · Se a viatura chega a um cruzamento fora da rota, o trecho é recalculado")]
        [Trait("Requisito", "RN10")]
        [Trait("Requisito", "UC07")]
        public void Chegada_DeveRecalcularARota_QuandoChegaAUmCruzamentoForaDaRota()
        {
            // Arrange: AMB-01 com o corredor aberto de C11 a C15; a rota pede C12 primeiro
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: a ambulância aparece em C6, que não estava na rota
            cenario.Frota.Chegada(IdsDasViaturas.AmbulanciaPatrulha, "C6");

            // Assert: a rota nova sai de C6 até C15
            Assert.Equal(["C7", "C8", "C9", "C10", "C15"], ambulancia.Rota.Cruzamentos());
            cenario.ConferirNoLog(Tags.RN10, $"{IdsDasViaturas.AmbulanciaPatrulha} chegou a C6, fora da rota");
        }

        [Fact(DisplayName = "RN08 · Ao passar por um cruzamento do corredor, ele é liberado e volta ao ciclo normal")]
        [Trait("Requisito", "RN08")]
        [Trait("Requisito", "UC06")]
        public void Chegada_DeveLiberarOCruzamento_QuandoPassaPeloCruzamentoDaRota()
        {
            // Arrange: AMB-01 com o corredor aberto de C11 a C15
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: a ambulância chega ao centro de C12
            cenario.Frota.Chegada(IdsDasViaturas.AmbulanciaPatrulha, "C12");

            // Assert: C12 foi liberado e saiu da rota; C13 continua reservado
            Assert.Empty(cenario.ReservasDe("C12"));
            Assert.Equal([(IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO)], cenario.ReservasDe("C13"));
            Assert.Equal(["C13", "C14", "C15"], ambulancia.Rota.Cruzamentos());
            cenario.ConferirNoLog(Tags.RN08, $"{IdsDasViaturas.AmbulanciaPatrulha} passou por C12", "cruzamento liberado");
        }

        [Fact(DisplayName = "RN13 · Quem estava sem caminho e entra numa rua tenta o trecho de novo a partir dela")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC07")]
        public void Saida_DeveTentarOTrechoDeNovo_QuandoAViaturaEstavaSemCaminho()
        {
            // Arrange: com a coluna do meio em falha, AMB-01 ficou sem rota em C11
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18");
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: a ambulância sai de C11 para C12
            cenario.Frota.Saida(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", para: "C12");

            // Assert: já é a nova tentativa, então o corredor abre passando com cautela por C13
            Assert.False(ambulancia.SemRota);
            Assert.Equal(["C12", "C13", "C14", "C15"], ambulancia.Rota.Cruzamentos());
        }

        [Fact(DisplayName = "RN13 · Quem chega ao local sem rota (dirigida à mão) perde a marca de 'sem caminho' ao começar o atendimento")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RN09")]
        public void Chegada_DeveApagarAMarcaDeSemCaminho_QuandoAViaturaChegaAoLocal()
        {
            // Arrange: os três vizinhos de C15 em falha deixam a AMB-01 sem rota até o local
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C10", "C14", "C20");
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: mesmo assim, a maquete leva a ambulância até C15 (o controle manual da AMB-01 permite)
            cenario.Frota.Chegada(IdsDasViaturas.AmbulanciaPatrulha, "C15");

            // Assert: está atendendo e sem a marca; senão o trecho 2 pularia o aviso e a espera de 1 s da RN13
            Assert.Equal(ModoViatura.Atendimento, ambulancia.Modo);
            Assert.False(ambulancia.SemRota);
        }

        [Fact(DisplayName = "RN07 · Ao chegar ao cruzamento, a espera dela ali é esquecida, para a próxima espera voltar ao log")]
        [Trait("Requisito", "RN07")]
        [Trait("Requisito", "UC01")]
        public void Chegada_DeveEsquecerAEsperaDoCruzamento_QuandoAViaturaChegaAEle()
        {
            // Arrange: AMB-01 em emergência esperou no vermelho de C7, e o aviso já foi para o log
            var cenario = CidadeFactory.Criar();
            cenario.SemaforoComeca("C7", Eixo.NS);
            cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C6", ate: "C15", criticidade: 1);
            cenario.Semaforo.PodeAtravessar("C7", Eixo.LO, IdsDasViaturas.AmbulanciaPatrulha);

            // Act: a ambulância chega ao centro de C7
            cenario.Frota.Chegada(IdsDasViaturas.AmbulanciaPatrulha, "C7");

            // Assert: a marca de "já avisou a espera em C7" foi apagada
            Assert.DoesNotContain(ChavesJaLogado.Espera(IdsDasViaturas.AmbulanciaPatrulha, "C7"), cenario.Cidade.JaLogado);
        }

        [Fact(DisplayName = "RN09 · Viatura em atendimento não pode sair do cruzamento")]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "RN09")]
        public void Saida_DeveRecusar_QuandoViaturaEstaEmAtendimento()
        {
            // Arrange: BOM-01 chegou ao local e está atendendo em C15
            var cenario = CidadeFactory.Criar();
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C15", ate: "C15", criticidade: 2);
            cenario.Frota.ChegouAoDestino(bombeiros);

            // Act
            var erro = Assert.Throws<ConflitoException>(() => cenario.Frota.Saida(IdsDasViaturas.BombeirosPatrulha, "C15", "C14"));

            // Assert: a mensagem diz quem está atendendo, e a viatura continua parada
            Assert.Contains($"{IdsDasViaturas.BombeirosPatrulha} está em atendimento", erro.Message);
            Assert.Null(bombeiros.IndoPara);
        }

        [Fact(DisplayName = "RNF04 · Saída entre dois cruzamentos que não são vizinhos é recusada")]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "UC01")]
        public void Saida_DeveRecusar_QuandoOsCruzamentosNaoSaoVizinhos()
        {
            // Arrange: AMB-01 está em C11
            var cenario = CidadeFactory.Criar();

            // Act: não existe rua entre C11 e C13
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Frota.Saida(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", para: "C13"));

            // Assert
            Assert.Contains("C11 e C13 não são vizinhos", erro.Message);
            Assert.Null(cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha).IndoPara);
        }

        [Fact(DisplayName = "RNF04 · Viatura que não existe é recusada")]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "UC01")]
        public void Chegada_DeveRecusar_QuandoAViaturaNaoExiste()
        {
            // Arrange
            const string viaturaInexistente = "AMB-99";
            var cenario = CidadeFactory.Criar();

            // Act
            var erro = Assert.Throws<NaoEncontradoException>(() => cenario.Frota.Chegada(viaturaInexistente, "C12"));

            // Assert
            Assert.Contains($"Viatura {viaturaInexistente} não existe", erro.Message);
        }

        [Fact(DisplayName = "UC01 · Viatura em patrulha que chega a um cruzamento só tem a posição atualizada")]
        [Trait("Requisito", "UC01")]
        public void Chegada_DeveSoAtualizarAPosicao_QuandoAViaturaEstaEmPatrulha()
        {
            // Arrange: AMB-01 está em patrulha, saindo da Base do SAMU para C12
            var cenario = CidadeFactory.Criar();
            cenario.Frota.Saida(IdsDasViaturas.AmbulanciaPatrulha, de: LugaresDeTeste.BaseDoSamu, para: "C12");

            // Act: chega ao centro de C12
            cenario.Frota.Chegada(IdsDasViaturas.AmbulanciaPatrulha, "C12");

            // Assert: está em C12, parada, ainda em patrulha, e nada foi para o log
            var ambulancia = cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha);
            Assert.Equal("C12", ambulancia.Cruzamento);
            Assert.Null(ambulancia.IndoPara);
            Assert.Equal(ModoViatura.Patrulha, ambulancia.Modo);
            Assert.Empty(cenario.Cidade.Log);
        }
    }
}
