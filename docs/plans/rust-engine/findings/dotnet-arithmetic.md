# What .NET's arithmetic really does (W1-B)

For everyone porting sound code. Established by running programs, not by reading documentation.

## Answers

1. **`Vector256.Sum` adds adjacent pairs:** `((x0+x1)+(x2+x3)) + ((x4+x5)+(x6+x7))`. Same in every configuration tried, including with hardware intrinsics off.
2. **Level A (bit-identical) is reachable for the sinc read.** A scalar Rust copy of `PolyphaseSincReader` using that order matched the C# output in all 89,420 samples, and every playhead position. Do not use level B for W2-R1.
3. **Do not use a sequential sum** (`iter().sum()`): 45,095 of the 89,420 samples then differ, by up to 3.6e-7.
4. **No fused multiply-add.** `a * b + c` is rounded twice, scalar and `Vector256`. Write it the same way in Rust and never call `mul_add`.
5. **For identical maths results, Rust must call the system maths library** (`tanhf`, `tanf`, `expf`, `logf`, `powf`, which is what `f32::tanh`, `tan`, `exp`, `ln`, `powf` call with `std`). Those matched .NET in 2,000,000 of 2,000,000 inputs each. **The `libm` crate does not match** (table below), so anything computed with it can only meet level C.
6. **`Vector.Dot` depends on the machine** (below). It is used only in `Stems/StemMixtureCheck.cs`, which is analysis, not sound.

## A conflict with the plan (for the integrator)

The plan (section 5) takes maths from the `libm` crate, and `sholto-dsp` is `no_std` and forbids `unsafe`. So it cannot call the system `tanhf` itself. Either the maths functions are handed to `sholto-dsp` by a crate that has `std` (a trait or function pointers), or the effects that use them are held to level C (within 1e-4). The varispeed read and its kernel need no maths library at run time, but building the kernel table needs `sin` (double): with the system `sin` all 24,610 table values matched.

## Lane order, measured

200,000 random vectors; the number is how often each formula gave exactly the same bits.

```
Vector256.Sum:
     108359/200000  sequential ((((x0+x1)+x2)+...)+x7)
     200000/200000  adjacent pairs ((x0+x1)+(x2+x3))+((x4+x5)+(x6+x7))
     103093/200000  halves first, pairs ((x0+x4)+(x1+x5))+((x2+x6)+(x3+x7))
     102928/200000  halves first, evens ((x0+x4)+(x2+x6))+((x1+x5)+(x3+x7))
     100565/200000  halves first, sequential
     152573/200000  each half sequential then add
```

A vector built by `acc += w * a`, as the reader does, gave the same result (200,000 of 200,000 for adjacent pairs).

| Configuration | `Vector<float>.Count` | `Vector256.Sum` | `Vector.Dot` |
|---|---|---|---|
| default (AVX2, AVX-512, FMA present) | 8 | adjacent pairs | adjacent pairs of 8 |
| `DOTNET_EnableAVX512=0` | 8 | adjacent pairs | adjacent pairs of 8 |
| `DOTNET_EnableFMA=0` | 8 | adjacent pairs | adjacent pairs of 8 (same fixed-vector value) |
| `DOTNET_EnableAVX2=0 DOTNET_EnableAVX512=0` | 4 | adjacent pairs | `(y0+y1)+(y2+y3)` over 4 |
| `DOTNET_EnableAVX=0` | 4 | adjacent pairs | `(y0+y1)+(y2+y3)` over 4 |
| `DOTNET_EnableHWIntrinsic=0` | 4 | adjacent pairs | **sequential** over 4 |
| `DOTNET_TieredCompilation=0`; also with `DOTNET_JitMinOpts=1` | 8 | adjacent pairs | adjacent pairs of 8 |

A sum of eight `-0.0` is `-0.0` with intrinsics and `+0.0` without. It does not matter in the reader, whose accumulators start at `+0.0`.

One fixed vector, `[1e8, 1, -1e8, 1, 3, 1e7, -1e7, 0.5]`: `Vector256.Sum` = 3 everywhere, a sequential sum = 4.5.

## Fused multiply-add, measured

```
a=b=1+2^-12, c=-(1+2^-11): a*b+c=0, fused=5.9604645E-08; fused results seen scalar=0 vector256=0 of 200000
```

