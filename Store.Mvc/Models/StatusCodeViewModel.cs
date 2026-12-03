namespace Store.Mvc.Models;

public class StatusCodeViewModel
{
    public int StatusCode { get; set; }
    public string? OriginalPath { get; set; }

    public bool IsNotFound => StatusCode == StatusCodes.Status404NotFound;
}
