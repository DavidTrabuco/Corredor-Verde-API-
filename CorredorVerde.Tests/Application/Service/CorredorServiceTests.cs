using CorredorVerde.Domain;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // A ocorrência é montada à mão (ColocarEmEmergencia), para testar só o corredor.
    // Sem falha, a rota de C11 até C15 é C12, C13, C14 e C15, toda no eixo Leste-Oeste.
    public class CorredorServiceTests
    {
        // A coluna do meio inteira em falha separa C11 de C15
        private static readonly string[] ColunaDoMeio = ["C3", "C8", "C13", "C18"];

        // Os três vizinhos de C15 em falha: não existe caminho até ele, nem passando com cautela pelo meio
        private static readonly string[] VizinhosDeC15 = ["C10", "C14", "C20"];

        [Fact(DisplayName = "RN06 · Ao abrir o corredor, todos os cruzamentos da rota ficam reservados para a viatura")]
        [Trait("Requisito", "RN06")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_DeveReservarTodosOsCruzamentos_NoEixoEmQueAViaturaChega()
        {
            // Arrange: AMB-01 em C11 e ocorrência em C15, na mesma rua
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act
            var resultado = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: segue reto para o Leste, e cada cruzamento fica reservado no Leste-Oeste
            Assert.Equal(ResultadoTrecho.CorredorAberto, resultado);
            Assert.Equal(["C12", "C13", "C14", "C15"], ambulancia.Rota.Cruzamentos());
            Assert.Equal([(IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO)], cenario.ReservasDe("C12"));
            Assert.Equal([(IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO)], cenario.ReservasDe("C15"));
            cenario.ConferirNoLog(Tags.RN06, $"Corredor verde aberto para {IdsDasViaturas.AmbulanciaPatrulha}", "(trecho 1, 4 cruzamentos)");
        }

        [Fact(DisplayName = "RNF06 · 2 s depois de abrir o corredor, todos os cruzamentos da rota já estão verdes")]
        [Trait("Requisito", "RN06")]
        [Trait("Requisito", "RNF06")]
        public void IniciarTrecho_DeveDeixarTodoOCorredorVerde_EmAteDoisSegundos()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Act: 2 s é o tempo do amarelo de quem estava verde para o outro lado
            cenario.Avancar(TemposDeTeste.AmareloSeg);

            // Assert
            Assert.All(ambulancia.Rota.Cruzamentos(), cruzamento => Assert.Equal(Luz.Verde, cenario.LuzDe(cruzamento, Eixo.LO)));
        }

        [Fact(DisplayName = "RN06 · Se a viatura já está andando numa rua, a rota começa no cruzamento à frente dela")]
        [Trait("Requisito", "RN06")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_DeveComecarNaRuaAtual_QuandoViaturaEstaAndando()
        {
            // Arrange: a AMB-01 saiu de C11 e está subindo para C6
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            ambulancia.IndoPara = "C6";

            // Act
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: começa em C6, chegando pelo Norte-Sul
            Assert.Equal(["C6", "C7", "C8", "C9", "C10", "C15"], ambulancia.Rota.Cruzamentos());
            Assert.Equal([(IdsDasViaturas.AmbulanciaPatrulha, Eixo.NS)], cenario.ReservasDe("C6"));
        }

        [Fact(DisplayName = "RN12 · No cruzamento disputado, passa primeiro a ocorrência mais grave (criticidade 1)")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "UC08")]
        public void IniciarTrecho_DevePriorizarMaiorCriticidade_QuandoCorredoresConflitam()
        {
            // Arrange: as duas rotas passam por C13, a ambulância no Leste-Oeste e os bombeiros no Norte-Sul
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 2);
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Act: o segundo corredor disputa C13
            cenario.Corredor.IniciarTrecho(bombeiros);
            cenario.Avancar(TemposDeTeste.AmareloSeg);

            // Assert: os bombeiros (criticidade 1) ficam com o verde em C13
            Assert.Equal([(IdsDasViaturas.AmbulanciaPatrulha, Eixo.LO), (IdsDasViaturas.BombeirosPatrulha, Eixo.NS)], cenario.ReservasDe("C13"));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C13", Eixo.NS));
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C13", Eixo.LO));
            cenario.ConferirNoLog(Tags.RN12, "Conflito em C13",
                $"{IdsDasViaturas.BombeirosPatrulha} (Norte-Sul) passa antes de {IdsDasViaturas.AmbulanciaPatrulha} (Leste-Oeste)", "criticidade 1 vence 2");
        }

        [Fact(DisplayName = "RN12 · Com a mesma criticidade, passa primeiro a ocorrência registrada antes")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "UC08")]
        public void IniciarTrecho_DevePriorizarORegistradoPrimeiro_QuandoCriticidadeEmpata()
        {
            // Arrange: as duas com criticidade 2; a ocorrência da ambulância foi registrada primeiro
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 2);
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 2);
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Act
            cenario.Corredor.IniciarTrecho(bombeiros);
            cenario.Avancar(TemposDeTeste.AmareloSeg);

            // Assert: a ambulância fica com o verde, e o conflito vai uma vez só para o log
            Assert.Equal(Luz.Verde, cenario.LuzDe("C13", Eixo.LO));
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C13", Eixo.NS));
            Assert.Equal(1, cenario.QuantosLogsCom(Tags.RN12));
            cenario.ConferirNoLog(Tags.RN12, $"{IdsDasViaturas.AmbulanciaPatrulha} (Leste-Oeste) passa antes de {IdsDasViaturas.BombeirosPatrulha} (Norte-Sul)",
                "mesma criticidade (2)", $"{ambulancia.OcorrenciaAtual().Id} foi registrada primeiro");
        }

        [Fact(DisplayName = "RN12 · Dois corredores na mesma direção não são conflito: os dois passam no mesmo verde")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "UC08")]
        public void IniciarTrecho_NaoDeveAnunciarConflito_QuandoOsCorredoresVaoNaMesmaDirecao()
        {
            // Arrange: as duas ambulâncias saem de C11 para o Leste (até C15 e até C14)
            var cenario = CidadeFactory.Criar();
            var patrulha = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            var reserva = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaReserva, de: "C11", ate: "C14", criticidade: 2);
            cenario.Corredor.IniciarTrecho(patrulha);

            // Act: o segundo corredor divide C12, C13 e C14 com o primeiro, no mesmo eixo
            cenario.Corredor.IniciarTrecho(reserva);

            // Assert
            Assert.Equal(0, cenario.QuantosLogsCom(Tags.RN12));
        }

        [Fact(DisplayName = "RN12 · O mesmo conflito vai uma vez só para o log, mesmo que o corredor seja aberto de novo")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "RN14")]
        public void IniciarTrecho_DeveAnunciarOConflitoUmaVezSo_QuandoOCorredorEReaberto()
        {
            // Arrange: os corredores da ambulância e dos bombeiros já disputam C13
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 2);
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);
            cenario.Corredor.IniciarTrecho(bombeiros);

            // Act: o corredor dos bombeiros é refeito
            cenario.Frota.RefazerRota(bombeiros);

            // Assert
            Assert.Equal(1, cenario.QuantosLogsCom(Tags.RN12));
        }

        [Fact(DisplayName = "RN13 · Sem caminho possível, a viatura é avisada e aguarda 1 s, sem travar")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void IniciarTrecho_DeveMarcarSemRotaEAvisar_QuandoNaoHaCaminho()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(VizinhosDeC15);
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act: primeira tentativa
            var resultado = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: fica sem rota, marca a nova tentativa para daqui a 1 s e o sistema avisa
            Assert.Equal(ResultadoTrecho.SemCaminho, resultado);
            Assert.True(ambulancia.SemRota);
            Assert.Equal(Viatura.EsperaParaNovaTentativaSeg, ambulancia.ProximaTentativaSeg);
            Assert.True(cenario.NenhumCruzamentoReservado());
            Assert.Equal(1, cenario.QuantosLogsCom(Tags.RNF03));
        }

        [Fact(DisplayName = "RN13 · Com uma linha inteira de semáforos em falha, na nova tentativa a viatura passa com cautela")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RN05")]
        [Trait("Requisito", "RNF03")]
        public void IniciarTrecho_DevePassarPelaFalha_QuandoJaEsperouENaoHaDesvio()
        {
            // Arrange: a primeira tentativa já avisou e marcou a espera
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(ColunaDoMeio);
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Act: a nova tentativa, depois de 1 s
            var resultado = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: o corredor abre pelo menor caminho, passando só por C13 em falha
            Assert.Equal(ResultadoTrecho.CorredorAberto, resultado);
            Assert.False(ambulancia.SemRota);
            Assert.Equal(["C12", "C13", "C14", "C15"], ambulancia.Rota.Cruzamentos());
            cenario.ConferirNoLog(Tags.RN13, "Sem desvio de C11 até C15", $"{IdsDasViaturas.AmbulanciaPatrulha} passa com cautela por C13");
        }

        [Fact(DisplayName = "RN13 · O aviso de cautela cita só os cruzamentos do meio da rota, não o destino")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_NaoDeveCitarODestino_NoAvisoDeCautela()
        {
            // Arrange: além da coluna do meio, o próprio destino (C15) está em falha; a primeira tentativa já passou
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha([.. ColunaDoMeio, "C15"]);
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Act: a nova tentativa passa com cautela
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: o aviso fala só de C13
            cenario.ConferirNoLog(Tags.RN13, "passa com cautela por C13 (semáforo em falha)");
        }

        [Fact(DisplayName = "RN13 · O aviso de 'sem caminho' vai uma vez só ao log para o mesmo trecho")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void IniciarTrecho_DeveAvisarUmaVezSo_QuandoOMesmoTrechoFicaSemCaminhoDeNovo()
        {
            // Arrange: a primeira tentativa já avisou; a marca de "sem rota" é apagada, como se outra tentativa começasse do zero
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha(VizinhosDeC15);
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);
            ambulancia.SemRota = false;

            // Act: sem caminho de novo, para o mesmo destino e o mesmo trecho
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert
            Assert.Equal(1, cenario.QuantosLogsCom(Tags.RNF03));
        }

        [Fact(DisplayName = "RN13 · Quem fica sem caminho perde a rota que tinha, para não seguir um trajeto antigo")]
        [Trait("Requisito", "RN13")]
        public void IniciarTrecho_DeveLimparARota_QuandoFicaSemCaminho()
        {
            // Arrange: a ambulância tinha a rota até C15, e depois a coluna do meio entrou em falha
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);
            cenario.ColocarEmFalha(ColunaDoMeio);

            // Act: o trecho é refeito
            var resultado = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert
            Assert.Equal(ResultadoTrecho.SemCaminho, resultado);
            Assert.Empty(ambulancia.Rota);
        }

        [Fact(DisplayName = "RN12 · A reserva leva a criticidade e a ordem da ocorrência, que decidem o desempate")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "RN06")]
        public void IniciarTrecho_DeveGuardarCriticidadeEOrdemDaOcorrencia_NaReserva()
        {
            // Arrange: a segunda ocorrência da cidade (ordem 2), com criticidade 3
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 1);
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 3);

            // Act
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert
            var reserva = Assert.Single(cenario.PegarCruzamento("C12").Reservas);
            Assert.Equal(3, reserva.Criticidade);
            Assert.Equal(2, reserva.Ordem);
        }

        [Fact(DisplayName = "RN06 · O aviso do corredor diz de qual trecho ele é (1: até o local; 2: até o hospital)")]
        [Trait("Requisito", "RN06")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_DeveInformarOTrecho_NoAvisoDoCorredor()
        {
            // Arrange: a ambulância está no trecho 2
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            ambulancia.Trecho = Viatura.TrechoAteOHospital;

            // Act
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert
            cenario.ConferirNoLog(Tags.RN06, "(trecho 2, 4 cruzamentos)");
        }

        [Fact(DisplayName = "RN06 · Se a ocorrência é onde a viatura já está, não há corredor para abrir")]
        [Trait("Requisito", "RN06")]
        public void IniciarTrecho_DeveDevolverJaNoDestino_SemReservarNada_QuandoViaturaEstaNoLocal()
        {
            // Arrange: viatura e ocorrência no mesmo cruzamento
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C11", criticidade: 1);

            // Act
            var resultado = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert
            Assert.Equal(ResultadoTrecho.JaNoDestino, resultado);
            Assert.True(cenario.NenhumCruzamentoReservado());
        }

        [Fact(DisplayName = "RN08 · Liberar a viatura tira só as reservas dela; as de outra viatura continuam")]
        [Trait("Requisito", "RN08")]
        public void LiberarTodas_DeveTirarSoAsReservasDaViatura_EDevolverOsCruzamentosLiberados()
        {
            // Arrange: dois corredores que se cruzam em C13
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 2);
            var bombeiros = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);
            cenario.Corredor.IniciarTrecho(bombeiros);

            // Act
            var liberados = cenario.Corredor.LiberarTodas(ambulancia);

            // Assert: saíram os 4 da ambulância; em C13 sobraram só os bombeiros
            Assert.Equal(["C12", "C13", "C14", "C15"], liberados);
            Assert.Empty(cenario.ReservasDe("C12"));
            Assert.Equal([(IdsDasViaturas.BombeirosPatrulha, Eixo.NS)], cenario.ReservasDe("C13"));
        }
    }
}
