namespace AirlineManagement.Forms;

internal static class ReportDialog
{
    public static DateTimePicker DateInput(DateTime value) => new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd.MM.yyyy",
        Value = value.Date
    };

    public static void Warn(Form form, string message) =>
        MessageBox.Show(form, message, "Параметры отчёта", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    public static void Save(Form form, string name, string extension, string description, Func<string, bool> generate)
    {
        using var dialog = new SaveFileDialog
        {
            Title = "Сохранить отчёт",
            Filter = $"{description} (*.{extension})|*.{extension}",
            FileName = $"{name}.{extension}",
            DefaultExt = extension,
            AddExtension = true,
            OverwritePrompt = true,
            RestoreDirectory = true
        };
        if (dialog.ShowDialog(form) != DialogResult.OK)
            return;

        FormAction.Try(form, "Не удалось сформировать файл. Проверьте подключение к базе и доступ к выбранной папке.", () =>
        {
            bool saved;
            form.UseWaitCursor = true;
            try
            {
                saved = generate(dialog.FileName);
            }
            finally
            {
                form.UseWaitCursor = false;
            }
            MessageBox.Show(form, saved ? "Отчёт сохранён." : "За выбранную дату нет проданных билетов. Файл не изменён.",
                "Отчёт", MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (saved)
            {
                form.DialogResult = DialogResult.OK;
                form.Close();
            }
        });
    }
}
