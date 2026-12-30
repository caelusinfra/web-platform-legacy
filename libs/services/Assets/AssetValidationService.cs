
using Aisaka.FileFormats.Instances;
using Aisaka.FileFormats.Mesh.Conversion;
using Aisaka.FileFormats.Mesh.Parsing;

namespace Aisaka.Services.Assets
{
    public class AssetValidationService : ServiceBase, IService
    {
        public bool ValidatePlaceFile(Stream stream)
        {
            try
            {
                if (stream.CanSeek) stream.Position = 0;

                RobloxFile file = RobloxFile.Open(stream);
                Workspace workspace = file.FindFirstChildWhichIsA<Workspace>();
                Lighting lighting = file.FindFirstChildWhichIsA<Lighting>();

                return (workspace != null && lighting != null);
            }
            catch
            {
                return false;
            }
        }

        public bool ValidateAnimationFile(Stream stream)
        {
            try
            {
                if (stream.CanSeek) stream.Position = 0;

                var file = RobloxFile.Open(stream);
                return file.GetDescendantsOfType<KeyframeSequence>().Any();
            }
            catch
            {
                return false;
            }
        }

        public bool ValidateItemFile(Stream stream)
        {
            try
            {
                var file = RobloxFile.Open(stream);
                bool hasServices = file.GetChildren().Any(inst => inst.IsService);
                return !hasServices;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public Stream ValidateAndDowngradeMeshFile(Stream meshFile)
        {
            if (meshFile == null) throw new ArgumentNullException(nameof(meshFile));

            MeshParser.Parse(meshFile); // just check if it can be parsed, if not an exception will be thrown

            meshFile.Position = 0;
            Stream stream = new MemoryStream();
            MeshDownconverter.Convert(meshFile, stream);

            return stream;
        }

        public bool IsOkForDowngradingAndStoring(Stream meshFile)
        {
            if (meshFile == null) throw new ArgumentNullException(nameof(meshFile));

            if (meshFile.CanSeek) meshFile.Position = 0;

            string version = MeshParser.ReadVersionHeader(meshFile);

            if (meshFile.CanSeek) meshFile.Position = 0;

            return version.Contains("version 5.00") || version.Contains("version 6.00") || version.Contains("version 7.00");
        }

        public bool IsReusable()
        {
            return true;
        }

        public bool IsThreadSafe()
        {
            return true;
        }
    }
}
