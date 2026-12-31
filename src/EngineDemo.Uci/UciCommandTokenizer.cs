using System.Globalization;
using EngineDemo.Core.Search;

namespace EngineDemo.Uci;

public sealed record UciCommand(string Command, IReadOnlyList<string> Arguments);

public static class UciCommandTokenizer
{
    public static UciCommand? Parse(string line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var tokens = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            return null;
        }

        return new UciCommand(tokens[0], Array.AsReadOnly(tokens[1..]));
    }
}

public sealed record UciPositionArguments(
    bool IsFen,
    IReadOnlyList<string> FenFields,
    IReadOnlyList<string> Moves)
{
    public static UciPositionArguments Parse(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        if (arguments.Count == 0)
        {
            throw new FormatException("The position command requires a position specifier.");
        }

        if (arguments[0] == "startpos")
        {
            if (arguments.Count == 1)
            {
                return new UciPositionArguments(false, Array.Empty<string>(), Array.Empty<string>());
            }

            if (arguments[1] != "moves")
            {
                throw new FormatException("Expected 'moves' after the start position.");
            }

            return new UciPositionArguments(false, Array.Empty<string>(), Copy(arguments, 2));
        }

        if (arguments[0] != "fen")
        {
            throw new FormatException("Expected 'startpos' or 'fen' after the position command.");
        }

        const int fenFieldCount = 6;
        var firstMoveOrEnd = fenFieldCount + 1;
        if (arguments.Count < firstMoveOrEnd)
        {
            throw new FormatException("A FEN position requires six fields.");
        }

        var fenFields = Copy(arguments, 1, fenFieldCount);
        if (arguments.Count == firstMoveOrEnd)
        {
            return new UciPositionArguments(true, fenFields, Array.Empty<string>());
        }

        if (arguments[firstMoveOrEnd] != "moves")
        {
            throw new FormatException("Expected 'moves' after the six FEN fields.");
        }

        return new UciPositionArguments(true, fenFields, Copy(arguments, firstMoveOrEnd + 1));
    }

    private static IReadOnlyList<string> Copy(IReadOnlyList<string> source, int start, int? count = null)
    {
        var length = count ?? (source.Count - start);
        var copy = new string[length];
        for (var index = 0; index < length; index++)
        {
            copy[index] = source[start + index];
        }

        return Array.AsReadOnly(copy);
    }
}

public sealed record UciGoArguments(IReadOnlyList<string> Arguments)
{
    public static UciGoArguments Parse(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        var copy = new string[arguments.Count];
        for (var index = 0; index < arguments.Count; index++)
        {
            copy[index] = arguments[index];
        }

        return new UciGoArguments(Array.AsReadOnly(copy));
    }

    public SearchLimits ParseSearchLimits()
    {
        if (Arguments.Count == 0)
        {
            throw new FormatException("go requires one supported limit.");
        }

        if (Arguments.Count == 1 && Arguments[0] == "infinite")
        {
            return SearchLimits.Infinite();
        }

        if (Arguments.Count != 2)
        {
            throw new FormatException("go supports only one depth, movetime, or infinite limit.");
        }

        if (Arguments[0] == "depth")
        {
            if (!int.TryParse(
                    Arguments[1],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var depth)
                || depth < 1)
            {
                throw new FormatException("go depth requires a positive decimal integer.");
            }

            return SearchLimits.ForDepth(depth);
        }

        if (Arguments[0] == "movetime")
        {
            if (!int.TryParse(
                    Arguments[1],
                    NumberStyles.None,
                    CultureInfo.InvariantCulture,
                    out var milliseconds)
                || milliseconds < 1)
            {
                throw new FormatException("go movetime requires a positive decimal integer.");
            }

            return SearchLimits.ForMoveTime(TimeSpan.FromMilliseconds(milliseconds));
        }

        throw new FormatException("Unknown or unsupported go limit.");
    }
}

public sealed record UciSetOptionArguments(string Name, string? Value)
{
    public static UciSetOptionArguments Parse(IReadOnlyList<string> arguments) =>
        UciSetOptionArgumentsParser.Parse(arguments);
}

public static class UciSetOptionArgumentsParser
{
    public static UciSetOptionArguments Parse(IReadOnlyList<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        if (arguments.Count == 0)
        {
            throw new FormatException("setoption requires 'name'.");
        }

        if (arguments[0] != "name")
        {
            throw new FormatException("Expected 'name' after setoption.");
        }

        if (arguments.Count == 1)
        {
            throw new FormatException("setoption requires an option name.");
        }

        var valueIndex = -1;
        for (var index = 1; index < arguments.Count; index++)
        {
            if (arguments[index] == "value")
            {
                valueIndex = index;
                break;
            }
        }

        var nameEnd = valueIndex >= 0 ? valueIndex : arguments.Count;
        if (nameEnd == 1)
        {
            throw new FormatException("setoption requires an option name.");
        }

        var name = string.Join(' ', arguments.Skip(1).Take(nameEnd - 1));
        if (valueIndex < 0)
        {
            return new UciSetOptionArguments(name, null);
        }

        if (valueIndex == arguments.Count - 1)
        {
            throw new FormatException("setoption value requires a value.");
        }

        var value = string.Join(' ', arguments.Skip(valueIndex + 1));
        return new UciSetOptionArguments(name, value);
    }
}
