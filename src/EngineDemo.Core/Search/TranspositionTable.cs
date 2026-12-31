using EngineDemo.Core.Board;

namespace EngineDemo.Core.Search;

public enum TranspositionBound : byte
{
    Exact,
    Lower,
    Upper
}

public readonly record struct TranspositionEntry(
    ulong Key,
    int Depth,
    int Score,
    TranspositionBound Bound,
    Move? BestMove,
    int HalfmoveClock,
    int Generation);

public sealed class TranspositionTable
{
    private TranspositionEntry[] _entries;
    private int _generation;

    public const int MinimumCapacity = 1024;
    public const int MaximumCapacity = 1048576;

    public TranspositionTable(int capacity)
    {
        if (capacity < MinimumCapacity || capacity > MaximumCapacity)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                capacity,
                $"Hash capacity must be between {MinimumCapacity} and {MaximumCapacity} entries.");
        }

        Capacity = capacity;
        _entries = new TranspositionEntry[capacity];
        _generation = 1;
    }

    public int Capacity { get; private set; }

    public void Resize(int capacity)
    {
        if (capacity < MinimumCapacity || capacity > MaximumCapacity)
        {
            throw new ArgumentOutOfRangeException(
                nameof(capacity),
                capacity,
                $"Hash capacity must be between {MinimumCapacity} and {MaximumCapacity} entries.");
        }

        Capacity = capacity;
        _entries = new TranspositionEntry[capacity];
        _generation++;
    }

    public void Clear()
    {
        Array.Clear(_entries);
        _generation++;
    }

    public void Store(
        ulong key,
        int depth,
        int score,
        TranspositionBound bound,
        Move? bestMove,
        int halfmoveClock)
    {
        var index = (int)(key & (uint)(Capacity - 1));
        _entries[index] = new TranspositionEntry(
            key,
            depth,
            score,
            bound,
            bestMove,
            halfmoveClock,
            _generation);
    }

    public bool TryGet(
        ulong key,
        int depth,
        int halfmoveClock,
        out TranspositionEntry entry)
    {
        var candidate = _entries[(int)(key & (uint)(Capacity - 1))];
        if (candidate.Key != key
            || candidate.Depth < depth
            || candidate.HalfmoveClock != halfmoveClock)
        {
            entry = default;
            return false;
        }

        entry = candidate;
        return true;
    }
}
