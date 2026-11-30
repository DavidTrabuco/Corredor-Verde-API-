namespace CorredorVerde.Domain
{
    // As tags do log de eventos: cada uma é o código de um requisito (RNxx, RNFxx, UCxx) ou "API".
    // Usar estas constantes evita um erro de digitação trocar a tag em silêncio e deixa achar todo o uso de um requisito.
    public static class Tags
    {
        // Origem do evento: a camada da API (validação e erros HTTP)
        public const string API = "API";

        // Regras de negócio
        public const string RN01 = "RN01";
        public const string RN02 = "RN02";
        public const string RN03 = "RN03";
        public const string RN04 = "RN04";
        public const string RN05 = "RN05";
        public const string RN06 = "RN06";
        public const string RN07 = "RN07";
        public const string RN08 = "RN08";
        public const string RN09 = "RN09";
        public const string RN10 = "RN10";
        public const string RN11 = "RN11";
        public const string RN12 = "RN12";
        public const string RN13 = "RN13";
        public const string RN14 = "RN14";
        public const string RN15 = "RN15";

        // Requisitos não funcionais
        public const string RNF03 = "RNF03";
        public const string RNF04 = "RNF04";
        public const string RNF05 = "RNF05";
        public const string RNF12 = "RNF12";

        // Casos de uso
        public const string UC01 = "UC01";
        public const string UC02 = "UC02";
        public const string UC03 = "UC03";
        public const string UC04 = "UC04";
        public const string UC05 = "UC05";
        public const string UC06 = "UC06";
        public const string UC07 = "UC07";
        public const string UC08 = "UC08";
        public const string UC09 = "UC09";
    }
}
