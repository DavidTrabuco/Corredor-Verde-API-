namespace CorredorVerde.Domain.Exceptions
{
    // 409 - estado conflitante (ex.: nenhuma viatura livre)
    public class ConflitoException(string mensagem) : DomainException(mensagem)
    {
    }
}
