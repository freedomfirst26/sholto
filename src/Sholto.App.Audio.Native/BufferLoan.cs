using System.Runtime.InteropServices;
using Sholto.App.Analysis.Pooling;

namespace Sholto.App.Audio.Native;

/// <summary>One array lent to the library: pinned, with its own reference so that the pool cannot have it back.</summary>
internal readonly record struct BufferLoan(PooledBuffer<float> Buffer, GCHandle Pin);
