using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using web.Services.OpenAIService.Dtos;
using web.Services.OpenAIService.Exceptions;

namespace web.Services.OpenAIService;

public sealed partial class OpenAIService
{
    private static void AddField(MultipartFormDataContent form, string name, string? value)
    {
        if (value is not null) form.Add(new StringContent(value, Encoding.UTF8), name);
    }
    private static void AddField(MultipartFormDataContent form, string name, int? value)
        => AddField(form, name, value?.ToString(CultureInfo.InvariantCulture));
    private static void AddField(MultipartFormDataContent form, string name, double? value)
        => AddField(form, name, value?.ToString(CultureInfo.InvariantCulture));

    private static void AddFields(MultipartFormDataContent form, Dictionary<string, string>? fields, params string[] reserved)
    {
        if (fields is null) return;
        foreach (var field in fields)
        {
            if (reserved.Contains(field.Key, StringComparer.OrdinalIgnoreCase))
                throw new ArgumentException($"AdditionalFields cannot duplicate reserved field '{field.Key}'.");
            AddField(form, field.Key, field.Value);
        }
    }

    private static void AddFile(MultipartFormDataContent form, string field, ApiFile file)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(file.Content);
        ArgumentException.ThrowIfNullOrWhiteSpace(file.FileName);
        if (!file.Content.CanRead) throw new ArgumentException("Upload stream must be readable.");
        var upload = new StreamContent(new LeaveOpenStream(file.Content));
        try
        {
            upload.Headers.ContentType = MediaTypeHeaderValue.Parse(file.ContentType);
            form.Add(upload, field, Path.GetFileName(file.FileName));
        }
        catch { upload.Dispose(); throw; }
    }

    private sealed class LeaveOpenStream(Stream inner) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => inner.CanSeek;
        public override bool CanWrite => false;
        public override long Length => inner.Length;
        public override long Position { get => inner.Position; set => inner.Position = value; }
        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override int Read(Span<byte> buffer) => inner.Read(buffer);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            => inner.ReadAsync(buffer, offset, count, cancellationToken);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            => inner.ReadAsync(buffer, cancellationToken);
        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        // Base.Dispose does not dispose inner.
    }

    private MultipartFormDataContent AudioForm(AudioRequest request, bool translation)
    {
        var form = new MultipartFormDataContent();
        try
        {
            AddFile(form, "file", request.File);
            AddField(form, "model", Model(request.Model, translation ?
                (string.IsNullOrWhiteSpace(_options.TranslationModel) ? _options.TranscriptionModel : _options.TranslationModel) : _options.TranscriptionModel));
            AddField(form, "prompt", request.Prompt);
            AddField(form, "response_format", request.ResponseFormat);
            AddField(form, "temperature", request.Temperature);
            if (!translation)
            {
                AddField(form, "language", request.Language);
                if (request.TimestampGranularities is not null)
                    foreach (var granularity in request.TimestampGranularities)
                        AddField(form, "timestamp_granularities[]", granularity);
            }
            else if (request.Language is not null || request.TimestampGranularities is not null)
                throw new ArgumentException("Language and timestamp granularities are transcription options.");
            AddFields(form, request.AdditionalFields, "file", "model", "prompt", "response_format", "temperature",
                "language", "timestamp_granularities[]");
            return form;
        }
        catch { form.Dispose(); throw; }
    }

    private async Task<AudioResponse> AudioJsonAsync(AudioRequest request, bool translation, CancellationToken cancellationToken)
    {
        var format = request.ResponseFormat;
        if (format is not null && format is not ("json" or "verbose_json" or "diarized_json"))
            throw new ArgumentException("Use TranscribeRawAsync or TranslateRawAsync for text, SRT, VTT or another format.");
        return await SendMultipartAsync<AudioResponse>(translation ? "audio/translations" : "audio/transcriptions",
            AudioForm(request, translation), cancellationToken);
    }

    public Task<AudioResponse> TranscribeAsync(AudioRequest request, CancellationToken cancellationToken = default)
        => AudioJsonAsync(request, false, cancellationToken);

    public Task<AudioResponse> TranslateAudioAsync(AudioRequest request, CancellationToken cancellationToken = default)
        => AudioJsonAsync(request, true, cancellationToken);

    public Task<ApiBinary> TranscribeRawAsync(AudioRequest request, CancellationToken cancellationToken = default)
        => SendMultipartBinaryAsync("audio/transcriptions", AudioForm(request, false), cancellationToken);

    public Task<ApiBinary> TranslateRawAsync(AudioRequest request, CancellationToken cancellationToken = default)
        => SendMultipartBinaryAsync("audio/translations", AudioForm(request, true), cancellationToken);

    public Task<ImageResponse> EditImagesAsync(ImageEditRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Images.Count == 0) throw new ArgumentException("At least one image is required.");
        var form = new MultipartFormDataContent();
        try
        {
            foreach (var image in request.Images)
                AddFile(form, request.Images.Count == 1 ? "image" : "image[]", image);
            if (request.Mask is not null) AddFile(form, "mask", request.Mask);
            AddField(form, "model", Model(request.Model, _options.ImageModel));
            AddField(form, "prompt", request.Prompt);
            AddField(form, "size", request.Size);
            AddField(form, "quality", request.Quality);
            AddField(form, "n", request.N);
            AddFields(form, request.AdditionalFields, "image", "image[]", "mask", "model", "prompt", "size", "quality", "n", "stream");
            return SendMultipartAsync<ImageResponse>("images/edits", form, cancellationToken);
        }
        catch { form.Dispose(); throw; }
    }

    public Task<FileDto> UploadFileAsync(ApiFile file, string purpose, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(purpose);
        var form = new MultipartFormDataContent();
        try
        {
            AddFile(form, "file", file);
            AddField(form, "purpose", purpose);
            return SendMultipartAsync<FileDto>("files", form, cancellationToken);
        }
        catch { form.Dispose(); throw; }
    }
}
