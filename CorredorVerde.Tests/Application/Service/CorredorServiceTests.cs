using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // A ocorrência é montada à mão (ColocarEmEmergencia), para testar só o corredor.
    public class CorredorServiceTests
    {
        [Fact(DisplayName = "RN06 · Ao abrir o corredor, todos os cruzamentos da rota ficam reservados para a viatura")]
        [Trait("Requisito", "RN06")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_DeveReservarTodosOsCruzamentos_NoEixoEmQueAViaturaChega()
        {
            // Arrange: AMB-01 na Base do SAMU (C11) e ocorrência em C15, na mesma rua
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act
            var resultado = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: segue reto para o Leste, e cada cruzamento fica reservado no Leste-Oeste (LO)
            Assert.Equal(ResultadoTrecho.CorredorAberto, resultado);
            Assert.Equal("C12 → C13 → C14 → C15", cenario.RotaComoTexto(ambulancia));
            Assert.Equal("AMB-01 (LO)", cenario.ReservasComoTexto("C12"));
            Assert.Equal("AMB-01 (LO)", cenario.ReservasComoTexto("C15"));
            Assert.True(cenario.LogTem("Corredor verde aberto para AMB-01 (trecho 1, 4 cruzamentos): C12 → C13 → C14 → C15."));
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
            cenario.Avancar(2.0);

            // Assert
            Assert.Equal(Luz.Verde, cenario.LuzDe("C12", Eixo.LO));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C13", Eixo.LO));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C14", Eixo.LO));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C15", Eixo.LO));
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

            // Assert: começa em C6, chegando pelo Norte-Sul (NS)
            Assert.Equal("C6 → C7 → C8 → C9 → C10 → C15", cenario.RotaComoTexto(ambulancia));
            Assert.Equal("AMB-01 (NS)", cenario.ReservasComoTexto("C6"));
        }

        [Fact(DisplayName = "RN12 · No cruzamento disputado, passa primeiro a ocorrência mais grave (criticidade 1)")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "UC08")]
        public void IniciarTrecho_DevePriorizarMaiorCriticidade_QuandoCorredoresConflitam()
        {
            // Arrange: as duas rotas passam por C13, a ambulância no Leste-Oeste e o bombeiro no Norte-Sul
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 2);
            var bombeiro = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 1);

            // Act
            cenario.Corredor.IniciarTrecho(ambulancia);
            cenario.Corredor.IniciarTrecho(bombeiro);
            cenario.Avancar(2.0);

            // Assert: o bombeiro (criticidade 1) fica com o verde em C13
            Assert.Equal("AMB-01 (LO), BOM-01 (NS)", cenario.ReservasComoTexto("C13"));
            Assert.Equal(Luz.Verde, cenario.LuzDe("C13", Eixo.NS));
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C13", Eixo.LO));
            Assert.True(cenario.LogTem("Conflito em C13: BOM-01 (Norte-Sul) passa antes de AMB-01 (Leste-Oeste), criticidade 1 vence 2."));
        }

        [Fact(DisplayName = "RN12 · Com a mesma criticidade, passa primeiro a ocorrência registrada antes")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "UC08")]
        public void IniciarTrecho_DevePriorizarORegistradoPrimeiro_QuandoCriticidadeEmpata()
        {
            // Arrange: as duas com criticidade 2; a ambulância foi registrada primeiro (OC-001)
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 2);
            var bombeiro = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 2);

            // Act
            cenario.Corredor.IniciarTrecho(ambulancia);
            cenario.Corredor.IniciarTrecho(bombeiro);
            cenario.Avancar(2.0);

            // Assert: a ambulância fica com o verde, e o conflito vai uma vez só para o log
            Assert.Equal(Luz.Verde, cenario.LuzDe("C13", Eixo.LO));
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C13", Eixo.NS));
            Assert.Equal(1, cenario.QuantosLogsCom("RN12"));
            Assert.True(cenario.LogTem("Conflito em C13: AMB-01 (Leste-Oeste) passa antes de BOM-01 (Norte-Sul), mesma criticidade (2); OC-001 foi registrada primeiro."));
        }

        [Fact(DisplayName = "RN13 · Sem caminho possível, a viatura é avisada e aguarda 1 s, sem travar")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void IniciarTrecho_DeveMarcarSemRotaEAvisar_QuandoNaoHaCaminho()
        {
            // Arrange: os três vizinhos de C15 em falha
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C10", "C14", "C20");
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act: primeira tentativa
            var resultado = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: fica sem rota, tenta de novo em 1 s e o sistema avisa
            Assert.Equal(ResultadoTrecho.SemCaminho, resultado);
            Assert.True(ambulancia.SemRota);
            Assert.Equal(1.0, ambulancia.ProximaTentativaSeg);
            Assert.True(cenario.NenhumCruzamentoReservado());
            Assert.Equal(1, cenario.QuantosLogsCom("RNF03"));
        }

        [Fact(DisplayName = "RN13 · Com uma linha inteira de semáforos em falha, na nova tentativa a viatura passa com cautela")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RN05")]
        [Trait("Requisito", "RNF03")]
        public void IniciarTrecho_DevePassarPelaFalha_QuandoJaEsperouENaoHaDesvio()
        {
            // Arrange: a coluna do meio (C3, C8, C13, C18) toda em falha separa C11 de C15
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18");
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act: a primeira tentativa avisa e aguarda; a segunda é a nova tentativa depois de 1 s
            var primeira = cenario.Corredor.IniciarTrecho(ambulancia);
            var segunda = cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: na segunda, o corredor abre pelo menor caminho, passando só por C13 em falha
            Assert.Equal(ResultadoTrecho.SemCaminho, primeira);
            Assert.Equal(ResultadoTrecho.CorredorAberto, segunda);
            Assert.False(ambulancia.SemRota);
            Assert.Equal("C12 → C13 → C14 → C15", cenario.RotaComoTexto(ambulancia));
            Assert.True(cenario.LogTem("Sem desvio de C11 até C15: AMB-01 passa com cautela por C13 (semáforo em falha)."));
        }

        [Fact(DisplayName = "RN13 · O aviso de cautela cita só os cruzamentos do meio da rota, não o destino")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_NaoDeveCitarODestino_NoAvisoDeCautela()
        {
            // Arrange: a coluna do meio em falha e o próprio destino (C15) também em falha
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18", "C15");
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act: a primeira tentativa aguarda; a segunda passa com cautela
            cenario.Corredor.IniciarTrecho(ambulancia);
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: o aviso fala de C13, e não de C15
            Assert.True(cenario.LogTem("Sem desvio de C11 até C15: AMB-01 passa com cautela por C13 (semáforo em falha)."));
        }

        [Fact(DisplayName = "RN13 · O aviso de 'sem caminho' vai uma vez só ao log para o mesmo trecho")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "RNF03")]
        public void IniciarTrecho_DeveAvisarUmaVezSo_QuandoOMesmoTrechoFicaSemCaminhoDeNovo()
        {
            // Arrange: os três vizinhos de C15 em falha
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C10", "C14", "C20");
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act: sem caminho duas vezes seguidas, para o mesmo destino e o mesmo trecho
            cenario.Corredor.IniciarTrecho(ambulancia);
            ambulancia.SemRota = false;
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert: o aviso foi uma vez só
            Assert.Equal(1, cenario.QuantosLogsCom("RNF03"));
        }

        [Fact(DisplayName = "RN13 · Quem fica sem caminho perde a rota que tinha, para não seguir um trajeto antigo")]
        [Trait("Requisito", "RN13")]
        public void IniciarTrecho_DeveLimparARota_QuandoFicaSemCaminho()
        {
            // Arrange: a ambulância já tem a rota até C15
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);
            Assert.NotEmpty(ambulancia.Rota);

            // Act: a coluna do meio entra em falha e o trecho é refeito
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18");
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

        [Fact(DisplayName = "RN05 · Cada corredor aberto entra na contagem de quem recebeu prioridade")]
        [Trait("Requisito", "RN05")]
        [Trait("Requisito", "RN06")]
        public void IniciarTrecho_DeveContarUmCorredorAberto()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);

            // Act
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert
            Assert.Equal(1, cenario.Log.ObterContagem("RN05"));
        }

        [Fact(DisplayName = "RN06 · O aviso do corredor diz de qual trecho ele é (1: até o local; 2: até o hospital)")]
        [Trait("Requisito", "RN06")]
        [Trait("Requisito", "UC04")]
        public void IniciarTrecho_DeveInformarOTrecho_NoAvisoDoCorredor()
        {
            // Arrange: a ambulância está no trecho 2
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            ambulancia.Trecho = 2;

            // Act
            cenario.Corredor.IniciarTrecho(ambulancia);

            // Assert
            Assert.True(cenario.LogTem("Corredor verde aberto para AMB-01 (trecho 2, 4 cruzamentos): C12 → C13 → C14 → C15."));
        }

        [Fact(DisplayName = "RN06 · Se a ocorrência é onde a viatura já está, não há corredor para abrir")]
        [Trait("Requisito", "RN06")]
        public void IniciarTrecho_DeveDevolverJaNoDestino_SemReservarNada_QuandoViaturaEstaNoLocal()
        {
            // Arrange: viatura em C11, ocorrência em C11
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
            var bombeiro = cenario.ColocarEmEmergencia(IdsDasViaturas.BombeirosPatrulha, de: "C18", ate: "C3", criticidade: 1);
            cenario.Corredor.IniciarTrecho(ambulancia);
            cenario.Corredor.IniciarTrecho(bombeiro);

            // Act
            var liberados = cenario.Corredor.LiberarTodas(ambulancia);

            // Assert: saíram os 4 da ambulância; em C13 sobrou só o bombeiro
            Assert.Equal(new[] { "C12", "C13", "C14", "C15" }, liberados);
            Assert.Equal("nenhuma", cenario.ReservasComoTexto("C12"));
            Assert.Equal("BOM-01 (NS)", cenario.ReservasComoTexto("C13"));
        }
    }
}
