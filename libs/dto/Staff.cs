namespace Aisaka.Dto.Staff;

public class ResolveThumbAssetEntry
{
    public long assetId { get; set; }
}

public class ResolveThumbUsersEntry
{
    public long userId { get; set; }
}

public class StaffAssetResolveThumbnailResponse
{
    public IEnumerable<ResolveThumbAssetEntry> assets { get; set; } = ArraySegment<ResolveThumbAssetEntry>.Empty;
    public IEnumerable<ResolveThumbUsersEntry> users { get; set; } = ArraySegment<ResolveThumbUsersEntry>.Empty;
}