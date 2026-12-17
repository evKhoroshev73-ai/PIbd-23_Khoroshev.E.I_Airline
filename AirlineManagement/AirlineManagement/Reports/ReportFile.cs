namespace AirlineManagement.Reports;

internal static class ReportFile
{
    public static void Save(string path, string extension, Action<string> write)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var destination = Path.GetFullPath(path);
        if (!string.Equals(Path.GetExtension(destination), extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Требуется файл с расширением {extension}.", nameof(path));

        var folder = Path.GetDirectoryName(destination)!;
        var temporary = Path.Combine(folder, $".airline-report-{Guid.NewGuid():N}{extension}");
        try
        {
            write(temporary);
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }
}
