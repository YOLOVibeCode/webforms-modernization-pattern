namespace Acme.OrderDesk.ViewModels;

/// <summary>Hands a file to the user's browser to save.</summary>
public interface IFileDownload
{
    Task Send(string fileName, string contentType, byte[] content);
}
