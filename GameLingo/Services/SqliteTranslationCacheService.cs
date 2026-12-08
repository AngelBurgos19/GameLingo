
using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace GameLingo.Services
{
    public sealed class SqliteTranslationCacheService
    {
        private readonly string _connectionString;
        private readonly int _capacity;
        private readonly object _lock = new();

        private const int MaxTextLength = 4096;

        public string DatabasePath { get; }

        public SqliteTranslationCacheService(
            int capacity = 100000)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(capacity));

            _capacity = capacity;

            string folder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "GameLingo"
            );

            Directory.CreateDirectory(folder);

            DatabasePath = Path.Combine(
                folder,
                "translations.db"
            );

            _connectionString =
                new SqliteConnectionStringBuilder
                {
                    DataSource = DatabasePath,
                    Mode = SqliteOpenMode.ReadWriteCreate,
                    Pooling = true
                }.ToString();

            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection =
                new SqliteConnection(_connectionString);

            connection.Open();

            using var command = connection.CreateCommand();

            command.CommandText = """
                PRAGMA journal_mode = WAL;
                PRAGMA synchronous = NORMAL;

                CREATE TABLE IF NOT EXISTS Translations
                (
                    Id INTEGER PRIMARY KEY,
                    OriginalText TEXT NOT NULL,
                    SourceLanguage TEXT NOT NULL,
                    TargetLanguage TEXT NOT NULL,
                    TranslatedText TEXT NOT NULL,
                    LastAccess INTEGER NOT NULL,

                    UNIQUE (
                        OriginalText,
                        SourceLanguage,
                        TargetLanguage
                    )
                );

                CREATE INDEX IF NOT EXISTS
                    IX_Translations_LastAccess
                ON Translations(LastAccess);
                """;

            command.ExecuteNonQuery();

            using var transaction =
                connection.BeginTransaction();

            TrimCache(connection, transaction);

            transaction.Commit();
        }

        public bool TryGet(
            string text,
            string sourceLanguage,
            string targetLanguage,
            out string translation)
        {
            translation = string.Empty;

            if (string.IsNullOrWhiteSpace(text) ||
                text.Length > MaxTextLength)
            {
                return false;
            }

            lock (_lock)
            {
                using var connection =
                    new SqliteConnection(_connectionString);

                connection.Open();

                using var command =
                    connection.CreateCommand();

                command.CommandText = """
                    SELECT TranslatedText
                    FROM Translations
                    WHERE OriginalText = $text
                    AND SourceLanguage = $source
                    AND TargetLanguage = $target
                    LIMIT 1;
                    """;

                AddKeyParameters(
                    command,
                    text,
                    sourceLanguage,
                    targetLanguage
                );

                var result = command.ExecuteScalar();

                if (result is not string cachedTranslation)
                    return false;

                translation = cachedTranslation;

                // Update last access time
                command.CommandText = """
                    UPDATE Translations
                    SET LastAccess = $now
                    WHERE OriginalText = $text
                    AND SourceLanguage = $source
                    AND TargetLanguage = $target;
                    """;

                command.Parameters.AddWithValue(
                    "$now",
                    DateTimeOffset.UtcNow
                        .ToUnixTimeMilliseconds()
                );

                command.ExecuteNonQuery();

                return true;
            }
        }

        public void Set(
            string text,
            string sourceLanguage,
            string targetLanguage,
            string translation)
        {
            if (string.IsNullOrWhiteSpace(text) ||
                string.IsNullOrWhiteSpace(translation) ||
                text.Length > MaxTextLength ||
                translation.Length > MaxTextLength)
            {
                return;
            }

            lock (_lock)
            {
                using var connection =
                    new SqliteConnection(_connectionString);

                connection.Open();

                using var transaction =
                    connection.BeginTransaction();

                using var command =
                    connection.CreateCommand();

                command.Transaction = transaction;

                command.CommandText = """
                    INSERT INTO Translations
                    (
                        OriginalText,
                        SourceLanguage,
                        TargetLanguage,
                        TranslatedText,
                        LastAccess
                    )
                    VALUES
                    (
                        $text,
                        $source,
                        $target,
                        $translation,
                        $now
                    )
                    ON CONFLICT
                    (
                        OriginalText,
                        SourceLanguage,
                        TargetLanguage
                    )
                    DO UPDATE SET
                        TranslatedText = excluded.TranslatedText,
                        LastAccess = excluded.LastAccess;
                    """;

                AddKeyParameters(
                    command,
                    text,
                    sourceLanguage,
                    targetLanguage
                );

                command.Parameters.AddWithValue(
                    "$translation",
                    translation
                );

                command.Parameters.AddWithValue(
                    "$now",
                    DateTimeOffset.UtcNow
                        .ToUnixTimeMilliseconds()
                );

                command.ExecuteNonQuery();

                TrimCache(connection, transaction);

                transaction.Commit();
            }
        }

        private void TrimCache(
            SqliteConnection connection,
            SqliteTransaction transaction)
        {
            using var command = connection.CreateCommand();

            command.Transaction = transaction;

            command.CommandText = """
                SELECT COUNT(*) FROM Translations;
                """;

            long count = Convert.ToInt64(
                command.ExecuteScalar()
            );

            if (count <= _capacity)
                return;

            // Remove a batch to avoid frequent deletions
            long batchSize = Math.Max(1, _capacity / 20);

            long removeCount = Math.Max(
                count - _capacity,
                batchSize
            );

            command.CommandText = """
                DELETE FROM Translations
                WHERE Id IN
                (
                    SELECT Id
                    FROM Translations
                    ORDER BY LastAccess ASC, Id ASC
                    LIMIT $removeCount
                );
                """;

            command.Parameters.AddWithValue(
                "$removeCount",
                removeCount
            );

            command.ExecuteNonQuery();
        }

        public void Clear()
        {
            lock (_lock)
            {
                using var connection =
                    new SqliteConnection(_connectionString);

                connection.Open();

                using var command =
                    connection.CreateCommand();

                command.CommandText =
                    "DELETE FROM Translations;";

                command.ExecuteNonQuery();
            }
        }

        private static void AddKeyParameters(
            SqliteCommand command,
            string text,
            string sourceLanguage,
            string targetLanguage)
        {
            command.Parameters.AddWithValue(
                "$text",
                text.Trim()
            );

            command.Parameters.AddWithValue(
                "$source",
                sourceLanguage.Trim().ToUpperInvariant()
            );

            command.Parameters.AddWithValue(
                "$target",
                targetLanguage.Trim().ToUpperInvariant()
            );
        }
    }
}
