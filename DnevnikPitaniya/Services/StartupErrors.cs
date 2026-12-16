using Microsoft.Data.SqlClient;
using System.IO;
using System.Text.Json;

namespace DnevnikPitaniya;

public static class StartupErrors
{
    public static string Describe(Exception error) => error switch
    {
        SqlException => "Не удалось подключиться к базе данных. Проверьте, что установлен SQL Server LocalDB " +
            "и запущен экземпляр MSSQLLocalDB. Его можно запустить командой: sqllocaldb start MSSQLLocalDB. " +
            "Если используется другой SQL Server, проверьте строку подключения в database.json рядом с приложением. " +
            "Существующая база не удалялась.",
        FileNotFoundException => "Не найден файл настройки database.json. Восстановите его рядом с приложением " +
            "или запустите приложение из полной папки сборки.",
        JsonException => "Файл database.json содержит некорректные настройки. Проверьте формат JSON и строку ConnectionString.",
        _ => "Не удалось открыть приложение: " + error.Message
    };
}
