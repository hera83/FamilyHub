using System.Net;
using System.Net.Http.Headers;
using web.Services.RecipeBook.Dtos.Recipes;

namespace web.Services.RecipeBook;

// The recipes' photos (PUT and DELETE /recipes/{id}/image, and downloading a photo by its address).
public partial class RecipeBookService
{
    private const int ImageTimeoutFactor = 4;

    public async Task<RecipeResponseDto> SetRecipeImageAsync(int id, Stream image, string fileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        // Checked before sending, so a wrong file never takes a slow upload to be refused.
        if (RecipeImages.ContentType(fileName) is not { } contentType)
        {
            throw new RecipeBookException(HttpStatusCode.BadRequest, RecipeBookProblem.Invalid, "Billedet skal være jpg, png, webp eller gif.");
        }

        if (image.CanSeek && image.Length - image.Position > RecipeImages.MaxBytes)
        {
            throw new RecipeBookException(HttpStatusCode.BadRequest, RecipeBookProblem.Invalid, "Billedet må højst fylde 10 MB.");
        }

        var file = new StreamContent(image);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        using var form = new MultipartFormDataContent { { file, "file", Path.GetFileName(fileName) } };

        var answer = await SendAsync<RecipeResponseDto>(HttpMethod.Put, $"recipes/{Number(id)}/image", form, allowEmpty: true, cancellationToken, ImageTimeoutFactor);
        return answer is { Id: > 0 } ? answer : await GetRecipeAsync(id, cancellationToken) ?? throw NotFound();
    }

    public Task RemoveRecipeImageAsync(int id, CancellationToken cancellationToken = default) =>
        DeleteAsync($"recipes/{Number(id)}/image", cancellationToken);

    // The photo's address comes from the recipe (imageUrl) and may be on another host, so it is fetched without the key.
    public async Task<byte[]> DownloadImageAsync(string imageUrl, CancellationToken cancellationToken = default)
    {
        if (!Uri.TryCreate(imageUrl, UriKind.Absolute, out var url) || url.Scheme is not ("http" or "https"))
        {
            throw new RecipeBookException(HttpStatusCode.BadRequest, RecipeBookProblem.Invalid, "Billedet har ikke en gyldig adresse.");
        }

        using var client = httpClientFactory.CreateForImages();
        using var message = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await SendAsync(client, message, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new RecipeBookException(HttpStatusCode.NotFound, RecipeBookProblem.NotFound, "Billedet findes ikke længere.", response.StatusCode);
        }

        if (!response.IsSuccessStatusCode)
        {
            throw new RecipeBookException(response.StatusCode, RecipeBookProblem.Failed, "Billedet kunne ikke hentes.", response.StatusCode);
        }

        try
        {
            return await response.Content.ReadAsByteArrayAsync(cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            // The connection broke halfway. (An image over RecipeImages.MaxBytes is refused by the client in SendAsync: Offline.)
            throw new RecipeBookException(HttpStatusCode.BadGateway, RecipeBookProblem.Failed, "Billedet kunne ikke hentes.", response.StatusCode, innerException: ex);
        }
    }
}
