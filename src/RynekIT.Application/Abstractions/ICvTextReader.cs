namespace RynekIT.Application.Abstractions;

public interface ICvTextReader
{
    Task<string> ReadTextAsync(Stream content, string fileName, CancellationToken cancellationToken);
}
