namespace CorredorVerde.Domain.Exceptions
{
    // 404 - recurso não existe
    public class NaoEncontradoException(string mensagem) : DomainException(mensagem)
    {
    }
}
