using System.Security.Cryptography;

namespace PartidasWeb.Services;

public sealed class InvalidRegistryFileException : IOException;

public sealed class PrivateRegistryFiles
{
    public const int UploadLimit = 10 * 1024 * 1024;
    private readonly string root;

    public PrivateRegistryFiles(IWebHostEnvironment environment, RegistryCatalogOptions options)
    {
        var content = environment.ContentRootPath;
        var web = Path.GetFullPath(environment.WebRootPath ?? Path.Combine(content, "wwwroot"));
        root = Path.GetFullPath(options.PrivateRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MiPartidaDigital", environment.EnvironmentName, "OriginalesRegistrales"), content);
        var relative = Path.GetRelativePath(web, root);
        if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("El almacenamiento registral debe estar fuera de wwwroot.");
    }

    public async Task<(string Hash, long Bytes)> WriteAsync(Guid reference, Stream source, CancellationToken cancellationToken,
        int? atencionLimit = null, bool durable = false)
    {
        VerifyDirectoryChain();
        Directory.CreateDirectory(root);
        VerifyDirectoryChain();
        var path = FilePath(reference);
        var created = false;
        try
        {
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, true);
            created = true;
            var header = new byte[5];
            if (await source.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken) != header.Length ||
                !header.AsSpan().SequenceEqual("%PDF-"u8))
                throw new InvalidRegistryFileException();
            await target.WriteAsync(header, cancellationToken);
            var buffer = new byte[81920];
            int read;
            while ((read = await source.ReadAsync(buffer, cancellationToken)) > 0)
            {
                if (target.Length + read > (atencionLimit ?? UploadLimit))
                    throw new InvalidRegistryFileException();
                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
            // Minimum PDF structure and a regular attachment response, with no inline rendering.
            var tail = new byte[(int)Math.Min(target.Length, 1024)];
            target.Seek(-tail.Length, SeekOrigin.End);
            await target.ReadExactlyAsync(tail, cancellationToken);
            if (!System.Text.Encoding.ASCII.GetString(tail).TrimEnd().EndsWith("%%EOF", StringComparison.Ordinal))
                throw new InvalidRegistryFileException();
            if (atencionLimit.HasValue)
                await ValidateCrossReferenceAsync(target, tail, cancellationToken);
            if (durable)
                target.Flush(flushToDisk: true);
            else
                await target.FlushAsync(cancellationToken);
            target.Position = 0;
            return (Convert.ToHexString(await SHA256.HashDataAsync(target, cancellationToken)), target.Length);
        }
        catch
        {
            if (created)
                File.Delete(path);
            throw;
        }
    }

    private static async Task ValidateCrossReferenceAsync(Stream pdf, byte[] tail, CancellationToken ct)
    {
        var text = System.Text.Encoding.ASCII.GetString(tail);
        var marker = text.LastIndexOf("startxref", StringComparison.Ordinal);
        if (marker < 0)
            throw new InvalidRegistryFileException();
        var offset = text[(marker + "startxref".Length)..].TrimStart().Split((char[]?)null, 2)[0];
        if (!long.TryParse(offset, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var position)
            || position < 8 || position >= pdf.Length - 8)
            throw new InvalidRegistryFileException();
        pdf.Position = position;
        var entry = new byte[(int)Math.Min(pdf.Length - position, 2048)];
        await pdf.ReadExactlyAsync(entry, ct);
        var header = System.Text.Encoding.ASCII.GetString(entry);
        if (!System.Text.RegularExpressions.Regex.IsMatch(header, @"\A(?:xref\s|\d+\s+\d+\s+obj\s*<<[\s\S]*?/Type\s*/XRef\b)",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant | System.Text.RegularExpressions.RegexOptions.NonBacktracking))
            throw new InvalidRegistryFileException();
    }

    public async Task<Stream> OpenVerifiedAsync(Guid reference, string hash, long bytes, CancellationToken cancellationToken,
        bool verifyPdfStructure = false)
    {
        VerifyDirectoryChain();
        var path = FilePath(reference);
        RefuseLink(path);
        var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
        try
        {
            if (stream.Length != bytes ||
                !string.Equals(Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken)), hash, StringComparison.Ordinal))
                throw new InvalidRegistryFileException();
            if (verifyPdfStructure)
            {
                var header = new byte[5];
                stream.Position = 0;
                if (await stream.ReadAtLeastAsync(header, header.Length, false, cancellationToken) != header.Length ||
                    !header.AsSpan().SequenceEqual("%PDF-"u8))
                    throw new InvalidRegistryFileException();
                var tail = new byte[(int)Math.Min(stream.Length, 1024)];
                stream.Seek(-tail.Length, SeekOrigin.End);
                await stream.ReadExactlyAsync(tail, cancellationToken);
                if (!System.Text.Encoding.ASCII.GetString(tail).TrimEnd().EndsWith("%%EOF", StringComparison.Ordinal))
                    throw new InvalidRegistryFileException();
                await ValidateCrossReferenceAsync(stream, tail, cancellationToken);
            }
            stream.Position = 0;
            return stream;
        }
        catch
        {
            await stream.DisposeAsync();
            throw;
        }
    }

    private string FilePath(Guid reference) => Path.Combine(root, $"{reference:N}.pdf");

    private void VerifyDirectoryChain()
    {
        for (var directory = new DirectoryInfo(root); directory is not null; directory = directory.Parent)
            RefuseLink(directory.FullName);
    }

    private static void RefuseLink(string path)
    {
        try
        {
            if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                throw new InvalidRegistryFileException();
        }
        catch (FileNotFoundException) { }
        catch (DirectoryNotFoundException) { }
    }
}
