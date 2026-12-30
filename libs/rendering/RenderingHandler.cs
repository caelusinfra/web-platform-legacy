using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Aisaka.Grid.Client;
using Aisaka.Grid.Commands;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Processing;
using System.ServiceModel;

namespace Aisaka.Rendering
{
    public class RenderingHandler
    {
        private static string baseUrl = "";
        private static RCCServiceSoapClient? _soapClient;

        private static readonly JsonConverter[] _enumConverters = { new StringEnumConverter() };

        public static void Configure(string newBaseUrl)
        {
            baseUrl = newBaseUrl;

            var binding = new BasicHttpBinding(BasicHttpSecurityMode.None)
            {
                MaxReceivedMessageSize = int.MaxValue,
                SendTimeout = TimeSpan.FromMinutes(1)
            };

            _soapClient = new RCCServiceSoapClient(binding, new EndpointAddress(baseUrl));
        }

        public static async Task<string?> SendRequest(ThumbnailSettings settings)
        {
            if (_soapClient == null)
                throw new InvalidOperationException("_soapClient has not been initialized. Please call Configure() first.");

            string script = JsonConvert.SerializeObject(
                new ThumbnailCommand(settings),
                Formatting.None,
                _enumConverters
            );

            try
            {
                Job job = new()
                {
                    id = Guid.NewGuid().ToString(),
                    expirationInSeconds = 25
                };

                ScriptExecution scriptExecution = new()
                {
                    name = "Thumbnail",
                    script = script
                };

                LuaValue[] response = await _soapClient.BatchJobExAsync(job, scriptExecution);

                string result = response?.FirstOrDefault()?.value ?? string.Empty;
                if (string.IsNullOrEmpty(result))
                {
                    Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.GeneralRender, "SendRequest failed: Response was empty or null.");
                    throw new InvalidOperationException("Received null or empty result from SOAP client.");
                }

                return result;
            }
            catch (Exception ex)
            {
                Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.GeneralRender, $"SendRequest exception: {ex.Message}");

                throw new InvalidOperationException(ex.Message);
            }
        }

        public static async Task<string> RequestHatThumbnail(long assetId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Hat,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    720,
                    720,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/"
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestMeshThumbnail(long assetId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Mesh,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    720,
                    720,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/"
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestMeshPartThumbnail(long assetId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.MeshPart,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    720,
                    720,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/"
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestModelThumbnail(long assetId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Model,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    720,
                    720,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/"
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestImageThumbnail(long assetId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Decal,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    720,
                    720,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",   
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestPlaceRender(long assetId, int x, int y, long universeId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Place,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    x,
                    y,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    universeId
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestClothingRender(long assetId, Aisaka.Models.Assets.Type assetType)
        {
            ThumbnailSettings thumbnailSettings = new(
                assetType == Models.Assets.Type.Shirt ? ThumbnailCommandType.Shirt : ThumbnailCommandType.Pants,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    720,
                    720,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    1785197
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestHeadRender(long assetId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Head,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    "PNG",
                    720,
                    720,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    1785197
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestAnimationSilhouetteRender(long assetId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.AnimationSilhouette,
                [
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id={assetId}",
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    720,
                    720,
                    "PNG",
                    "128/128/128"
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }
        public static async Task<string> RequestAnimationRender(string characterAppearanceUrl, string animationUrl)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.AvatarAnimation,
                [
                    characterAppearanceUrl,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    "PNG",
                    720,
                    720,
                    animationUrl
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }
        public static async Task<string> RequestPackageRender(string assetUrls)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Package,
                [
                    assetUrls,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}",
                    "PNG",
                    720,
                    720,
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id=1785197",
                    ""
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }
        public static async Task<string> RequestBodyPartRender(string assetUrl)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.BodyPart,
                [
                    assetUrl,
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    "PNG",
                    720,
                    720,
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id=1785197",
                    $"https://assetdelivery.{Aisaka.Configuration.ReallyBasedUrl}/v1/asset?id=38649"
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }
        public static async Task<string> RequestPlayerThumbnail(long userId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Avatar_R15_Action,
                [
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    $"https://avatar.{Aisaka.Configuration.ReallyBasedUrl}/v1/avatar-fetch?userId={userId}",
                    "PNG",
                    720,
                    720,
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }

        public static async Task<string> RequestHeadshotThumbnail(long userId)
        {
            ThumbnailSettings thumbnailSettings = new(
                ThumbnailCommandType.Closeup,
                [
                    $"https://www.{Aisaka.Configuration.ReallyBasedUrl}/",
                    $"https://avatar.{Aisaka.Configuration.ReallyBasedUrl}/v1/avatar-fetch?userId={userId}",
                    "PNG",
                    720,
                    720,
                    true,
                    60,
                    40,
                    0,
                    0
                ]
            );

            return await SendRequest(thumbnailSettings) ?? string.Empty;
        }
        
        public static async Task<TReturn> ResizeImage<TReturn, TImageType>(TImageType inputImage, int width, int height)
        {
            MemoryStream imageStream;
            // Input image is a string meaning its a bsae64, lets decode it in a byte array and make a new MemoryStream
            if (typeof(TImageType) == typeof(string))
            {
                string base64 = (string)(object)inputImage!;
                byte[] imageBytes = Convert.FromBase64String(base64);
                imageStream = new MemoryStream(imageBytes);
            }
            // Input image is a byte array, lets make a new MemoryStream
            else if (typeof(TImageType) == typeof(byte[]))
            {
                byte[] bytes = (byte[])(object)inputImage!;
                imageStream = new MemoryStream(bytes);
            }
            // Input image is a Stream, lets copy it to a new MemoryStream
            else if (typeof(Stream).IsAssignableFrom(typeof(TImageType)))
            {
                var inputStream = (Stream)(object)inputImage!;
                // seek check
                if (!inputStream.CanSeek)
                    throw new ArgumentException("Input stream must be seekable.");

                inputStream.Position = 0;

                imageStream = new MemoryStream();
                await inputStream.CopyToAsync(imageStream);
                imageStream.Position = 0;
            }
            else
            {
                throw new ArgumentException("Unsupported image type for resizing.");
            }

            using (imageStream)
            {
                using var image = await Image.LoadAsync(imageStream);
                image.Mutate(x => x.Resize(width, height));

                var outStream = new MemoryStream();
                await image.SaveAsync(outStream, new PngEncoder());
                outStream.Position = 0;

                if (typeof(TReturn) == typeof(MemoryStream))
                {
                    return (TReturn)(object)outStream;
                }

                byte[] bytesResult = outStream.ToArray();

                if (typeof(TReturn) == typeof(byte[]))
                {
                    return (TReturn)(object)bytesResult;
                }

                if (typeof(TReturn) == typeof(string))
                {
                    string base64Result = Convert.ToBase64String(bytesResult);
                    return (TReturn)(object)base64Result;
                }

                throw new ArgumentException("Unsupported return type requested.");
            }
        }
    }
}