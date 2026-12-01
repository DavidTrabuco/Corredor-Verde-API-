using CorredorVerde.Domain.Enums;

namespace CorredorVerde.Application.Service
{
    // Preposições usadas antes do nome de uma base ("chegou à Base do SAMU", "volta para o Quartel")
    internal enum Preposicao
    {
        A,
        Para,
        Em
    }

    // Pedaços de frase em português que mais de um service monta para o log e para as mensagens de erro
    internal static class TextoDoLog
    {
        // "A", "A e B", "A, B e C"
        public static string ListarComE(IEnumerable<string> itens) => Listar(itens, "e");

        // "A", "A ou B", "A, B ou C"
        public static string ListarComOu(IEnumerable<string> itens) => Listar(itens, "ou");

        // "à Base do SAMU", "ao Quartel dos Bombeiros", "para a Base do SAMU", "no Quartel dos Bombeiros"...
        // O artigo sai do nome: só "Quartel" é masculino entre as bases da configuração.
        public static string ComPreposicao(Preposicao preposicao, string nome)
        {
            var masculino = nome.StartsWith("Quartel", StringComparison.OrdinalIgnoreCase);
            var forma = preposicao switch
            {
                Preposicao.A => masculino ? "ao" : "à",
                Preposicao.Para => masculino ? "para o" : "para a",
                _ => masculino ? "no" : "na"
            };
            return $"{forma} {nome}";
        }

        public static string NomeDoEixo(Eixo eixo) => eixo == Eixo.NS ? "Norte-Sul" : "Leste-Oeste";

        private static string Listar(IEnumerable<string> itens, string conjuncao)
        {
            var lista = itens.ToList();
            if (lista.Count <= 1)
                return string.Concat(lista);
            return $"{string.Join(", ", lista[..^1])} {conjuncao} {lista[^1]}";
        }
    }
}
