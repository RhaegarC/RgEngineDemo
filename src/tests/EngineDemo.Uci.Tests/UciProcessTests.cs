using System.Diagnostics;

namespace EngineDemo.Uci.Tests;

/// <summary>Reusable redirected child-process harness for UCI lifecycle tests.</summary>
public sealed class UciProcessTests
{
    /// <summary>Quit from the idle state exits cleanly without protocol or diagnostic output.</summary>
    [Fact]
    public void Process_QuitWhileIdleExitsCleanly()
    {
        var result = UciProcessHarness.Run("quit\n");

        Assert.True(result.Exited);
        Assert.Equal(0, result.ExitCode);
        Assert.Equal(string.Empty, result.StandardOutput);
        Assert.Equal(string.Empty, result.StandardError);
    }

    /// <summary>Repeated handshakes and quit cycles remain isolated and exit cleanly.</summary>
    [Fact]
    public void Process_RepeatedHandshakeQuitCyclesRemainClean()
    {
        for (var cycle = 0; cycle < 3; cycle++)
        {
            var result = UciProcessHarness.Run("uci\nisready\nquit\n");

            Assert.True(result.Exited);
            Assert.Equal(0, result.ExitCode);
            Assert.Equal(
                "id name RgChess" + Environment.NewLine
                + "id author Rhaegar Cheng" + Environment.NewLine
                + "option name Hash type spin default 16 min 1 max 256" + Environment.NewLine
                + "option name Clear Hash type button" + Environment.NewLine
                + "uciok" + Environment.NewLine
                + "readyok" + Environment.NewLine,
                result.StandardOutput);
            Assert.Equal(string.Empty, result.StandardError);
        }
    }

    /// <summary>An infinite search stops promptly and emits exactly one bestmove.</summary>
    [Fact]
    public void Process_InfiniteSearchStopEmitsOneBestmove()
    {
        var result = UciProcessHarness.Run("go infinite\nstop\nquit\n");

        Assert.True(result.Exited);
        Assert.Equal(0, result.ExitCode);
        var lines = result.StandardOutput
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(lines, line => line.StartsWith("bestmove ", StringComparison.Ordinal));
        Assert.Equal(string.Empty, result.StandardError);
    }

    private sealed record ProcessResult(
        bool Exited,
        int ExitCode,
        string StandardOutput,
        string StandardError);

    private static class UciProcessHarness
    {
        public static ProcessResult Run(string input)
        {
            var repositoryRoot = FindRepositoryRoot();
            var executable = Path.Combine(
                repositoryRoot,
                "src",
                "EngineDemo.Uci",
                "bin",
                "Debug",
                "net10.0",
                "EngineDemo.Uci.dll");
            Assert.True(File.Exists(executable), $"UCI executable was not found at {executable}");

            var startInfo = new ProcessStartInfo("dotnet")
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                WorkingDirectory = repositoryRoot
            };
            startInfo.ArgumentList.Add(executable);

            using var process = Process.Start(startInfo);
            Assert.NotNull(process);
            process.StandardInput.Write(input);
            process.StandardInput.Close();

            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();
            var exited = process.WaitForExit(5000);
            if (exited)
            {
                process.WaitForExit();
            }

            stdoutTask.Wait();
            stderrTask.Wait();
            return new ProcessResult(
                exited,
                exited ? process.ExitCode : -1,
                stdoutTask.Result,
                stderrTask.Result);
        }

        private static string FindRepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "src", "EngineDemo.Uci", "EngineDemo.Uci.csproj")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Could not find the RgEngineDemo repository root.");
        }
    }
}
