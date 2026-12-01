using CorredorVerde.Domain;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Interfaces;

namespace CorredorVerde.Application.Service
{
    // RN15: depois do serviço, a viatura de reserva volta para a base pelo menor caminho, sem corredor verde,
    // e a de patrulha volta a patrulhar dali mesmo. RN13: sem caminho de volta, espera 1 s e passa com cautela pelas falhas.
    public class RetornoService(Cidade cidade, IMalhaService malha, ILogEventosService log) : IRetornoService
    {
        private readonly Cidade _cidade = cidade;
        private readonly IMalhaService _malha = malha;
        private readonly ILogEventosService _log = log;

        public void TerminarServico(Viatura viatura)
        {
            lock (_cidade.Trava)
            {
                if (viatura.Papel == PapelViatura.Reserva)
                {
                    _log.Registrar([Tags.RN15, Tags.UC05],
                        $"{viatura.Id} é de reserva: terminou o serviço e volta {NomeDaBase(viatura, Preposicao.Para)}, sem corredor verde.");
                    IniciarRetorno(viatura);
                    return;
                }

                VoltarAPatrulha(viatura);
                _log.Registrar([Tags.RN15, Tags.UC05],
                    $"{viatura.Id} terminou o serviço e volta a patrulhar a partir de {viatura.IndoPara ?? viatura.Cruzamento}.");
            }
        }

        // Volta pelo menor caminho, sem reservar cruzamentos. Quem já está parado na base fica de reserva na hora.
        public void IniciarRetorno(Viatura viatura)
        {
            lock (_cidade.Trava)
            {
                viatura.Modo = ModoViatura.Retorno;
                viatura.EncerrarOcorrencia();
                viatura.Destino = viatura.Base;

                if (viatura.IndoPara is null && viatura.Cruzamento == viatura.Base)
                {
                    ChegouNaBase(viatura);
                    return;
                }

                var origem = viatura.IndoPara ?? viatura.Cruzamento;
                var caminho = _malha.MenorCaminho(origem, viatura.Base);
                // RN13: já esperou 1 s sem desvio, então volta passando com cautela pelos cruzamentos em falha
                if (caminho is null && viatura.SemRota)
                    caminho = _malha.MenorCaminho(origem, viatura.Base, passarPelasFalhas: true);
                if (caminho is null)
                {
                    // O temporizador tenta de novo em 1 s
                    viatura.SemRota = true;
                    viatura.Rota = [];
                    viatura.ProximaTentativaSeg = _cidade.TempoSeg + Viatura.EsperaParaNovaTentativaSeg;
                    return;
                }

                viatura.SemRota = false;
                viatura.Rota = _malha.MontarRotaDaViatura(viatura, caminho);
            }
        }

        // A viatura entrou numa rua: se não é a da rota (ou estava sem caminho), só refaz a volta, porque não há corredor para liberar
        public void Saida(Viatura viatura, string para)
        {
            lock (_cidade.Trava)
            {
                if (viatura.SemRota || (viatura.Rota.Count > 0 && viatura.Rota[0].Cruzamento != para))
                    IniciarRetorno(viatura);
            }
        }

        // Na base, fica de reserva; no próximo cruzamento da rota, ele sai da rota; fora da rota (ou sem caminho), refaz a volta dali
        public void Chegada(Viatura viatura, string cruzamento)
        {
            lock (_cidade.Trava)
            {
                if (cruzamento == viatura.Base)
                {
                    ChegouNaBase(viatura);
                    return;
                }

                if (viatura.Rota.Count > 0 && viatura.Rota[0].Cruzamento == cruzamento)
                    viatura.Rota.RemoveAt(0);
                else
                    IniciarRetorno(viatura);
            }
        }

        // Só a viatura de reserva volta para a base (a de patrulha volta a patrulhar onde terminou o serviço)
        private void ChegouNaBase(Viatura viatura)
        {
            viatura.LimparRota();
            viatura.Destino = null;
            viatura.Modo = ModoViatura.Reserva;
            _log.Registrar([Tags.RN15], $"{viatura.Id} chegou {NomeDaBase(viatura, Preposicao.A)} e ficou de reserva.");
        }

        // A rota já chega vazia: o ChegouAoDestino apaga a rota e a marca de "sem caminho" quando a viatura chega
        private static void VoltarAPatrulha(Viatura viatura)
        {
            viatura.Modo = ModoViatura.Patrulha;
            viatura.EncerrarOcorrencia();
            viatura.Destino = null;
        }

        private string NomeDaBase(Viatura viatura, Preposicao preposicao)
        {
            var nome = _cidade.Bases.FirstOrDefault(b => b.Cruzamento == viatura.Base)?.Nome ?? $"base {viatura.Base}";
            return TextoDoLog.ComPreposicao(preposicao, nome);
        }
    }
}
