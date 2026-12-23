namespace web.Repositories.GlucoseClaimFiles.Dtos;

/// <summary>A file to show: its row and the full path of the file on disk, which is there.</summary>
public sealed record GlucoseClaimFileContentDto(GlucoseClaimFileDto File, string FullPath);
