using System;
using System.Linq;
using System.Text;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace SmartPantry.Perfiles;

public class FotoPerfilValidador_Tests
{
    private static readonly byte[] FirmaPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] FirmaJpeg = [0xFF, 0xD8, 0xFF, 0xE0];
    private static readonly byte[] FirmaWebp = [.. "RIFF"u8.ToArray(), 0, 0, 0, 0, .. "WEBP"u8.ToArray()];

    internal static string DataUrl(string tipo, byte[] firma, int largoTotal = 32)
    {
        var bytes = new byte[Math.Max(largoTotal, firma.Length)];
        firma.CopyTo(bytes, 0);
        return $"data:{tipo};base64,{Convert.ToBase64String(bytes)}";
    }

    [Theory]
    [InlineData("image/png")]
    [InlineData("image/jpeg")]
    [InlineData("image/webp")]
    public void Acepta_Los_Tipos_Permitidos(string tipo)
    {
        var firma = tipo switch
        {
            "image/png" => FirmaPng,
            "image/jpeg" => FirmaJpeg,
            _ => FirmaWebp
        };
        var dataUrl = DataUrl(tipo, firma);

        FotoPerfilValidador.Validar("  " + dataUrl + " ").ShouldBe(dataUrl);
    }

    [Fact]
    public void Acepta_Exactamente_El_Tamano_Maximo()
    {
        var dataUrl = DataUrl("image/png", FirmaPng, FotoPerfilConsts.MaxBytes);

        FotoPerfilValidador.Validar(dataUrl).ShouldBe(dataUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("no-es-una-data-url")]
    [InlineData("data:image/gif;base64,R0lGODlhAQABAAAAACw=")]
    [InlineData("data:image/svg+xml;base64,PHN2Zz48L3N2Zz4=")]
    [InlineData("data:text/plain;base64,aG9sYQ==")]
    [InlineData("data:image/png,sin-base64")]
    [InlineData("data:image/png;base64,***")]
    [InlineData("data:image/png;base64,abc")]
    public void Rechaza_Formatos_Invalidos(string? dataUrl)
    {
        var ex = Should.Throw<BusinessException>(() => FotoPerfilValidador.Validar(dataUrl));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilFormatoInvalido);
    }

    [Fact]
    public void Rechaza_Contenido_Que_No_Coincide_Con_El_Tipo_Declarado()
    {
        var jpegDeclaradoComoPng = DataUrl("image/png", FirmaJpeg);
        var textoDeclaradoComoWebp = "data:image/webp;base64," +
            Convert.ToBase64String(Encoding.UTF8.GetBytes("<script>alert(1)</script>"));

        Should.Throw<BusinessException>(() => FotoPerfilValidador.Validar(jpegDeclaradoComoPng))
            .Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilFormatoInvalido);
        Should.Throw<BusinessException>(() => FotoPerfilValidador.Validar(textoDeclaradoComoWebp))
            .Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilFormatoInvalido);
    }

    [Fact]
    public void Rechaza_Imagenes_De_Mas_De_256_KB()
    {
        var dataUrl = DataUrl("image/png", FirmaPng, FotoPerfilConsts.MaxBytes + 1);

        var ex = Should.Throw<BusinessException>(() => FotoPerfilValidador.Validar(dataUrl));

        ex.Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilDemasiadoGrande);
        ex.Data["MaxKb"].ShouldBe(256);
    }

    [Fact]
    public void Rechaza_Payloads_Enormes_Sin_Decodificarlos()
    {
        var dataUrl = "data:image/png;base64," + new string('A', FotoPerfilConsts.MaxLargoDataUrl);

        Should.Throw<BusinessException>(() => FotoPerfilValidador.Validar(dataUrl))
            .Code.ShouldBe(SmartPantryDomainErrorCodes.FotoPerfilDemasiadoGrande);
    }

    [Fact]
    public void Los_Tipos_Permitidos_Son_Png_Jpeg_Y_Webp()
    {
        FotoPerfilConsts.TiposPermitidos.OrderBy(x => x)
            .ShouldBe(["image/jpeg", "image/png", "image/webp"]);
    }
}
