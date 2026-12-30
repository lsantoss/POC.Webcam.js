using System.ComponentModel.DataAnnotations;

namespace POC.Webcam.js.Validations;

[AttributeUsage(AttributeTargets.Property)]
public sealed class PhotoAttribute : Base64StringAttribute
{
    private const string PngSignature = "iVBORw0KGgo";
    private const string JpegSignature = "/9j/";

    public override bool IsValid(object value)
    {
        if (!base.IsValid(value))
            return false;

        return value is not string { Length: > 0 } image
            || image.StartsWith(PngSignature, StringComparison.Ordinal)
            || image.StartsWith(JpegSignature, StringComparison.Ordinal);
    }
}
