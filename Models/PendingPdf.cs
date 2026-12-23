using Microsoft.AspNetCore.Components.Forms;

namespace RiyaziyyatLab.Models;

public class PendingPdf
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public IBrowserFile File { get; set; } = default!;
}