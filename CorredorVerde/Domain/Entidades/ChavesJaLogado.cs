namespace CorredorVerde.Domain.Entidades
{
    // Chaves do conjunto Cidade.JaLogado: cada aviso que só pode ir uma vez para o log tem a sua.
    // Quem grava e quem apaga a chave usa o mesmo método, para as duas pontas nunca ficarem diferentes.
    public static class ChavesJaLogado
    {
        // RN07: a espera de uma viatura num cruzamento (apagada quando ela chega ao cruzamento)
        public static string Espera(string viaturaId, string cruzamentoId) => $"espera:{viaturaId}:{cruzamentoId}";

        // RN13: o aviso de "sem caminho" por viatura, destino e trecho
        public static string SemRota(string viaturaId, string destino, int trecho) => $"semrota:{viaturaId}:{destino}:{trecho}";

        // RN12: o conflito entre dois corredores em um cruzamento
        public static string Conflito(string cruzamentoId, string vencedoraOcorrenciaId, string perdedoraOcorrenciaId) =>
            $"conflito:{cruzamentoId}:{vencedoraOcorrenciaId}:{perdedoraOcorrenciaId}";
    }
}