using CorredorVerde.Domain;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Domain.Interfaces;

namespace CorredorVerde.Application.Service
{
    // UC03: registrar emergência. RN04: a ambulância tem dois trechos (local e hospital mais próximo).
    // RN15: vai a viatura livre do tipo pedido mais perto do local; em empate, a da patrulha.
    public class OcorrenciaService(Cidade cidade, IMalhaService malha, IViaturaService viatura, ILogEventosService log) : IOcorrenciaService
    {
        // RNF04: a criticidade vai de 1 (mais grave) a 3 (menos grave)
        private const int CriticidadeMinima = 1;
        private const int CriticidadeMaxima = 3;

        // Distância de quem não tem caminho até o local (fica por último na escolha)
        private const int SemCaminho = int.MaxValue;

        private readonly Cidade _cidade = cidade;
        private readonly IMalhaService _malha = malha;
        private readonly IViaturaService _viatura = viatura;
        private readonly ILogEventosService _log = log;

        public Ocorrencia Registrar(string? tipo, string? cruzamento, int? criticidade)
        {
            lock (_cidade.Trava)
            {
                // RNF04: valida tudo antes de mexer na cidade
                var pedido = ValidarPedido(tipo, cruzamento, criticidade);

                var viatura = EscolherViatura(pedido);
                var ocorrencia = CriarOcorrencia(pedido, viatura);
                DefinirTrechos(ocorrencia, viatura);

                // RN06: abre o corredor do trecho 1
                _viatura.IniciarTrecho(viatura);
                return ocorrencia;
            }
        }

        // RNF04: confere o tipo, o cruzamento e a criticidade, nessa ordem, sem mexer na cidade
        private Pedido ValidarPedido(string? tipo, string? cruzamento, int? criticidade)
        {
            var tipoViatura = LerTipo(tipo);
            var local = _malha.ObterCruzamento(cruzamento).Id;
            if (criticidade is null || criticidade < CriticidadeMinima || criticidade > CriticidadeMaxima)
            {
                var aceitas = Enumerable.Range(CriticidadeMinima, CriticidadeMaxima - CriticidadeMinima + 1).Select(c => c.ToString());
                throw new ValidacaoException($"Criticidade {criticidade} inválida: use {TextoDoLog.ListarComOu(aceitas)}.");
            }

            return new Pedido(tipoViatura, local, criticidade.Value);
        }

        // RN15: a primeira da lista é a escolhida; as outras aparecem no log para explicar a escolha
        private Viatura EscolherViatura(Pedido pedido)
        {
            var candidatas = OrdenarCandidatas(pedido.Tipo, pedido.Local);
            if (candidatas.Count == 0)
                throw new ConflitoException(MensagemSemViaturaLivre(pedido.Tipo));

            var escolhida = candidatas[0];
            var v = escolhida.Viatura;
            var outras = string.Join(", ", candidatas.Skip(1).Select(c => $"{c.Viatura.Id} {DistanciaDaOutra(c.Distancia)}"));
            var origemDaViatura = v.Modo == ModoViatura.Reserva ? ", sai da reserva"
                : v.Modo == ModoViatura.Retorno ? ", estava voltando à base"
                : "";
            _log.Registrar([Tags.RN15, Tags.UC03],
                $"{v.Id} é a viatura livre mais perto de {pedido.Local} ({Quarteiroes(escolhida.Distancia)}{(outras.Length > 0 ? "; " + outras : "")}){origemDaViatura}.");

            return v;
        }

        // Cria a ocorrência e põe a viatura a caminho do local (trecho 1)
        private Ocorrencia CriarOcorrencia(Pedido pedido, Viatura v)
        {
            // Quem voltava para a base ou estava sem caminho começa do zero: a rota de volta é trocada pela do trecho 1 em IniciarTrecho
            v.SemRota = false;

            _cidade.SeqOcorrencia++;
            var oc = new Ocorrencia
            {
                Id = "OC-" + _cidade.SeqOcorrencia.ToString("D3"),
                Cruzamento = pedido.Local,
                Criticidade = pedido.Criticidade,
                Tipo = pedido.Tipo,
                ViaturaId = v.Id,
                Ordem = _cidade.SeqOcorrencia,
                Status = StatusOcorrencia.ACaminho,
                RegistradaEmSeg = _cidade.TempoSeg
            };
            _cidade.Ocorrencias.Add(oc);

            v.Modo = ModoViatura.Emergencia;
            v.Ocorrencia = oc;
            v.Trecho = Viatura.TrechoAteOLocal;
            v.Destino = pedido.Local;

            return oc;
        }

