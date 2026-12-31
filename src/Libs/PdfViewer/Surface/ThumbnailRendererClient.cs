using System.Diagnostics;
using System.IO;

namespace PdfViewer;

internal sealed class ThumbnailRendererClient
{
    public byte[] Render(string pdfPath, int page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pdfPath);
        cancellationToken.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo
        {
            FileName = ExecutablePath(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.ArgumentList.Add(pdfPath);
        start.ArgumentList.Add(page.ToString());
        using var process = Process.Start(start);
        if (process is null)
        {
            throw new InvalidOperationException("The thumbnail renderer did not start.");
        }

        using var png = new MemoryStream();
        var stdout = process.StandardOutput.BaseStream.CopyToAsync(png, cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            Task.WaitAll([stdout, stderr, process.WaitForExitAsync(cancellationToken)], cancellationToken);
        }
        catch (Exception ex) when (ex is OperationCanceledException || ex is AggregateException aggregate && aggregate.InnerExceptions.All(inner => inner is OperationCanceledException))
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit();
                }
            }
            catch (InvalidOperationException)
            {
                if (!process.HasExited)
                {
                    throw;
                }
            }

            throw new OperationCanceledException(cancellationToken);
        }

        if (process.ExitCode != 0)
        {
            var error = stderr.Result.Trim();
            throw new InvalidOperationException(
                error.Length == 0
                    ? "The thumbnail renderer failed with exit code " + process.ExitCode + "."
                    : error);
        }

        return png.ToArray();
    }

    private static string ExecutablePath()
    {
        var directory = Path.GetDirectoryName(typeof(ThumbnailRendererClient).Assembly.Location);
        if (string.IsNullOrEmpty(directory))
        {
            directory = AppContext.BaseDirectory;
        }

        var path = Path.Combine(directory, "PdfViewer.ThumbnailRenderer.exe");
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("The thumbnail renderer executable was not found.", path);
        }

        return path;
    }
}
