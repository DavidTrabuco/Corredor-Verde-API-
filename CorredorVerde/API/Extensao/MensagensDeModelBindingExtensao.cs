using Microsoft.AspNetCore.Mvc;

namespace CorredorVerde.API.Extensao
{
    public static class MensagensDeModelBindingExtensao
    {
        // RNF04: troca na origem os textos em inglês do framework (parâmetro faltando, valor de outro tipo, corpo ausente).
        // Assim a ValidacaoExtensao não precisa adivinhar, pelo começo do texto, o que veio do framework.
        public static void MensagensEmPortugues(this MvcOptions opcoes)
        {
            var mensagens = opcoes.ModelBindingMessageProvider;

            mensagens.SetMissingBindRequiredValueAccessor(campo => $"Informe o valor de \"{campo}\".");
            mensagens.SetMissingKeyOrValueAccessor(() => "Informe a chave e o valor.");
            mensagens.SetMissingRequestBodyRequiredValueAccessor(() => "Corpo da requisição ausente ou inválido.");
            mensagens.SetValueMustNotBeNullAccessor(campo => $"Informe o valor de \"{campo}\".");

            mensagens.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"O valor \"{valor}\" não é válido para \"{campo}\".");
            mensagens.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"O valor \"{valor}\" não é válido.");
            mensagens.SetUnknownValueIsInvalidAccessor(campo => $"O valor informado não é válido para \"{campo}\".");
            mensagens.SetNonPropertyUnknownValueIsInvalidAccessor(() => "O valor informado não é válido.");
            mensagens.SetValueIsInvalidAccessor(valor => $"O valor \"{valor}\" não é válido.");

            mensagens.SetValueMustBeANumberAccessor(campo => $"O campo \"{campo}\" precisa ser um número.");
            mensagens.SetNonPropertyValueMustBeANumberAccessor(() => "O valor precisa ser um número.");
        }
    }
}