        // RN04: a ambulância tem dois trechos (local e hospital). RN11: os bombeiros vão só até o local.
        private void DefinirTrechos(Ocorrencia oc, Viatura v)
        {
            var local = oc.Cruzamento;
            v.Previsao = [];

            if (v.Tipo != TipoViatura.Ambulancia)
            {
                _log.Registrar([Tags.UC03, Tags.RN11],
                    $"{oc.Id} registrada em {local} (criticidade {oc.Criticidade}) para {v.Id}. Bombeiros vão só até o local.");
                return;
            }

            // Já calcula o hospital para mostrar o trecho 2 previsto (linha tracejada na maquete)
            oc.Hospital = _malha.HospitalMaisProximo(local);
            var trecho2 = oc.Hospital is null ? null
                : _malha.MenorCaminho(local, oc.Hospital.Cruzamento)
                  ?? _malha.MenorCaminho(local, oc.Hospital.Cruzamento, passarPelasFalhas: true);
            if (trecho2 is not null)
            {
                v.Previsao.Add(local);
                v.Previsao.AddRange(trecho2);
            }

            _log.Registrar([Tags.UC03, Tags.RN04],
                $"{oc.Id} registrada em {local} (criticidade {oc.Criticidade}) para {v.Id}. Trechos: {v.IndoPara ?? v.Cruzamento} → {local} → {oc.Hospital?.Nome ?? "sem hospital alcançável"}.");
        }

        // RN15: livres = patrulhando, de reserva ou voltando para a base.
        // Ordem: menos quarteirões; em empate, a da patrulha; depois o ID.
        private List<Candidata> OrdenarCandidatas(TipoViatura tipo, string destino)
        {
            var candidatas = new List<Candidata>();
            foreach (var v in _cidade.Viaturas.Values)
            {
                if (v.Tipo != tipo)
                    continue;
                if (v.Modo != ModoViatura.Patrulha && v.Modo != ModoViatura.Reserva && v.Modo != ModoViatura.Retorno)
                    continue;

                // Andando numa rua, conta a partir do cruzamento à frente, mais o quarteirão que falta
                var origem = v.IndoPara ?? v.Cruzamento;
                var caminho = _malha.MenorCaminho(origem, destino);
                var distancia = caminho is null ? SemCaminho : caminho.Count + (v.IndoPara is null ? 0 : 1);
                candidatas.Add(new Candidata(v, distancia));
            }

            return [.. candidatas
                .OrderBy(c => c.Distancia)
                .ThenBy(c => c.Viatura.Papel == PapelViatura.Patrulha ? 0 : 1)
                .ThenBy(c => c.Viatura.Id, StringComparer.Ordinal)];
        }

        private static TipoViatura LerTipo(string? tipo)
        {
            foreach (var nome in Enum.GetNames<TipoViatura>())
            {
                if (string.Equals(nome, tipo, StringComparison.OrdinalIgnoreCase))
                    return Enum.Parse<TipoViatura>(nome);
            }
            throw new ValidacaoException($"Tipo de viatura {tipo} inválido: use {TextoDoLog.ListarComOu(Enum.GetNames<TipoViatura>())}.");
        }

        private string MensagemSemViaturaLivre(TipoViatura tipo)
        {
            var nomes = _cidade.Viaturas.Values.Where(v => v.Tipo == tipo).Select(v => v.Id).ToList();
            if (nomes.Count == 0)
                return $"Não há viatura do tipo {tipo} na configuração.";
            if (nomes.Count == 1)
                return $"{nomes[0]} está ocupada. Espere ela terminar.";
            return $"{TextoDoLog.ListarComE(nomes)} estão ocupadas. Espere uma delas terminar.";
        }

        private static string Quarteiroes(int n) =>
            n == SemCaminho ? "sem caminho" : $"{n} {(n == 1 ? "quarteirão" : "quarteirões")}";

        // Texto que vem depois do id da viatura: "a 4 quarteirões" ou "sem caminho"
        private static string DistanciaDaOutra(int n) =>
            n == SemCaminho ? Quarteiroes(n) : $"a {Quarteiroes(n)}";

        private record Candidata(Viatura Viatura, int Distancia);

        // O que o pedido de emergência traz, já conferido
        private record Pedido(TipoViatura Tipo, string Local, int Criticidade);
    }
}
