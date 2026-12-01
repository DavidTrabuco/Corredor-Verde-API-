using CorredorVerde.Domain;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Domain.Interfaces;

namespace CorredorVerde.Application.Service
{
    // UC01, UC06, UC07: a maquete avisa quando a viatura sai de um cruzamento e quando chega ao próximo.
    // RN09: atendimento no local e ida ao hospital. RN10: recalcula a rota quando a viatura sai dela.
    // RN11: bombeiros não vão ao hospital. A volta depois do serviço (RN15) fica no RetornoService.
    public class ViaturaService(Cidade cidade, IMalhaService malha, ISemaforoService semaforo, ICorredorService corredor,
        IRetornoService retorno, ILogEventosService log) : IViaturaService
    {
        private readonly Cidade _cidade = cidade;
        private readonly IMalhaService _malha = malha;
        private readonly ISemaforoService _semaforo = semaforo;
        private readonly ICorredorService _corredor = corredor;
        private readonly IRetornoService _retorno = retorno;
        private readonly ILogEventosService _log = log;

        // A viatura saiu de "de" e entrou na rua que vai até "para"
        public void Saida(string viaturaId, string de, string para)
        {
            lock (_cidade.Trava)
            {
                var v = Obter(viaturaId);
                _malha.ObterCruzamento(de);
                _malha.ObterCruzamento(para);
                if (_malha.DirecaoEntre(de, para) is null)
                    throw new ValidacaoException($"{de} e {para} não são vizinhos.");
                if (v.Modo == ModoViatura.Atendimento)
                    throw new ConflitoException($"{v.Id} está em atendimento.");

                v.Cruzamento = de;
                v.IndoPara = para;

                if (v.Modo == ModoViatura.Retorno)
                {
                    _retorno.Saida(v, para);
                    return;
                }

                if (v.Modo != ModoViatura.Emergencia)
                    return;

                // Estava sem caminho: tenta de novo a partir da rua nova
                if (v.SemRota)
                {
                    IniciarTrecho(v);
                    return;
                }

                // RN10: entrou numa rua que não é a da rota
                if (v.Rota.Count > 0 && v.Rota[0].Cruzamento != para)
                    RecalcularTrechoForaDaRota(v, de, para);
            }
        }

        // A viatura chegou ao centro do cruzamento. Não confere se ele é vizinho do anterior: se um sensor da maquete
        // perder um cruzamento, a API segue a viatura de onde ela está (fora da rota, a RN10 refaz o trecho).
        public void Chegada(string viaturaId, string cruzamento)
        {
            lock (_cidade.Trava)
            {
                var v = Obter(viaturaId);
                _malha.ObterCruzamento(cruzamento);

                v.Cruzamento = cruzamento;
                v.IndoPara = null;
                // A próxima espera neste cruzamento pode ir para o log de novo (RN07)
                _cidade.JaLogado.Remove(ChavesJaLogado.Espera(v.Id, cruzamento));

                if (v.Modo == ModoViatura.Retorno)
                {
                    _retorno.Chegada(v, cruzamento);
                    return;
                }

                if (v.Modo != ModoViatura.Emergencia)
                    return;

                if (v.Rota.Count > 0 && v.Rota[0].Cruzamento == cruzamento)
                {
                    // RN08: passou pelo cruzamento do corredor, ele volta ao ciclo normal
                    v.Rota.RemoveAt(0);
                    if (_semaforo.Liberar(_cidade.Cruzamentos[cruzamento], v.Id))
                    {
                        _log.Registrar([Tags.RN08, Tags.UC06],
                            $"{v.Id} passou por {cruzamento}: cruzamento liberado, volta ao ciclo normal.");
                    }
                }
                else if (cruzamento != v.Destino && !v.SemRota)
                {
                    // RN10: chegou a um cruzamento que não estava na rota
                    _log.Registrar([Tags.RN10, Tags.UC07],
                        $"{v.Id} chegou a {cruzamento}, fora da rota. Recalculando o trecho.",
                        TipoEvento.Alerta);
                    RefazerTrecho(v);
                }

                if (v.Modo == ModoViatura.Emergencia && cruzamento == v.Destino && v.Rota.Count == 0)
                    ChegouAoDestino(v);
            }
        }

        // Abre o corredor do trecho atual. Se a viatura já está no destino, começa o atendimento direto.
        public void IniciarTrecho(Viatura viatura)
        {
            lock (_cidade.Trava)
            {
                if (_corredor.IniciarTrecho(viatura) == ResultadoTrecho.JaNoDestino)
                    ChegouAoDestino(viatura);
            }
        }

        // Para quem ficou sem caminho ou teve o caminho bloqueado por uma falha (RN13): na emergência, solta o corredor
        // e abre de novo; voltando para a base, só refaz a volta. Nos outros modos não há rota a refazer.
        public void RefazerRota(Viatura viatura)
        {
            lock (_cidade.Trava)
            {
                if (viatura.Modo == ModoViatura.Emergencia)
                    RefazerTrecho(viatura);
                else if (viatura.Modo == ModoViatura.Retorno)
                    _retorno.IniciarRetorno(viatura);
            }
        }

        // RN09: no local, 4 s de atendimento. No hospital (trecho 2), a ocorrência é encerrada.
        public void ChegouAoDestino(Viatura viatura)
        {
            lock (_cidade.Trava)
            {
                var oc = viatura.Ocorrencia
                    ?? throw new InvalidOperationException($"{viatura.Id} chegou ao destino sem ocorrência.");

                // Chegou: a rota acabou e a marca de "sem caminho" também (senão o trecho 2 pularia o aviso e a espera da RN13)
                _corredor.LiberarTodas(viatura);
                viatura.LimparRota();

                if (viatura.Trecho == Viatura.TrechoAteOLocal)
                {
                    viatura.Modo = ModoViatura.Atendimento;
                    viatura.AtendimentoAteSeg = _cidade.TempoSeg + _cidade.Config.AtendimentoSeg;
                    oc.Status = StatusOcorrencia.EmAtendimento;
                    _log.Registrar([Tags.RN09, Tags.UC05],
                        $"{viatura.Id} chegou ao local de {oc.Id} ({oc.Cruzamento}). Atendimento de {_cidade.Config.AtendimentoSeg} s.");
                    return;
                }

                oc.Status = StatusOcorrencia.Encerrada;
                oc.EncerradaEmSeg = _cidade.TempoSeg;
                var hospital = oc.Hospital;
                var lugar = hospital is null ? viatura.Cruzamento : $"{hospital.Nome} ({hospital.Cruzamento})";
                _log.Registrar([Tags.RN09, Tags.UC05],
                    $"{viatura.Id} chegou ao {lugar}. {oc.Id} encerrada.");
                _retorno.TerminarServico(viatura);
            }
        }

        // Fim dos 4 s no local: bombeiros encerram ali (RN11); a ambulância segue ao hospital mais próximo (RN09, RN04)
        public void FimDoAtendimento(Viatura viatura)
        {
            lock (_cidade.Trava)
            {
                var oc = viatura.Ocorrencia
                    ?? throw new InvalidOperationException($"{viatura.Id} terminou um atendimento sem ocorrência.");

                if (viatura.Tipo != TipoViatura.Ambulancia)
                {
                    EncerrarNoLocal(viatura, oc, [Tags.RN11, Tags.UC05],
                        $"{viatura.Id} encerrou {oc.Id} no local. Bombeiros não seguem ao hospital.");
                    return;
                }

                // Recalcula: pode ter surgido uma falha no caminho desde o registro
                var hospital = _malha.HospitalMaisProximo(oc.Cruzamento) ?? oc.Hospital ?? _cidade.Hospitais.FirstOrDefault();
                if (hospital is null)
                {
                    EncerrarNoLocal(viatura, oc, [Tags.RN09, Tags.UC05],
                        $"{viatura.Id} encerrou {oc.Id} no local: não há hospital configurado.");
                    return;
                }

                oc.Hospital = hospital;
                oc.Status = StatusOcorrencia.ACaminhoHospital;
                viatura.Modo = ModoViatura.Emergencia;
                viatura.Trecho = Viatura.TrechoAteOHospital;
                viatura.Destino = hospital.Cruzamento;
                viatura.Previsao = [];
                viatura.AtendimentoAteSeg = null;

                _log.Registrar([Tags.RN09, Tags.RN04, Tags.UC05],
                    $"Atendimento de {oc.Id} concluído. {viatura.Id} segue ao {hospital.Nome}, o hospital mais próximo.");
                IniciarTrecho(viatura);
            }
        }

        private Viatura Obter(string id) =>
            _cidade.Viaturas.TryGetValue(id, out var viatura)
                ? viatura
                : throw new NaoEncontradoException($"Viatura {id} não existe.");

        // RN10: a viatura entrou numa rua fora da rota. Refaz o trecho e avisa quais cruzamentos saíram do trajeto.
        private void RecalcularTrechoForaDaRota(Viatura v, string de, string para)
        {
            List<string> antes = [.. v.Rota.Select(r => r.Cruzamento)];
            _log.Registrar([Tags.RN10, Tags.UC07],
                $"{v.Id} saiu da rota em {de} (foi para {para}, a rota pedia {antes[0]}). Recalculando o trecho.",
                TipoEvento.Alerta);

            RefazerTrecho(v);

            var depois = v.Rota.Select(r => r.Cruzamento).ToHashSet();
            var soltos = antes.Where(c => !depois.Contains(c)).ToList();
            if (soltos.Count > 0)
            {
                _log.Registrar([Tags.RN10, Tags.RN08],
                    $"Saíram do trajeto e voltaram ao ciclo normal: {string.Join(", ", soltos)}.");
            }
        }

        // RN10: solta os cruzamentos reservados e abre o corredor de novo a partir de onde a viatura está
        private void RefazerTrecho(Viatura v)
        {
            _corredor.LiberarTodas(v);
            IniciarTrecho(v);
        }

        private void EncerrarNoLocal(Viatura viatura, Ocorrencia oc, string[] tags, string mensagem)
        {
            oc.Status = StatusOcorrencia.Encerrada;
            oc.EncerradaEmSeg = _cidade.TempoSeg;
            _log.Registrar(tags, mensagem);
            _retorno.TerminarServico(viatura);
        }
    }
}
