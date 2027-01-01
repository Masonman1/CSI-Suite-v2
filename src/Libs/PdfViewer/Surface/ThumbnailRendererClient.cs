using System.Diagnostics;
using System.IO;
using System.Diagnostics.CodeAnalysis;

namespace PdfViewer;

internal sealed class ThumbnailRendererClient
{
    [SuppressMessage("NDepend", "ND1208:MethodsShouldBeDeclaredStaticIfPossible", Justification = "public surface.")]
    public byte[] Render(byte[] pdf, int page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pdf);
        cancellationToken.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo
        {
            FileName = ExecutablePath(),
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        start.ArgumentList.Add(page.ToString());
        using var process = Process.Start(start);
        if (process is null)
        {
            throw new InvalidOperationException("The thumbnail renderer did not start.");
        }

        using var png = new MemoryStream();
        var stdin = Feed(process, pdf, cancellationToken);
        var stdout = process.StandardOutput.BaseStream.CopyToAsync(png, cancellationToken);
        var stderr = process.StandardError.ReadToEndAsync(cancellationToken);
        try
        {
            Task.WaitAll([stdin, stdout, stderr, process.WaitForExitAsync(cancellationToken)], cancellationToken);
        }
        catch (Exception ex) when (Cancelled(ex, cancellationToken))
        {
            Stop(process);
            throw new OperationCanceledException(cancellationToken);
        }
        catch (Exception ex)
        {
            Stop(process);
            throw Failure(process, stderr, ex);
        }

        if (process.ExitCode != 0)
        {
            Stop(process);
            throw Failure(process, stderr, null);
        }

        return png.ToArray();
    }

    private static bool Cancelled(Exception ex, CancellationToken cancellationToken)
    {
        if (ex is OperationCanceledException)
        {
            return true;
        }

        if (ex is AggregateException aggregate && aggregate.InnerExceptions.All(inner => inner is OperationCanceledException))
        {
            return true;
        }

        return ex is IOException && cancellationToken.IsCancellationRequested;
    }

    private static InvalidOperationException Failure(Process process, Task<string> stderr, Exception? cause)
    {
        var error = stderr.IsCompletedSuccessfully ? stderr.Result.Trim() : "";
        if (error.Length > 0)
        {
            return new InvalidOperationException(error);
        }

        if (process.HasExited && process.ExitCode != 0)
        {
            return new InvalidOperationException("The thumbnail renderer failed with exit code " + process.ExitCode + ".");
        }

        var message = cause?.GetBaseException().Message;
        return new InvalidOperationException(
            string.IsNullOrWhiteSpace(message)
                ? "The thumbnail renderer failed."
                : message);
    }

    private static void Stop(Process process)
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
    }

    private static async Task Feed(Process process, byte[] pdf, CancellationToken cancellationToken)
    {
        await process.StandardInput.BaseStream.WriteAsync(pdf, cancellationToken).ConfigureAwait(false);
        await process.StandardInput.BaseStream.FlushAsync(cancellationToken).ConfigureAwait(false);
        process.StandardInput.Close();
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
