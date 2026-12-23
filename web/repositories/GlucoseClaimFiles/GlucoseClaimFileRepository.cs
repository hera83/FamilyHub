using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Infrastructure.Storage;
using web.Repositories.GlucoseClaimFiles.Dtos;
using web.Repositories.GlucoseClaimFiles.Interfaces;
using web.Repositories.GlucoseClaimFiles.Mappers;

namespace web.Repositories.GlucoseClaimFiles;

// Singleton (the project's deviation 4): a short-lived WebDbContext per method from the factory. Owns both the rows and the files
// (files.md rule 5): a file is written before its row and deleted after it, so a failure leaves at most a file without a row, which
// RemoveStrayAsync deletes at the next start.
public partial class GlucoseClaimFileRepository(
    IDbContextFactory<WebDbContext> dbContextFactory,
    AppFilesSettings appFiles) : IGlucoseClaimFileRepository
{
    /// <summary>The folder under <c>app_files/</c> (files.md rule 2).</summary>
    public const string FolderName = "GlucoseClaimFiles";

    /// <summary>The largest file that is saved. The filled form is about 150 kB.</summary>
    public const long MaxSizeBytes = 20L * 1024 * 1024;

    /// <summary>The types that may be saved, and their extension on disk (files.md rule 8).</summary>
    public static readonly IReadOnlyDictionary<string, string> Extensions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["application/pdf"] = ".pdf",
    };

    public string Folder => Path.Combine(appFiles.Folder, FolderName);

    public async Task<List<GlucoseClaimFileDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var files = await dbContext.GlucoseClaimFiles.AsNoTracking()
            .Select(GlucoseClaimFileMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
        return [.. files.OrderBy(x => x.CreatedAt).ThenBy(x => x.Id)];
    }

    public async Task<GlucoseClaimFileDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.GlucoseClaimFiles.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(GlucoseClaimFileMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<GlucoseClaimFileContentDto?> GetContentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await dbContext.GlucoseClaimFiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null || appFiles.FullPath(entity.RelativePath) is not { } fullPath || !File.Exists(fullPath))
        {
            return null;
        }

        return new GlucoseClaimFileContentDto(entity.ToDto(), fullPath);
    }

    public async Task<GlucoseClaimFileDto> SaveAsync(CreateGlucoseClaimFileDto dto, Stream content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dto);
        ArgumentNullException.ThrowIfNull(content);
        if (!Extensions.TryGetValue(dto.ContentType.Trim(), out var extension))
        {
            throw new ArgumentException($"Filtypen '{dto.ContentType}' kan ikke gemmes med en reklamation.", nameof(dto));
        }

        if (string.IsNullOrWhiteSpace(dto.OriginalFileName) || dto.OriginalFileName.Trim().Length > GlucoseClaimFile.MaxFileNameLength)
        {
            throw new ArgumentException($"Filnavnet skal have 1-{GlucoseClaimFile.MaxFileNameLength} tegn.", nameof(dto));
        }

        // The file first (files.md rule 5), named by a new guid, never by the given name (rule 3).
        var relativePath = $"{FolderName}/{Guid.NewGuid():N}{extension}";
        var fullPath = appFiles.FullPath(relativePath)!;
        Directory.CreateDirectory(Folder);
        long size;
        try
        {
            size = await WriteAsync(fullPath, content, cancellationToken);
        }
        catch
        {
            TryDelete(fullPath);
            throw;
        }

        // Then the row, which replaces the claim's earlier file of the same kind in the same save.
        List<string> replaced;
        GlucoseClaimFile entity;
        try
        {
            await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
            var earlier = await dbContext.GlucoseClaimFiles
                .Where(x => x.ClaimId == dto.ClaimId && x.Kind == dto.Kind)
                .ToListAsync(cancellationToken);
            replaced = [.. earlier.Select(x => x.RelativePath)];
            dbContext.GlucoseClaimFiles.RemoveRange(earlier);
            entity = dto.ToEntity(relativePath, size);
            dbContext.GlucoseClaimFiles.Add(entity);
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch
        {
            TryDelete(fullPath);
            throw;
        }

        DeleteFiles(replaced);
        return entity.ToDto();
    }

    public async Task<int> DeleteForClaimsAsync(
        IReadOnlyCollection<Guid> claimIds, GlucoseClaimFileKind? kind = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(claimIds);
        if (claimIds.Count == 0)
        {
            return 0;
        }

        // The rows first, then the files: a file that cannot be deleted is a stray file, which the next start deletes.
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var ids = claimIds.ToHashSet();
        var rows = await dbContext.GlucoseClaimFiles
            .Where(x => ids.Contains(x.ClaimId) && (kind == null || x.Kind == kind))
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return 0;
        }

        dbContext.GlucoseClaimFiles.RemoveRange(rows);
        await dbContext.SaveChangesAsync(cancellationToken);
        DeleteFiles(rows.Select(x => x.RelativePath));
        return rows.Count;
    }

    public async Task<StrayGlucoseClaimFilesDto> RemoveStrayAsync(IReadOnlyCollection<Guid> claimIds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(claimIds);
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var claims = claimIds.ToHashSet();
        var rows = await dbContext.GlucoseClaimFiles.ToListAsync(cancellationToken);

        var withoutClaim = rows.Where(x => !claims.Contains(x.ClaimId)).ToList();
        var withoutFile = rows.Except(withoutClaim)
            .Where(x => appFiles.FullPath(x.RelativePath) is not { } path || !File.Exists(path))
            .ToList();
        if (withoutClaim.Count + withoutFile.Count > 0)
        {
            dbContext.GlucoseClaimFiles.RemoveRange(withoutClaim.Concat(withoutFile));
            await dbContext.SaveChangesAsync(cancellationToken);
            DeleteFiles(withoutClaim.Select(x => x.RelativePath));
        }

        // Files without a row: only names the repository makes itself, so nothing else in the folder is ever deleted.
        var known = rows.Except(withoutClaim).Except(withoutFile)
            .Select(x => appFiles.FullPath(x.RelativePath))
            .OfType<string>()
            .ToHashSet(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        var filesWithoutRow = 0;
        if (Directory.Exists(Folder))
        {
            foreach (var path in Directory.EnumerateFiles(Folder))
            {
                if (OwnFileName().IsMatch(Path.GetFileName(path)) && !known.Contains(Path.GetFullPath(path)) && TryDelete(path))
                {
                    filesWithoutRow++;
                }
            }
        }

        return new StrayGlucoseClaimFilesDto(withoutClaim.Count, withoutFile.Count, filesWithoutRow);
    }

    // Streams the content to a new file (files.md rule 7) and stops at MaxSizeBytes. Returns the size.
    private static async Task<long> WriteAsync(string fullPath, Stream content, CancellationToken cancellationToken)
    {
        await using var file = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        var buffer = new byte[81920];
        long size = 0;
        int read;
        while ((read = await content.ReadAsync(buffer, cancellationToken)) > 0)
        {
            size += read;
            if (size > MaxSizeBytes)
            {
                throw new ArgumentException($"Filen er større end {MaxSizeBytes / 1024 / 1024} MB.", nameof(content));
            }

            await file.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        if (size == 0)
        {
            throw new ArgumentException("Filen er tom.", nameof(content));
        }

        await file.FlushAsync(cancellationToken);
        return size;
    }

    private void DeleteFiles(IEnumerable<string> relativePaths)
    {
        foreach (var relativePath in relativePaths)
        {
            if (appFiles.FullPath(relativePath) is { } path)
            {
                TryDelete(path);
            }
        }
    }

    private static bool TryDelete(string path)
    {
        try
        {
            if (!File.Exists(path))
            {
                return false;
            }

            File.Delete(path);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left as a stray file, which RemoveStrayAsync deletes at the next start.
            return false;
        }
    }

    [GeneratedRegex("^[0-9a-f]{32}\\.[a-z0-9]{1,10}$")]
    private static partial Regex OwnFileName();
}
