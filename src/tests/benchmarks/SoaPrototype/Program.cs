using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Engines;
using BenchmarkDotNet.Jobs;
using BenchmarkDotNet.Running;
using BenchmarkDotNet.Toolchains.InProcess.NoEmit;
using Perfolizer.Horology;

[assembly: SupportedOSPlatform("windows")]

namespace SoaPrototype
{
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class SoaAttribute : Attribute;

    internal static class Program
    {
        internal static nint Affinity;
        internal static string Mode = "";

        public static void Main(string[] args)
        {
            if (args.Length < 2 || args[1] is not ("main-aos" or "pr-aos" or "pr-soa"))
                throw new ArgumentException("Usage: <P-core-mask-hex> main-aos|pr-aos|pr-soa [BenchmarkDotNet arguments]");

            Affinity = (nint)long.Parse(args[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            Mode = args[1];
            using var process = Process.GetCurrentProcess();
            process.ProcessorAffinity = Affinity;
            VerifyAffinity();
            Console.WriteLine($"Affinity: 0x{Affinity:X}");
            AppContext.SetSwitch("System.Collections.ExperimentalPriorityQueueColumns", Mode == "pr-soa");

            var config = ManualConfig.Create(DefaultConfig.Instance)
                .WithArtifactsPath(System.IO.Path.Combine("BenchmarkDotNet.Artifacts", Mode))
                .AddJob(Job.ShortRun.WithId(Mode).WithToolchain(InProcessNoEmitToolchain.Default)
                    .WithWarmupCount(3).WithIterationCount(7).WithIterationTime(TimeInterval.FromMilliseconds(100)));
            BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args[2..], config);
        }

        internal static void VerifyAffinity()
        {
            using var process = Process.GetCurrentProcess();
            if (Affinity == 0 || process.ProcessorAffinity != Affinity)
                throw new InvalidOperationException("The effective processor affinity differs from the requested P-core mask.");
        }
    }

    [MemoryDiagnoser]
    public class OrdinaryCode
    {
        private int[] _source = null!;
        private int[] _target = null!;
        private int[] _probes = null!;

        [GlobalSetup]
        public void Setup()
        {
            Program.VerifyAffinity();
            _source = Enumerable.Range(0, 32768).ToArray();
            _target = new int[_source.Length];
            var random = new Random(123);
            _probes = Enumerable.Range(0, 512).Select(_ => random.Next(_source.Length)).ToArray();
        }

        [Benchmark]
        public int ArrayCopy()
        {
            Array.Copy(_source, _target, _source.Length);
            return _target[^1];
        }

        [Benchmark]
        public int ArrayBinarySearch()
        {
            int result = 0;
            foreach (int key in _probes)
                result += Array.BinarySearch(_source, key);
            return result;
        }

        [Benchmark]
        public int LinqCount() => _source.Count(static value => value > 16384);

        [Benchmark]
        public int SpanCopy()
        {
            _source.AsSpan().CopyTo(_target);
            return _target[^1];
        }
    }

    [MemoryDiagnoser]
    public class ColumnOperations
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Ticket : IComparable<Ticket>
        {
            public long Id;
            [Soa] public int Station;
            [Soa] public long Distance;
            [Soa] public decimal Cost;

            public readonly int CompareTo(Ticket other) => Cost.CompareTo(other.Cost);
        }

        private Ticket[] _source = null!;
        private Ticket[] _target = null!;
        private Ticket[] _probes = null!;

        [GlobalSetup]
        public void Setup()
        {
            Program.VerifyAffinity();
            const int length = 262144;
            _source = new Ticket[length];
            _target = new Ticket[length];
            for (int i = 0; i < length; i++)
                _source[i] = new Ticket { Id = i, Station = i & 127, Distance = i, Cost = 2 * i };

            var random = new Random(123);
            _probes = new Ticket[512];
            for (int i = 0; i < _probes.Length; i++)
            {
                int index = random.Next(length);
                _probes[i].Cost = 2 * index + (i & 1);
                int expected = (i & 1) == 0 ? index : ~(index + 1);
                if (Array.BinarySearch(_source, _probes[i]) != expected)
                    throw new InvalidOperationException("Unexpected binary search result.");
            }

            nint stride = System.Runtime.CompilerServices.Unsafe.ByteOffset(ref _source[0].Distance, ref _source[1].Distance);
            if ((stride == sizeof(long)) != (Program.Mode == "pr-soa"))
                throw new InvalidOperationException("The array layout differs from the requested benchmark mode.");
        }

        [Benchmark]
        public long LinqSum() => _source.Sum(static row => row.Distance);

        [Benchmark]
        public int LinqCount() => _source.Count(static row => row.Distance > 131072L);

        [Benchmark]
        public int ArrayBinarySearch()
        {
            int result = 0;
            foreach (Ticket key in _probes)
                result += Array.BinarySearch(_source, key);
            return result;
        }

        [Benchmark]
        public long SpanCopy()
        {
            _source.AsSpan().CopyTo(_target);
            return _target[^1].Id;
        }
    }

    [MemoryDiagnoser]
    public class QueueOperations
    {
        private (int Element, int Priority)[] _items = null!;
        private PriorityQueue<int, int> _queue = null!;

        [GlobalSetup]
        public void Setup()
        {
            Program.VerifyAffinity();
            var random = new Random(123);
            _items = new (int, int)[8192];
            for (int i = 0; i < _items.Length; i++)
                _items[i] = (i, random.Next());
            _queue = new PriorityQueue<int, int>(_items.Length);
        }

        [Benchmark]
        public long EnqueueRangeAndDrain()
        {
            _queue.EnqueueRange(_items);
            long result = 0;
            while (_queue.TryDequeue(out _, out int priority))
                result += priority;
            return result;
        }
    }
}