In the reader itself: a lane-by-lane C# copy of both filters matched `PolyphaseSincReader` in all 1,024 samples at speeds 0.97, 1.0001, -0.5, 2.5 and -1.5, and the same copy with `MathF.FusedMultiplyAdd` differed in 372 to 944 of them (`Characterisation/ScalarSincRead.cs`).

## The reader in every configuration

Default, AVX-512 off, AVX2 off, FMA off, intrinsics off and tiered compilation off all produced the same bytes: 44,710 output frames (SHA-256 starts `2E775A5CE0A5CD2E`), kernel tables (`798952B4C089FB2F`). The reader is written with `Vector256` throughout, so a machine without AVX2 runs the same lane arithmetic.

## `MathF` against Rust

2,000,000 evenly spaced inputs per function, compared bit for bit with .NET.

| Function | Inputs | Rust `std` (system library) differs | `libm` crate 0.2.16 differs |
|---|---|---|---|
| `Tanh` | -8 to 8 | 0 | 96,239 (up to 3 ulp) |
| `Tan` | 0 to 1.55 | 0 | 281,897 (1 ulp) |
| `Exp` | -20 to 12 | 0 | 195,046 (1 ulp) |
| `Log` | 1e-6 to 30000 | 0 | 21,576 (1 ulp) |
| `Pow(2, x)` | 0 to 16 | 0 | 196,666 (1 ulp) |

The .NET results were identical under every configuration above, and with `GLIBC_TUNABLES=glibc.cpu.hwcaps=-AVX2,-FMA,-AVX512F` (I did not confirm that the setting changed which code glibc ran). Another glibc version was **not** tried. So compare the two engines on the same machine; `Characterisation/MathFResultTests.cs` will show if a CI machine disagrees.

## Double precision (`Math.*`)

The setup code of the EQ, limiter, filter sweep, key lock window, reverb and gain curves uses `Math.Sin`, `Cos`, `Exp`, `Tan`, `Pow`. Rust `std` against the `libm` crate, 2,000,000 inputs each (`sin`, `cos`, `tan`, `exp`, `log`, `pow(10, x)`): the `f64` results differ in 1% to 10% of inputs, but **none differed after rounding to `f32`**. A value that goes straight to `f32` is therefore safe with either. One that goes through more `f64` arithmetic first (biquad coefficient normalisation) could still differ in the last bit; that was not measured. (This compares Rust with Rust; that Rust `std` equals .NET was shown here only for `sin`, through the kernel tables.)

## Traps when translating (measured)

| Expression | C# | Rust, obvious spelling |
|---|---|---|
| `MathF.Max(1, NaN)`, either order; `Min` likewise | `NaN` | `f32::max` / `min` return `1` |
| `MathF.Round(2.5f)` | `2` (ties to even) | `round()` gives `3`; use `round_ties_even()` |
| `(int)` of NaN, 3e9, -3e9 | `0`, `int.MaxValue`, `int.MinValue` | `as i32` is the same |
| `MathF.Max(-0f, +0f)`, `Min(+0f, -0f)` | `+0`, `-0` | same here, but `f32::max` does not promise it |
| `Math.Clamp(NaN, 0, 1)` | `NaN` | `f32::clamp` also keeps NaN (documented, not measured) |

`Vector.Max` also returns NaN if either side is NaN (matters for the peak meter in `CueOutputRouter`).

## How this was run

A package-free .NET 10 console program (runtime 10.0.16) outside the repository, compiling the repository's own `SincKernel.cs` and `PolyphaseSincReader.cs` with stand-ins for `IOptions<T>`; a Rust program (rustc 1.97.0) holding the scalar copy of the reader; x86-64 Linux, glibc 2.39, Intel Xeon with AVX-512. ARM was not tried. `DOTNET_MaxVectorTBitWidth=512` (not a default) makes `Vector<float>` 16 wide; `Vector.Dot` was not measured there.

Kernel tables and reader speeds covered: 1x, 0.5x, ramps, reverse, reverse crossing zero speed, off the start of the track, 1.0001x, 1.06x, 2.5x to 3.5x, -4x to -1.5x, 8x and -8x.

## `MathF` table

Columns: function, input bits, result bits, input, result. Pinned by `tests/Sholto.App.Audio.Tests/Characterisation`.

