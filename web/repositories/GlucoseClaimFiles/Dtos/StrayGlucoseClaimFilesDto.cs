namespace web.Repositories.GlucoseClaimFiles.Dtos;

/// <summary>What <c>RemoveStrayAsync</c> cleaned up: rows for claims that are gone, rows whose file is gone, and files without a row.</summary>
public sealed record StrayGlucoseClaimFilesDto(int RowsWithoutClaim, int RowsWithoutFile, int FilesWithoutRow)
{
    public int Total => RowsWithoutClaim + RowsWithoutFile + FilesWithoutRow;
}
