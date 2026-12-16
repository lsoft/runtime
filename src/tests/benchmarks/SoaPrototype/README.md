# SoA prototype benchmarks

These BenchmarkDotNet tests compare a CoreCLR build from `main` with a build from the prototype branch. Prepare a separate Windows x64 Core_Root for each build. Each root needs its matching VM, JIT, CoreLib, and libraries, including System.Linq and System.Collections.

Build the benchmark from a directory outside the runtime checkout so the installed SDK can target .NET 10. Pass the project path explicitly.

```powershell
dotnet build <project-path> -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false
```

Run each configuration in a fresh `corerun` process. The in-process BenchmarkDotNet toolchain measures the selected CoreCLR directly. Use the same benchmark binaries, P-core mask, and runtime settings for every run. The runner applies and verifies its affinity before benchmarking.

```powershell
$env:DOTNET_ReadyToRun = '0'
$env:DOTNET_TieredCompilation = '0'
$env:DOTNET_ExperimentalSoa = '0'
& <main-core-root>/corerun.exe <benchmark-dll> <P-core-mask-hex> main-aos --filter '*'
& <prototype-core-root>/corerun.exe <benchmark-dll> <P-core-mask-hex> pr-aos --filter '*'

$env:DOTNET_ExperimentalSoa = '1'
& <prototype-core-root>/corerun.exe <benchmark-dll> <P-core-mask-hex> pr-soa --filter '*'
```

If the Core_Root contains a different version of Roslyn, copy the benchmark output's `Microsoft.CodeAnalysis.dll` and `Microsoft.CodeAnalysis.CSharp.dll` into the two test roots so BenchmarkDotNet loads the versions it was compiled against.

`OrdinaryCode` uses only unmarked primitive arrays. `ColumnOperations` uses 262,144 identical tickets in all three configurations and verifies the expected field stride before timing. A binary-search operation is a batch of 512 deterministic queries with equal counts of hits and misses. `QueueOperations` measures adding and removing 8,192 items with predetermined priorities. Data preparation is outside the measured methods. These tests cover selected steady-state operations with tiering disabled.
