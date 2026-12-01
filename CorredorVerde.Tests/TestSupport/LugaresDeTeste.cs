namespace CorredorVerde.Tests.TestSupport
{
    // Os lugares que têm papel na cidade de teste: bases e hospitais (os mesmos do appsettings.json).
    // Os outros cruzamentos (C1 a C20) são só coordenadas da grade 5 × 4 e ficam escritos no próprio teste.
    public static class LugaresDeTeste
    {
        public const string BaseDoSamu = "C11";
        public const string QuartelDosBombeiros = "C20";
        public const string HospitalNorte = "C3";
        public const string HospitalSul = "C18";

        public const string NomeDaBaseDoSamu = "Base do SAMU";
        public const string NomeDoQuartel = "Quartel dos Bombeiros";
        public const string NomeDoHospitalNorte = "Hospital Norte";
        public const string NomeDoHospitalSul = "Hospital Sul";

        // Onde começa a viatura cujo tipo não tem base válida (o primeiro cruzamento da grade)
        public const string PrimeiroCruzamento = "C1";

        // Não existe numa malha de 20 cruzamentos
        public const string CruzamentoForaDaMalha = "C99";
    }
}
