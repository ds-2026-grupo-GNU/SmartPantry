using System;
using System.Text.RegularExpressions;
using Volo.Abp;

namespace SmartPantry.Perfiles;

/// <summary>
/// RF-02: valida la foto de perfil recibida como data URL
/// (<c>data:image/png|jpeg|webp;base64,...</c>). Comprueba el tipo declarado,
/// que el contenido sea base64 válido, que no supere <see cref="FotoPerfilConsts.MaxBytes"/>
/// y que los primeros bytes correspondan realmente al formato declarado.
/// </summary>
public static class FotoPerfilValidador
{
    private static readonly Regex Formato = new(
        @"^data:(?<tipo>image/(?:png|jpeg|webp));base64,(?<datos>[A-Za-z0-9+/]+={0,2})$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant,
        TimeSpan.FromSeconds(1));

    public static string Validar(string? dataUrl)
    {
        var valor = dataUrl?.Trim();

        if (string.IsNullOrEmpty(valor))
        {
            throw FormatoInvalido();
        }

        if (valor.Length > FotoPerfilConsts.MaxLargoDataUrl)
        {
            throw DemasiadoGrande();
        }

        var coincidencia = Formato.Match(valor);
        if (!coincidencia.Success)
        {
            throw FormatoInvalido();
        }

        var datos = coincidencia.Groups["datos"].Value;
        var buffer = new byte[datos.Length * 3 / 4];
        if (!Convert.TryFromBase64String(datos, buffer, out var bytesEscritos))
        {
            throw FormatoInvalido();
        }

        if (bytesEscritos > FotoPerfilConsts.MaxBytes)
        {
            throw DemasiadoGrande();
        }

        if (!FirmaCoincide(coincidencia.Groups["tipo"].Value, buffer.AsSpan(0, bytesEscritos)))
        {
            throw FormatoInvalido();
        }

        return valor;
    }

    private static bool FirmaCoincide(string tipo, ReadOnlySpan<byte> bytes)
    {
        return tipo switch
        {
            "image/png" => bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
            "image/jpeg" => bytes.StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }),
            "image/webp" => bytes.Length >= 12
                && bytes[..4].SequenceEqual("RIFF"u8)
                && bytes.Slice(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }

    private static BusinessException FormatoInvalido()
        => new(SmartPantryDomainErrorCodes.FotoPerfilFormatoInvalido);

    private static BusinessException DemasiadoGrande()
        => new BusinessException(SmartPantryDomainErrorCodes.FotoPerfilDemasiadoGrande)
            .WithData("MaxKb", FotoPerfilConsts.MaxBytes / 1024);
}
