using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using WearDiary.Application.Abstractions.Storage;
using WearDiary.Application.Common.Errors;

namespace WearDiary.Infrastructure.Tests;

public sealed class AvatarTests
{
    [Fact]
    public async Task ReencodesPixelsWithoutExifAndRejectsMimeMismatch()
    {
        var services = new ServiceCollection();
        services.AddInfrastructure(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();
        var sanitizer = provider.GetRequiredService<IImageSanitizerService>();
        using var bitmap = new SKBitmap(420, 320);
        bitmap.Erase(SKColors.Brown);
        using var jpeg = bitmap.Encode(SKEncodedImageFormat.Jpeg, 90);
        var data = jpeg.ToArray();
        byte[] metadata = [0xff, 0xe1, 0, 22, .. "Exif\0\0II*\0\u0008\0\0\0\0\0\0\0\0\0"u8];
        byte[] source = [.. data[..2], .. metadata, .. data[2..]];
        var image = await sanitizer.SanitizeAvatarAsync(new MemoryStream(source), "image/jpeg", source.Length, default);
        Assert.Equal(-1, image.SanitizedFullImage.AsSpan().IndexOf("Exif"u8));
        Assert.Equal(-1, image.ThumbnailImage.AsSpan().IndexOf("Exif"u8));
        using var thumbnail = SKBitmap.Decode(image.ThumbnailImage);
        Assert.Equal(192, thumbnail.Width);
        await Assert.ThrowsAsync<ApplicationLayerException>(() =>
            sanitizer.SanitizeAvatarAsync(new MemoryStream(source), "image/png", source.Length, default));
    }
}