```
tanh 00000000 00000000 0 0
tan 00000000 00000000 0 0
exp 00000000 3F800000 0 1
tanh 33D6BF95 33D6BF96 1E-07 1.0000001E-07
tan 33D6BF95 33D6BF95 1E-07 1E-07
exp 33D6BF95 3F800001 1E-07 1.0000001
log 33D6BF95 C180F1DC 1E-07 -16.118095
tanh 3A83126F 3A83126C 0.001 0.0009999997
tan 3A83126F 3A831272 0.001 0.0010000004
exp 3A83126F 3F8020C9 0.001 1.0010005
log 3A83126F C0DD0C55 0.001 -6.9077554
tanh 3DCCCCCD 3DCC1EBC 0.1 0.099667996
tan 3DCCCCCD 3DCD7C44 0.1 0.100334674
exp 3DCCCCCD 3F8D763E 0.1 1.105171
log 3DCCCCCD C0135D8E 0.1 -2.3025851
tanh 3E800000 3E7ACBF5 0.25 0.24491866
tan 3E800000 3E82BC2D 0.25 0.25534192
exp 3E800000 3FA45AF2 0.25 1.2840254
log 3E800000 BFB17218 0.25 -1.3862944
tanh 3F000000 3EEC9A9F 0.5 0.46211717
tan 3F000000 3F0BDA7B 0.5 0.5463025
exp 3F000000 3FD3094C 0.5 1.6487212
log 3F000000 BF317218 0.5 -0.6931472
tanh 3F3504F3 3F1BDE35 0.70710677 0.60885936
tan 3F3504F3 3F5AC132 0.70710677 0.8545104
exp 3F3504F3 4001CCA3 0.70710677 2.028115
log 3F3504F3 BEB17219 0.70710677 -0.34657362
tanh 3F800000 3F42F7D6 1 0.7615942
tan 3F800000 3FC75923 1 1.5574077
exp 3F800000 402DF854 1 2.7182817
log 3F800000 00000000 1 0
tanh 3FC00000 3F67B7CC 1.5 0.90514827
tan 3FC00000 41619F6B 1.5 14.10142
exp 3FC00000 408F69FF 1.5 4.481689
log 3FC00000 3ECF991F 1.5 0.4054651
tanh 40000000 3F76CA83 2 0.9640276
tan 40000000 C00BD7B1 2 -2.1850398
exp 40000000 40EC7326 2 7.389056
log 40000000 3F317218 2 0.6931472
tanh 40400000 3F7EBBE9 3 0.9950548
tan 40400000 BE11F7B9 3 -0.14254655
exp 40400000 41A0AF2E 3 20.085537
log 40400000 3F8C9F54 3 1.0986123
tanh 40A00000 3F7FFA0D 5 0.9999092
tan 40A00000 C0585A5C 5 -3.380515
exp 40A00000 431469C5 5 148.41316
log 40A00000 3FCE0210 5 1.609438
tanh 41200000 3F800000 10 1
tan 41200000 3F25FAFA 10 0.64836085
exp 41200000 46AC14EE 10 22026.465
log 41200000 40135D8E 10 2.3025851
tanh 41A00000 3F800000 20 1
tan 41A00000 400F2DA5 20 2.237161
exp 41A00000 4DE75844 20 485165200
log 41A00000 403FBA14 20 2.9957323
tanh BF000000 BEEC9A9F -0.5 -0.46211717
tan BF000000 BF0BDA7B -0.5 -0.5463025
exp BF000000 3F1B4598 -0.5 0.60653067
tanh BF800000 BF42F7D6 -1 -0.7615942
tan BF800000 BFC75923 -1 -1.5574077
exp BF800000 3EBC5AB2 -1 0.36787945
tanh C0400000 BF7EBBE9 -3 -0.9950548
tan C0400000 3E11F7B9 -3 0.14254655
exp C0400000 3D4BED86 -3 0.049787067
pow 40000000,3F000000 3FB504F3 2,0.5 1.4142135
pow 40000000,40400000 41000000 2,3 8
pow 40000000,40E9999A 431D9625 2,7.3 157.5865
pow 40000000,41700000 47000000 2,15 32768
pow 42000000,00000000 3F800000 32,0 1
pow 42000000,3E800000 401837F0 32,0.25 2.3784142
pow 42000000,3F000000 40B504F3 32,0.5 5.656854
pow 42000000,3F451EB8 4166B859 32,0.77 14.420007
pow 42000000,3F800000 42000000 32,1 32
pow 41200000,BE99999A 3F004DCE 10,-0.3 0.5011872
pow 3F000000,3DCCCCCD 3F6EDB40 0.5,0.1 0.933033
pow 42400000,3EA8F5C3 40659C00 48,0.33 3.5876465
```
