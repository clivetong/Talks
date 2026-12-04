# Some talks from .NET Conf 2026 (November 10-13)

---

## What are we covering?

We're going to look at four sessions from the recent .NET Conf 2026 - one on performance, one on Aspire (not ~~.NET~~ Aspire) and one on security - and point out some of the things I thought were interesting.

---

These are the talks from the [playlist](https://www.youtube.com/playlist?list=PLJL9Ln_f6sGM):

- [.NET Runtime vNext: Memory Safety and Runtime Async](https://www.youtube.com/watch?v=7udirOvQqLk&list=PLJL9Ln_f6sGM&index=15)
- [Moving dotnet Ahead (of Time)!](https://www.youtube.com/watch?v=d_2bTXnJQqQ&list=PLJL9Ln_f6sGM&index=4)
- [What’s New in Aspire for .NET Developers (and aspire in general)](https://www.youtube.com/watch?v=wVq9fIXsVWE&list=PLJL9Ln_f6sGM&index=10)
- [Async Rx.NET](https://www.youtube.com/watch?v=OJl-hgGrQg8&list=PLJL9Ln_f6sGM&index=53)

[Materials in this GH repo](https://github.com/dotnetConf/2026/tree/main/Technical)

---

## .NET Runtime vNext: Memory Safety and Runtime Async

The .NET Runtime is the source of many performance and security improvements that make your apps better. Runtime Async and the updated memory safety model are among the biggest changes we've ever delivered. Runtime Async moves async orchestration and codegen from the Roslyn compiler to the RyuJIT JIT compiler, to enable better performance. Memory safety adds more strict compile-enforcement and improved auditability for unsafe code use. These changes will be critical for the next generation of apps that get written and deployed.

---

### Ideas behind async changes

- make async cheaper
- don't require a source code change

- think using a MemoryStream - async or not for my general purpose code

---

### Runtime Async

- No IL state machines
- No ValueTask
- Near synchronous performance

---

```Csharp
using System.Threading.Tasks;

public class C {
    public async void M() {
        await Task.Delay(0);
    }
}
```

---

![Compiler async](images/oldstyle.png)

---

![Runtime async](images/newstyle.png)

---

### Some measurements

![synchronous completion](images/asyncsynchronous.png)

![exceptions](images/asyncexceptions.png)

---

### Making C# safer

Preview in .net 11 and defaults to safe compilation

```XML
<LangVersion>preview</LangVersion>
<MemorySafetyRulesVersion>2</MemorySafetyRulesVersion>
<AllowUnsafeBlocks>false</AllowUnsafeBlocks>
```

---

[Memory safety is the state of being protected from various software bugs and security vulnerabilities when dealing with memory access, such as buffer overflows and dangling pointers.](https://en.wikipedia.org/wiki/Memory_safety)

---

### Existing Enforcement

.NET enforces memory safety through compiler check, automatic memory management and safety-aware code generation.

---

### Unsafe is a contract

C# has escape hatches like P/Invoke and pointers.

UnsafeV2 lets you mark methods unsafe when requirements leak out

```CSharp
// Before
public static string PtrToStringAnsi(IntPtr ptr, int len);

// Now you have to opt-in
public static unsafe string PtrToStringAnsi(IntPtr ptr, int len);
```

[If you use an escape hatch, let your callers know]

---

```mermaid
flowchart RL
    A["Unsafe member declares obligation"]
    B["Caller is unable to discharge"]
    C["Caller discharges obligations"]
    D["Unsafe caller"]
    E["Safe caller"]

    B --> A
    C --> A
    D --> B
    E --> C

    classDef unsafe fill:#5599ff,stroke:#5599ff,color:#fff
    classDef safe fill:#008000,stroke:#008000,color:#fff
    class A,B,D unsafe
    class C,E safe
```

---

```Csharp
// Safe API: valid buffer and bounded read
public static string DecodeAnsi(
    ReadOnlySpan<byte> bytes)
{
    if (bytes.IsEmpty)
        return string.Empty;

    unsafe
    {
        // Pin during the unmanaged read
        fixed (byte* ptr = bytes)
        {
            return Marshal.PtrToStringAnsi(
                (IntPtr)ptr, bytes.Length);
        }
    }
}
```

---

ps: fields can be marked unsafe too

---

### Unsafe in documentation

```csharp
/// <safety>
/// Caller must pass sizeof(T) readable bytes containing
/// a byte-convertible T.
/// </safety>
```

---

### Unsafe expressions

```csharp
public static ulong ToUInt64(ReadOnlySpan<byte> value)
{
    if (value.Length < sizeof(ulong))
        ThrowHelper.ThrowArgumentOutOfRangeException(
            ExceptionArgument.value);

    return unsafe(Unsafe.ReadUnaligned<ulong>(
        ref MemoryMarshal.GetReference(value)));
}
```

---

This is taking some of the Rust concepts and implementing them in C#. (Swift did the same thing)

---

## Moving dotnet Ahead (of Time)

In .NET 11, the `dotnet` CLI is a native app - it's snappy, responsive, and flexible! It took a lot of work to get there, and we learned about some 'gotchas' along the way, so we want to show you our process so that you can make excellent NAOT apps too!

---

### First - the numbers

```mermaid
%%{init: {"xyChart": {"height": 300}, "themeVariables": {"xyChart": {"plotColorPalette": "#999999, #3b1fe0"}}}}%%
xychart-beta horizontal
    title "Managed vs Native AOT (ms)"
    x-axis ["dotnet --version", "dotnet tool list --local", "dotnet user-secrets list"]
    y-axis "milliseconds" 0 --> 150
    bar [118.1, 121.1, 141.9]
    bar [32.7, 32.1, 53.9]
```

---

### Efficiency compounds

```mermaid
%%{init: {"xyChart": {"height": 250}, "themeVariables": {"xyChart": {"plotColorPalette": "#999999, #3b1fe0"}}}}%%
xychart-beta horizontal
    title "Managed vs Native AOT (ms)"
    x-axis ["Three-command SDK inspection (-68.6%)", "Local-tool workflow (-62.9%)"]
    y-axis "milliseconds" 0 --> 400
    bar [374.3, 296.9]
    bar [117.6, 110.1]
```

- Three-command SDK inspection: `--version` + `tool list` + `user-secrets list`
- Local-tool workflow: `tool list` + `tool run aot-sample`

---

### How it fits together

```mermaid
flowchart LR
    A["<b>dotnet muxer</b><br/>Selects the SDK<br/>Honors SDK selection"]
    B["<b>SDK Native AOT library</b><br/>Loads as a library<br/>Parses and routes commands"]
    C["<b>Native fast path</b><br/>Runs eligible commands<br/>No CoreCLR startup"]
    D["<b>Managed CLI</b><br/>hostfxr starts CoreCLR<br/>Handles fallback in-process"]

    A --> B --> C --> D

    classDef aot fill:#3b1fe0,stroke:#3b1fe0,color:#fff
    class B aot
```

---

### Replacing what AOT can't do

```mermaid
flowchart LR
    A1["<b>Reflection-based discovery</b>"] --> B1["Known types + generated metadata / explicit registration"]
    A2["<b>Runtime code generation</b>"] --> B2["Static code paths where possible; managed boundary where needed"]
    A3["<b>Dynamic dependencies</b>"] --> B3["Accurate annotations, feature boundaries, reachable-code tests"]

    classDef left fill:#2a2a3a,stroke:#aaa,color:#fff
    classDef right fill:#2a2a3a,stroke:#3b1fe0,color:#ddd
    class A1,A2,A3 left
    class B1,B2,B3 right
```

---

### Areas that required work (AOT as a forcing function)

- **NuGet**: AOT-safe protocol/model paths; isolate dynamic restore behavior.
- **COM interop**: Built-in Windows COM uses runtime-generated IL stubs. Source-generated COM is an AOT-friendly option where supported.
- **MSBuild**: Improve AOT analysis and make dynamic/build extensibility boundaries visible.

And telemetry should not split because of the runtime path

---

### Tooling avalable to understand the size

Sizoscope/Sizospy

---

### Caring about size changes your design

- XML parsing
- Resource loading

- Builder patterns - hard to analyze and trim
- Runtime capability checks

---

### Testing is also hard

---

## What’s New in Aspire for .NET Developers

Last year, we told you that Aspire was for every developer - not just .NET developers. We've seen amazing adoption across all different languages, but of course, we have a special place in our heart for .NET. As we added new languages to Aspire, we challenged some of our early .NET-centric assumptions, and discovered a few ways to improve the experience we originally shipped. We're bringing some of these learnings back to the Aspire + .NET workflow, some which you can use today, and some coming very soon! Join Maddy and Damian from the Aspire team to learn how Aspire is better than ever for .NET

---

### Growth: ~50k to ~90k

![Aspire growth](images/aspiregrowth.png)

---

### Orchestrating what?

![Aspire growth](images/aspirewhat.png)

---

### What is Aspire today?

![Today](images/whatisaspiretoday.png)

---

The deploy story is new and is extensible. AWS added AWS support for example.

---

![.NET at ts core](images/dotnetatcore.png)

---

