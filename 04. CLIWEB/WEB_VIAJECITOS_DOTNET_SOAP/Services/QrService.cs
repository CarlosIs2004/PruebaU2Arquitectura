using QRCoder;

namespace WEB_VIAJECITOS_DOTNET_SOAP.Services;

/// <summary>QRCoder mashup: renders the payment URL as a PNG data URI.</summary>
public class QrService
{
    public string GenerarDataUri(string contenido)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(8);
        return "data:image/png;base64," + Convert.ToBase64String(png);
    }
}
