# SoA row reference prototype

With `DOTNET_ExperimentalSoa=1` and `DOTNET_ReadyToRun=0`, the JIT can lower a local `ref Ticket row = ref tickets[index]` to an array reference and a checked index. The array and index are evaluated when the reference is created. Whole-row reads and writes operate on the same logical array element. An address of a single field within the row can use the existing managed byref representation.

The local form tracks named row references in standalone methods through branches, joins and loops, including reassignment directly from another SoA array element. The array and index live in JIT locals shared by the basic blocks. Every assignment to a tracked local must capture a row from the same SoA element type. It recognizes whole-row loads, stores with a single argument or local load on the right-hand side, and basic field reads, writes and address loads. The JIT also recognizes a Release IL pattern that keeps the reference on the evaluation stack for two consecutive field stores. Each store uses the address of its own field.

Methods that use this local form require initialized locals, and currently compile without OSR. Methods with exception handlers are outside this stage of the prototype.

Passing or returning the whole-row reference is outside the prototype. Other IL patterns can still fail with `PlatformNotSupportedException`. The prototype does not change the calling convention for managed references, Span behavior or sorting.

Compile `SoaRowRefSmoke.cs` as a standalone executable with the SDK C# compiler and a reference to the experimental build's `System.Private.CoreLib.dll`. Run it with that build's `corerun.exe` with `DOTNET_TieredCompilation` set to 0 and 1, and repeat with `/optimize-` and `/optimize+`. With experimental SoA disabled, pass `expect-aos` to verify the ordinary array behavior.
