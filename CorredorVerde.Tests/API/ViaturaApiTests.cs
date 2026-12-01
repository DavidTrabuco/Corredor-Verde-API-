using System.Net;
using System.Net.Http.Json;
using CorredorVerde.Application.DTO.Response;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;
using Xunit.Sdk;

namespace CorredorVerde.Tests.API
{
    // Uma emergência pela API, como a maquete faz: registra, lê o estado e avisa cada chegada.
    // O relógio é o único atalho (na API de verdade ele anda sozinho). Cada teste confere uma etapa do caminho.
    public class ViaturaApiTests
    {
        // Uma rota da malha de teste tem no máximo uns 10 cruzamentos; passar disso é sinal de que a viatura travou
        private const int LimiteDeChegadas = 20;

        [Fact(DisplayName = "UC05 · Pela API, ao chegar ao local a ambulância começa os 4 s de atendimento")]
        [Trait("Requisito", "UC05")]
        [Trait("Requisito", "RN09")]
        public async Task Chegadas_DevemComecarOAtendimento_QuandoAAmbulanciaChegaAoLocal()
        {
            // Arrange: emergência em C15 para a AMB-01
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            await ApiFactory.RegistrarEmergencia(clienteHttp, TipoViatura.Ambulancia, "C15", 1);

            // Act: a maquete avisa cada chegada até o local
            var noLocal = await AvisarChegadasAteTerminarOTrecho(clienteHttp, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert
            Assert.Equal(ModoViatura.Atendimento, noLocal.Modo);
            Assert.Equal(TemposDeTeste.AtendimentoSeg, noLocal.AtendimentoRestanteSeg, precision: 1);
            Assert.Equal(StatusOcorrencia.EmAtendimento, Assert.Single((await ApiFactory.LerEstado(clienteHttp)).Ocorrencias).Status);
        }

        [Fact(DisplayName = "RN09 · Pela API, terminado o atendimento a ambulância segue ao hospital mais próximo")]
        [Trait("Requisito", "RN09")]
        [Trait("Requisito", "RN04")]
        public async Task Relogio_DeveMandarAAmbulanciaAoHospital_QuandoOAtendimentoAcaba()
        {
            // Arrange: a AMB-01 já chegou ao local da emergência em C15
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            await ApiFactory.RegistrarEmergencia(clienteHttp, TipoViatura.Ambulancia, "C15", 1);
            await AvisarChegadasAteTerminarOTrecho(clienteHttp, IdsDasViaturas.AmbulanciaPatrulha);

            // Act: passam os 4 s de atendimento
            api.Avancar(TemposDeTeste.AtendimentoSeg + TemposDeTeste.FolgaSeg);

            // Assert: segue no trecho 2, para o Hospital Sul, e a previsão tracejada sai do mapa (agora é a rota de verdade)
            var ambulancia = ApiFactory.ViaturaDe(await ApiFactory.LerEstado(clienteHttp), IdsDasViaturas.AmbulanciaPatrulha);
            Assert.Equal(ModoViatura.Emergencia, ambulancia.Modo);
            Assert.Equal(Viatura.TrechoAteOHospital, ambulancia.Trecho);
            Assert.Equal(LugaresDeTeste.HospitalSul, ambulancia.Destino);
            Assert.Equal(LugaresDeTeste.NomeDoHospitalSul, ambulancia.Hospital);
            Assert.Empty(ambulancia.Previsao);
        }

        [Fact(DisplayName = "UC05 · Pela API, ao chegar ao hospital a ocorrência é encerrada e nenhum cruzamento fica reservado")]
        [Trait("Requisito", "UC05")]
        [Trait("Requisito", "RN08")]
        [Trait("Requisito", "RN09")]
        public async Task Chegadas_DevemEncerrarAOcorrencia_QuandoAAmbulanciaChegaAoHospital()
        {
            // Arrange: a AMB-01 já atendeu em C15 e está a caminho do hospital
            using var api = new ApiFactory();
            var clienteHttp = api.CreateClient();
            await ApiFactory.RegistrarEmergencia(clienteHttp, TipoViatura.Ambulancia, "C15", 1);
            await AvisarChegadasAteTerminarOTrecho(clienteHttp, IdsDasViaturas.AmbulanciaPatrulha);
            api.Avancar(TemposDeTeste.AtendimentoSeg + TemposDeTeste.FolgaSeg);

            // Act: a maquete avisa cada chegada até o hospital
            var noHospital = await AvisarChegadasAteTerminarOTrecho(clienteHttp, IdsDasViaturas.AmbulanciaPatrulha);

            // Assert: ocorrência encerrada, ambulância de volta à patrulha e nenhum cruzamento com reserva
            Assert.Equal(ModoViatura.Patrulha, noHospital.Modo);
            var estado = await ApiFactory.LerEstado(clienteHttp);
            Assert.Equal(StatusOcorrencia.Encerrada, Assert.Single(estado.Ocorrencias).Status);
            Assert.All(estado.Semaforos, semaforo => Assert.Empty(semaforo.Reservas));
        }

        // Faz o papel da maquete: lê o estado, vê o próximo cruzamento da rota e avisa a chegada, até a viatura sair da emergência.
        // O número de chegadas é limitado: se algo travar, o teste falha com uma mensagem clara em vez de rodar para sempre.
        private static async Task<ViaturaResponse> AvisarChegadasAteTerminarOTrecho(HttpClient clienteHttp, string idDaViatura)
        {
            for (var chegada = 1; chegada <= LimiteDeChegadas; chegada++)
            {
                var viatura = ApiFactory.ViaturaDe(await ApiFactory.LerEstado(clienteHttp), idDaViatura);
                if (viatura.Modo != ModoViatura.Emergencia)
                    return viatura;
                if (viatura.Rota.Count == 0)
                    throw new XunitException($"{idDaViatura} está em emergência, mas sem rota para seguir.");

                var respostaDaChegada = await clienteHttp.PostAsJsonAsync(RotasDaApi.Chegada(idDaViatura), new { cruzamento = viatura.Rota[0].Cruzamento });
                Assert.Equal(HttpStatusCode.NoContent, respostaDaChegada.StatusCode);
            }

            throw new XunitException($"{idDaViatura} não terminou o trecho depois de {LimiteDeChegadas} chegadas avisadas.");
        }
    }
}
