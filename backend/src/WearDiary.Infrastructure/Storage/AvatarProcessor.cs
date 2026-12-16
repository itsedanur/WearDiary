using SkiaSharp;
using WearDiary.Application.Abstractions.Storage;
using WearDiary.Application.Common.Errors;

namespace WearDiary.Infrastructure.Storage;

internal sealed class AvatarProcessor : IImageSanitizerService
{
    public async Task<ProcessedImageResult> SanitizeAvatarAsync(Stream inputStream, string declaredContentType, long contentLength, CancellationToken cancellationToken)
    {
        static ApplicationLayerException Invalid() => new(AppErrorCode.ValidationFailed, "avatar.invalid", "Invalid JPEG or PNG.");
        if (contentLength is <= 0 or > 5242880) throw Invalid();
        var bytes = new byte[(int)contentLength];
        try { await inputStream.ReadExactlyAsync(bytes, cancellationToken); }
        catch (EndOfStreamException) { throw Invalid(); }
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data) ?? throw Invalid();
        var info = codec.Info;
        if ((codec.EncodedFormat, declaredContentType) is not ((SKEncodedImageFormat.Jpeg, "image/jpeg") or (SKEncodedImageFormat.Png, "image/png"))
            || info.Width is < 32 or > 4096 || info.Height is < 32 or > 4096 || codec.FrameCount > 1) throw Invalid();
        using var bitmap = new SKBitmap(info.Width, info.Height);
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) != SKCodecResult.Success) throw Invalid();
        byte[] Encode(int target)
        {
            var size = Math.Min(target, Math.Min(info.Width, info.Height));
            using var output = new SKBitmap(size, size);
            using var canvas = new SKCanvas(output);
            canvas.Clear(SKColors.White);
            var scale = (float)size / Math.Min(info.Width, info.Height);
            canvas.Translate(size / 2f, size / 2f);
            switch (codec.EncodedOrigin)
            {
                case SKEncodedOrigin.TopRight: canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.BottomRight: canvas.RotateDegrees(180); break;
                case SKEncodedOrigin.BottomLeft: canvas.Scale(1, -1); break;
                case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
                case SKEncodedOrigin.RightTop: canvas.RotateDegrees(90); break;
                case SKEncodedOrigin.RightBottom: canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
                case SKEncodedOrigin.LeftBottom: canvas.RotateDegrees(-90); break;
            }
            canvas.Scale(scale);
            canvas.DrawBitmap(bitmap, -info.Width / 2f, -info.Height / 2f, new SKSamplingOptions(SKFilterMode.Linear));
            using var encoded = output.Encode(SKEncodedImageFormat.Jpeg, 88);
            return encoded.ToArray();
        }
        var side = Math.Min(1024, Math.Min(info.Width, info.Height));
        return new(Encode(1024), Encode(192), "image/jpeg", side, side);
    }
}
