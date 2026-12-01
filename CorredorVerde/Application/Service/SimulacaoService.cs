using CorredorVerde.Domain;
using CorredorVerde.Application.DTO.Response;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Application.Interfaces;
using CorredorVerde.Domain.Interfaces;
using CorredorVerde.Domain.Options;
using Microsoft.Extensions.Options;

namespace CorredorVerde.Application.Service
{
    // Leituras para a maquete (polling), pausa, velocidade e reinício da simulação
    public class SimulacaoService(Cidade cidade, ISemaforoService semaforo, ILogEventosService log, IOptions<SimulacaoOptions> opcoes) : ISimulacaoService
    {
        private static readonly int[] VelocidadesAceitas = [1, 2, 4];

        private readonly Cidade _cidade = cidade;
        private readonly ISemaforoService _semaforo = semaforo;
        private readonly ILogEventosService _log = log;
        private readonly SimulacaoOptions _opcoes = opcoes.Value;

        public MalhaResponse Malha()
        {
            lock (_cidade.Trava)
            {
                return MalhaResponse.De(_cidade);
            }
        }

        public EstadoResponse Estado()
        {
            lock (_cidade.Trava)
            {
                return new EstadoResponse
                {
                    TempoSeg = Math.Round(_cidade.TempoSeg, 2),
                    Pausado = _cidade.Pausado,
                    Velocidade = _cidade.Velocidade,
                    Semaforos = Semaforos(),
                    Viaturas = Viaturas(),
                    Ocorrencias = Ocorrencias()
                };
            }
        }

        public List<SemaforoResponse> Semaforos()
        {
            lock (_cidade.Trava)
            {
                return [.. _cidade.Cruzamentos.Values
                    .Select(c => SemaforoResponse.De(
                        c,
                        _semaforo.Luz(c.Id, Eixo.NS),
                        _semaforo.Luz(c.Id, Eixo.LO),
                        _semaforo.Vencedor(c)?.ViaturaId))];
            }
        }

        public List<ViaturaResponse> Viaturas()
        {
            lock (_cidade.Trava)
            {
                return [.. _cidade.Viaturas.Values.Select(v => ViaturaResponse.De(v, _cidade.TempoSeg))];
            }
        }

        public List<OcorrenciaResponse> Ocorrencias()
        {
            lock (_cidade.Trava)
            {
                return [.. _cidade.Ocorrencias.Select(OcorrenciaResponse.De)];
            }
        }

        // Botões Pausar e Velocidade. O que vier null fica como está.
        public void Controlar(bool? pausado, int? velocidade)
        {
            lock (_cidade.Trava)
            {
                // "1, 2 ou 4": a mensagem sai da própria lista de velocidades aceitas, para nunca ficar diferente dela
                if (velocidade.HasValue && !VelocidadesAceitas.Contains(velocidade.Value))
                    throw new ValidacaoException(
                        $"Velocidade {velocidade} inválida: use {TextoDoLog.ListarComOu(VelocidadesAceitas.Select(v => v.ToString()))}.");

                if (pausado.HasValue)
                    _cidade.Pausado = pausado.Value;
                if (velocidade.HasValue)
                    _cidade.Velocidade = velocidade.Value;
            }
        }

        // Volta tudo ao início: semáforos, viaturas nas bases, sem ocorrências e com o log zerado
        public void Reiniciar()
        {
            lock (_cidade.Trava)
            {
                var avisos = _cidade.Reiniciar(_opcoes);
                _log.Registrar([], MensagemPronta(), TipoEvento.Info);

                // RNF12: o que a configuração pediu e não coube na malha aparece no log, em vez de sumir em silêncio
                foreach (var aviso in avisos)
                    _log.Registrar([Tags.RNF12], aviso, TipoEvento.Alerta);
            }
        }

        // Ex.: "Simulação pronta: AMB-01 e BOM-01 patrulhando; AMB-02 e BOM-02 de reserva na Base do SAMU (C11) e no Quartel dos Bombeiros (C20)."
        private string MensagemPronta()
        {
            var viaturas = _cidade.Viaturas.Values.ToList();
            var patrulha = viaturas.Where(v => v.Papel == PapelViatura.Patrulha).Select(v => v.Id).ToList();
            var reserva = viaturas.Where(v => v.Papel == PapelViatura.Reserva).ToList();

            var partes = new List<string>();
            if (patrulha.Count > 0)
                partes.Add($"{TextoDoLog.ListarComE(patrulha)} patrulhando");

            if (reserva.Count > 0)
            {
                var locais = reserva
                    .Select(v => v.Base)
                    .Distinct()
                    .Select(cruzamento =>
                    {
                        var nome = _cidade.Bases.FirstOrDefault(b => b.Cruzamento == cruzamento)?.Nome ?? $"base {cruzamento}";
                        return $"{TextoDoLog.ComPreposicao(Preposicao.Em, nome)} ({cruzamento})";
                    });
                partes.Add($"{TextoDoLog.ListarComE(reserva.Select(v => v.Id))} de reserva {TextoDoLog.ListarComE(locais)}");
            }

            return partes.Count == 0
                ? "Simulação pronta."
                : $"Simulação pronta: {string.Join("; ", partes)}.";
        }
    }
}
