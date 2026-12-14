using System.Collections.Concurrent;
using System.Text.Json;

namespace AddisEats.Api.Notifications;

public sealed class NotificationDeadLetterStore
{
    private readonly object _gate = new();
    private readonly ConcurrentQueue<NotificationDeadLetter> _letters = new();
    private readonly string _path;

    public NotificationDeadLetterStore(IWebHostEnvironment environment)
    {
        string outbox = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "outbox"));
        Directory.CreateDirectory(outbox);
        _path = Path.Combine(outbox, "dead-letters.jsonl");

        if (!File.Exists(_path))
            return;

        foreach (string line in File.ReadLines(_path))
        {
            NotificationDeadLetter? letter = JsonSerializer.Deserialize<NotificationDeadLetter>(line);
            if (letter is null)
                throw new InvalidDataException("A dead-letter row could not be read.");
            _letters.Enqueue(letter);
        }
    }

    public void Add(NotificationDeadLetter letter)
    {
        lock (_gate)
        {
            File.AppendAllText(_path, JsonSerializer.Serialize(letter) + Environment.NewLine);
            _letters.Enqueue(letter);
        }
    }

    public IReadOnlyList<NotificationDeadLetter> GetAll() => _letters.ToArray();
}
