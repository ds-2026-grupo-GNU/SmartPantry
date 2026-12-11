using System.ComponentModel.DataAnnotations;

namespace SmartPantry.Perfiles;

public class UpdateFotoPerfilDto
{
    /// <summary>data:image/png|jpeg|webp;base64,... (máximo 256 KB decodificados).</summary>
    [Required]
    public string FotoDataUrl { get; set; } = string.Empty;
}
