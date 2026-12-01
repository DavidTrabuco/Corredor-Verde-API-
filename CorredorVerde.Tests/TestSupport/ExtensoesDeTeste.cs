using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;

namespace CorredorVerde.Tests.TestSupport
{
    // Atalhos para ler o resultado direto das entidades, sem montar texto (e sem LINQ dentro dos testes)
    public static class ExtensoesDeTeste
    {
        // Os cruzamentos da rota, em ordem
        public static List<string> Cruzamentos(this IEnumerable<PassoRota> rota) => [.. rota.Select(passo => passo.Cruzamento)];

        // O eixo em que a viatura chega a cada cruzamento da rota, em ordem
        public static List<Eixo> Eixos(this IEnumerable<PassoRota> rota) => [.. rota.Select(passo => passo.Eixo)];

        // Os números dos eventos do log, em ordem
        public static List<int> Numeros(this IEnumerable<EventoLog> eventos) => [.. eventos.Select(evento => evento.Seq)];

        // A ocorrência que a viatura está atendendo (falha o teste se ela não tiver nenhuma)
        public static Ocorrencia OcorrenciaAtual(this Viatura viatura) =>
            viatura.Ocorrencia ?? throw new InvalidOperationException($"{viatura.Id} não tem ocorrência.");
    }
}
