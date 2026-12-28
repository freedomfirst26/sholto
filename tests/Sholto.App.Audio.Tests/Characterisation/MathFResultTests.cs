using System.Globalization;
using Sholto.TestSupport.Platform;
using Sholto.TestSupport.Platform.Repository;

namespace Sholto.App.Audio.Tests.Characterisation;

/// <summary>The exact results of the maths functions the effects call while rendering, as recorded in
/// <c>mathf-table.txt</c> (function, input bits, result bits, then both in decimal for reading).</summary>
public sealed class MathFResultTests
{
    [LinuxOnlyFact("The table is what glibc 2.39's tanhf, tanf, expf, logf and powf return.")]
    public void EveryRowOfTheTableStillHolds()
    {
        string table = new RepoFolder().Combine("tests", "Sholto.App.Audio.Tests", "Characterisation", "mathf-table.txt");
        var failures = new List<string>();
        int rows = 0;
        foreach (string line in File.ReadLines(table))
        {
            var field = line.Split(' ');
            var input = field[1].Split(',').Select(Float).ToArray();
            float actual = field[0] switch
            {
                "tanh" => MathF.Tanh(input[0]),
                "tan" => MathF.Tan(input[0]),
                "exp" => MathF.Exp(input[0]),
                "log" => MathF.Log(input[0]),
                "pow" => MathF.Pow(input[0], input[1]),
                _ => throw new InvalidDataException($"unknown function in '{line}'"),
            };
            rows++;
            if (BitConverter.SingleToInt32Bits(actual) != BitConverter.SingleToInt32Bits(Float(field[2])))
                failures.Add($"{line} -> got {actual:R}");
        }
        Assert.True(rows > 50, "the table is missing rows");
        Assert.True(failures.Count == 0, string.Join('\n', failures));
    }

    private float Float(string hex) => BitConverter.Int32BitsToSingle(int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
}
