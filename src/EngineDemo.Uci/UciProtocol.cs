using EngineDemo.Core.Board;
using EngineDemo.Core.Notation;
using EngineDemo.Core.Search;
using System.Threading;

namespace EngineDemo.Uci;

public sealed class UciProtocol
{
    private readonly UciOutput _output;
    private Position _position = PositionFactory.CreateStandardInitialPosition();
    private readonly object _searchLock = new();
    private CancellationTokenSource? _searchCancellation;
    private Task<SearchResult>? _activeSearch;
    private long _searchGeneration;
    private bool _terminalBestmoveEmitted;
    private TranspositionTable _transpositionTable = new(16384);

    public UciProtocol(UciOutput output)
    {
        _output = output ?? throw new ArgumentNullException(nameof(output));
    }

    public Position CurrentPosition => _position;

    public void Handle(UciCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);

        switch (command.Command)
        {
            case "uci":
                _output.WriteProtocolLine("id name RgChess");
                _output.WriteProtocolLine("id author Rhaegar Cheng");
                _output.WriteProtocolLine("option name Hash type spin default 16 min 1 max 256");
                _output.WriteProtocolLine("option name Clear Hash type button");
                _output.WriteProtocolLine("uciok");
                break;
            case "isready":
                _output.WriteProtocolLine("readyok");
                break;
            case "ucinewgame":
                CancelAndAbandonActiveSearch();
                _position = PositionFactory.CreateStandardInitialPosition();
                _transpositionTable.Clear();
                break;
            case "position":
                CancelAndAbandonActiveSearch();
                HandlePosition(command.Arguments);
                break;
            case "setoption":
                HandleSetOption(command.Arguments);
                break;
            case "go":
                HandleGo(command.Arguments);
                break;
            case "stop":
                StopActiveSearch();
                break;
            case "quit":
                CancelAndAbandonActiveSearch();
                break;
        }
    }

    public async Task WaitForActiveSearchAsync()
    {
        Task<SearchResult>? search;
        lock (_searchLock)
        {
            search = _activeSearch;
        }

        if (search is not null)
        {
            await search;
        }
    }

    private void HandleGo(IReadOnlyList<string> arguments)
    {
        try
        {
            var limits = UciGoArguments.Parse(arguments).ParseSearchLimits();
            CancelAndAbandonActiveSearch();
            StartActiveSearch(limits);
        }
        catch (Exception exception) when (
            exception is FormatException
            || exception is ArgumentException)
        {
            _output.WriteDiagnostic(exception.Message);
        }
    }

    private void StartActiveSearch(SearchLimits limits)
    {
        CancellationTokenSource cancellation;
        Task<SearchResult> task;
        long generation;

        lock (_searchLock)
        {
            cancellation = new CancellationTokenSource();
            _searchCancellation = cancellation;
            _terminalBestmoveEmitted = false;
            generation = ++_searchGeneration;
            var position = _position;
            task = Task.Run(() =>
                IterativeDeepeningSearch.Search(
                    position,
                    limits,
                    cancellation.Token,
                    new StopwatchSearchTimeSource(),
                    _transpositionTable,
                    (depth, result) =>
                    {
                        var pv = string.Join(' ',
                            result.PrincipalVariation.Select(UciMove.Format));
                        var elapsedMilliseconds = result.Elapsed.TotalMilliseconds;
                        var time = Math.Max(0, (long)Math.Round(elapsedMilliseconds));
                        var nps = time > 0
                            ? (long)(result.Nodes * 1000.0 / time)
                            : 0;
                        _output.WriteProtocolLine(
                            $"info depth {depth} score cp {result.Score} nodes {result.Nodes} time {time} nps {nps} pv {pv}".TrimEnd());
                    }));
            _activeSearch = task;
        }

        _ = task.ContinueWith(
            completed =>
            {
                SearchResult result;
                try
                {
                    result = completed.Result;
                }
                catch
                {
                    return;
                }

                lock (_searchLock)
                {
                    if (_searchGeneration != generation
                        || _activeSearch != task
                        || _terminalBestmoveEmitted
                        || cancellation.IsCancellationRequested)
                    {
                        return;
                    }

                    _terminalBestmoveEmitted = true;
                    _activeSearch = null;
                    _searchCancellation = null;
                }

                if (result.BestMove is null)
                {
                    _output.WriteProtocolLine("bestmove 0000");
                }
                else
                {
                    _output.WriteProtocolLine(
                        $"bestmove {UciMove.Format(result.BestMove.Value)}");
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private void StopActiveSearch()
    {
        Task<SearchResult>? task;
        CancellationTokenSource? cancellation;
        lock (_searchLock)
        {
            task = _activeSearch;
            cancellation = _searchCancellation;
            if (task is null || cancellation is null)
            {
                return;
            }

            cancellation.Cancel();
            _activeSearch = null;
            _searchCancellation = null;
            _searchGeneration++;
        }

        SearchResult? result = null;
        try
        {
            task.Wait();
            if (task.IsCompletedSuccessfully)
            {
                result = task.Result;
            }
        }
        catch
        {
        }

        lock (_searchLock)
        {
            if (_terminalBestmoveEmitted)
            {
                return;
            }

            _terminalBestmoveEmitted = true;
        }

        if (result?.BestMove is null)
        {
            _output.WriteProtocolLine("bestmove 0000");
        }
        else
        {
            _output.WriteProtocolLine(
                $"bestmove {UciMove.Format(result.BestMove.Value)}");
        }
    }

    private void CancelAndAbandonActiveSearch()
    {
        Task<SearchResult>? task;
        CancellationTokenSource? cancellation;
        lock (_searchLock)
        {
            task = _activeSearch;
            cancellation = _searchCancellation;
            if (task is null)
            {
                return;
            }

            cancellation?.Cancel();
            _activeSearch = null;
            _searchCancellation = null;
            _searchGeneration++;
            _terminalBestmoveEmitted = false;
        }

        try
        {
            task.Wait();
        }
        catch
        {
        }
    }

    private void HandleSetOption(IReadOnlyList<string> arguments)
    {
        try
        {
            var setOption = UciSetOptionArguments.Parse(arguments);
            if (setOption.Name == "Hash")
            {
                if (setOption.Value is null
                    || !int.TryParse(setOption.Value, out var megabytes)
                    || megabytes < 1
                    || megabytes > 256)
                {
                    throw new FormatException("Hash value must be an integer between 1 and 256 MB.");
                }

                CancelAndAbandonActiveSearch();
                var entryCapacity = Math.Clamp(
                    megabytes * 1024,
                    TranspositionTable.MinimumCapacity,
                    TranspositionTable.MaximumCapacity);
                _transpositionTable.Resize(entryCapacity);
            }
            else if (setOption.Name == "Clear Hash")
            {
                if (setOption.Value is not null)
                {
                    throw new FormatException("Clear Hash does not accept a value.");
                }

                CancelAndAbandonActiveSearch();
                _transpositionTable.Clear();
            }
            else
            {
                _output.WriteDiagnostic($"Unknown option: {setOption.Name}");
            }
        }
        catch (Exception exception) when (
            exception is FormatException
            || exception is ArgumentException)
        {
            _output.WriteDiagnostic(exception.Message);
        }
    }

    private void HandlePosition(IReadOnlyList<string> arguments)
    {
        try
        {
            var positionArguments = UciPositionArguments.Parse(arguments);
            var candidate = positionArguments.IsFen
                ? FenParser.Parse(string.Join(' ', positionArguments.FenFields))
                : PositionFactory.CreateStandardInitialPosition();

            foreach (var moveText in positionArguments.Moves)
            {
                var move = UciMove.Parse(candidate, moveText);
                candidate.MakeMove(move);
            }

            _position = candidate;
        }
        catch (Exception exception) when (
            exception is FormatException
            || exception is ArgumentException
            || exception is InvalidOperationException)
        {
            _output.WriteDiagnostic(exception.Message);
        }
    }
}
