#nullable enable
using System;

namespace VoxelMining.TestCli;

public static class Program
{
    public static int Main()
    {
        int failed = TestSuite.Run(Console.Out);
        return failed == 0 ? 0 : 1;
    }
}
