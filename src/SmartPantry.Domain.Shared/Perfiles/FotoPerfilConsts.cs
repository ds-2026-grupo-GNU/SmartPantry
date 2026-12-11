namespace SmartPantry.Perfiles;

/// <summary>
/// RF-02: límites de la foto de perfil opcional. La foto se guarda como data URL
/// en las ExtraProperties del usuario de ABP Identity (sin tabla ni migración propia).
/// </summary>
public static class FotoPerfilConsts
{
    /// <summary>Clave de la propiedad extra en AbpUsers.ExtraProperties.</summary>
    public const string NombrePropiedad = "SmartPantry.FotoPerfil";

    /// <summary>Tamaño máximo de la imagen decodificada: 256 KB.</summary>
    public const int MaxBytes = 256 * 1024;

    /// <summary>
    /// Largo máximo aceptado para la data URL completa: base64 de MaxBytes
    /// más el prefijo "data:image/jpeg;base64,". Se usa como corte rápido antes de decodificar.
    /// </summary>
    public const int MaxLargoDataUrl = (MaxBytes + 2) / 3 * 4 + 64;

    public static readonly string[] TiposPermitidos = ["image/png", "image/jpeg", "image/webp"];
}
