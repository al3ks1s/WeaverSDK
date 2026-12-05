using System;
using System.IO;
using System.Linq;
using UnityEngine;

public class DotnetUtils
{
    public static string RunDotnetCommand(string command, string workingDirectory = null)
    {
        var exe = command.Split(" ").First();
        var args = string.Join(" ", command.Split(" ").Skip(1));

        Debug.Log($"Running {exe} with args {args}");

        var startInfo = new System.Diagnostics.ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = args,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        if (!string.IsNullOrEmpty(workingDirectory))
            if (Directory.Exists(workingDirectory))
                startInfo.WorkingDirectory = Path.GetFullPath(workingDirectory);

        using var process = new System.Diagnostics.Process { StartInfo = startInfo };
        var standardOutput = new System.Text.StringBuilder();
        var errorOutput = new System.Text.StringBuilder();

        process.OutputDataReceived += (sender, args) =>
        {
            if (!string.IsNullOrEmpty(args.Data))
                standardOutput.AppendLine(args.Data);
        };

        process.ErrorDataReceived += (sender, errorArgs) =>
        {
            if (!string.IsNullOrEmpty(errorArgs.Data))
            {
                errorOutput.AppendLine(errorArgs.Data);
            }
        };

        try
        {
            process.Start();
            process.BeginErrorReadLine();
            process.BeginOutputReadLine();

            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new Exception($"Dotnet command failed with exit code {process.ExitCode}. Error: {errorOutput}");
            }

        }
        catch (Exception e)
        {
            Debug.LogError($"Error running command {exe} {args} \n\n {e}");
            throw;
        }

        return standardOutput.ToString();
    }

    public static void OpenIDE(string csProjPath)
    {
        if (string.IsNullOrEmpty(csProjPath))
        {
            Debug.LogError($"No file provided");
            return;
        }

        if (!File.Exists(csProjPath)) { 
            Debug.LogError($"The file provided does not exist: {csProjPath}");
            return;
        }

        System.Diagnostics.Process.Start(Path.GetFullPath(csProjPath));
    }

}
