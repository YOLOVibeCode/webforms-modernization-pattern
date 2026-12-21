namespace Acme.OrderDesk.ViewModels;

/// <summary>The first line of an order's notes, cut to a length with "..." when it is longer.</summary>
public interface INoteText
{
    string FirstLine(string notes, int max);
}
