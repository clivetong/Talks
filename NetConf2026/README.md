# Some talks from .NET Conf 2026 (November 10-13)

---

## What are we covering?

Four sessions from the recent .NET Conf 2026.

---

These are the talks from the [playlist](https://www.youtube.com/playlist?list=PLJL9Ln_f6sGM):

- [.NET Runtime vNext: Memory Safety and Runtime Async](https://www.youtube.com/watch?v=7udirOvQqLk&list=PLJL9Ln_f6sGM&index=15) [(Materials)](https://github.com/dotnetConf/2026/tree/main/Technical/BRK014)
- [Moving dotnet Ahead (of Time)!](https://www.youtube.com/watch?v=d_2bTXnJQqQ&list=PLJL9Ln_f6sGM&index=4)  [(Materials)](https://github.com/dotnetConf/2026/tree/main/Technical/BRK003)
- [What’s New in Aspire for .NET Developers](https://www.youtube.com/watch?v=wVq9fIXsVWE&list=PLJL9Ln_f6sGM&index=10) [(Materials)](https://github.com/dotnetConf/2026/tree/main/Technical/BRK009)
- [Async Rx.NET](https://www.youtube.com/watch?v=OJl-hgGrQg8&list=PLJL9Ln_f6sGM&index=53)

---

## .NET Runtime vNext: Memory Safety and Runtime Async

The .NET Runtime is the source of many performance and security improvements that make your apps better. Runtime Async and the updated memory safety model are among the biggest changes we've ever delivered. Runtime Async moves async orchestration and codegen from the Roslyn compiler to the RyuJIT JIT compiler, to enable better performance. Memory safety adds more strict compile-enforcement and improved auditability for unsafe code use. These changes will be critical for the next generation of apps that get written and deployed.

---

### Ideas behind async changes

- make async cheaper
  - don't require a source code change
- think using a MemoryStream 
  - async or not for my general purpose code

---

### Runtime Async

- No IL state machines: the JIT generates the suspend/resume code
- No need to hand-optimise with ValueTask
- Near synchronous performance when an await completes synchronously (see measurements)

---

Take this ordinary async method. The next two slides show what it compiles to.

```Csharp
using System.Threading.Tasks;

public class C {
    public async Task<int> M() {
        await Task.Delay(0);
        return 42;
    }
}
```

---

![Compiler async](images/oldstyle.png)

---

![Runtime async](images/newstyle.png)

---

### Links

- [Async calling convention](https://github.com/dotnet/runtime/blob/main/docs/design/specs/runtime-async.md)
- [Public Api](https://github.com/dotnet/runtime/issues/114310)
- [Details of the extra argument](https://medium.com/@skyake/how-fast-is-net-11-runtime-async-b9c821529cd5)

---

### Turning it on (preview in .NET 11)

```XML
<EnablePreviewFeatures>true</EnablePreviewFeatures>
<Features>$(Features);runtime-async=on</Features>
```

No source changes: the same `async`/`await` code compiles differently.

See [`code/stacktraces`](code/stacktraces) for a project that flips it on and off.

---

### Some measurements

![synchronous completion](images/asyncsynchronous.png)

![exceptions](images/asyncexceptions.png)

---

### Other points

- less framework noise and cheaper resumes
- cleaner *live* stacks (debugger, dumps, profilers, `Environment.StackTrace`)
  - no `ExecutionContext.RunInternal` or `AsyncStateMachineBox.MoveNext` frames on each resume
  - note: `Exception.StackTrace` already looks the same in both modes
  - demo: `code/stacktraces` (`dotnet run` vs `dotnet run -p:RuntimeAsync=off`)

---

### More info

[See this article](https://blog.elmah.io/new-in-net-11-faster-asp-net-core-apis-with-runtime-async) and [this one](https://www.meziantou.net/runtime-async-benchmarks-dotnet-10-vs-dotnet-11.htm)

---

### And it looks odd in windbg as you get two for the price of one

```csharp
public class C
{
    static async Task Main()
    {
        var c = new C();
        await c.M();
    }
    public async Task<int> M()
    {
        System.Diagnostics.Debugger.Break();
        await Task.Delay(0);
        return 42;
    }
}
```

---

```bash
00007FFBF9EF0000 00007ffbf9e34710   NONE 0000000000000000 System.Object.Finalize()
00007FFBF9EF00A8 00007ffbf9e34728   NONE 0000000000000001 System.Object.ToString()
00007FFBF9EF0DF8 00007ffbf9e34740   NONE 0000000000000002 System.Object.Equals(System.Object)
00007FFBF9EF0E10 00007ffbf9e34798   NONE 0000000000000003 System.Object.GetHashCode()
00007FFBFA1103F0 00007ffbfa120490    JIT 0000000000000004 C..ctor()
00007FFBFA1102D0 00007ffbfa1203b0    JIT 0000000000000005 C.Main()
00007FFBFA110330 00007ffbfa1203e8    JIT 0000000000000006 C.Main()
0000000000000000 00007ffbfa120420   NONE 0000000000000007 C.M()
00007FFBFA110408 00007ffbfa120458    JIT 0000000000000008 C.M()
00007FFBFA1102A0 00007ffbfa1204a8    JIT 0000000000000009 C.()
```

The code for the C.Main are [external called](https://github.com/clivetong/Talks/tree/main/NetConf2026/assembly/main1.txt) and [internal called](https://github.com/clivetong/Talks/tree/main/NetConf2026/assembly/main2.txt).

---

### Making C# safer

Preview in .net 11 and defaults to safe compilation

```XML
<LangVersion>preview</LangVersion>
<MemorySafetyRulesVersion>2</MemorySafetyRulesVersion>
<AllowUnsafeBlocks>false</AllowUnsafeBlocks>
```

In the talk they didn't mention [updated-memory-safety-rules](https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-options/language?googsrc=ai-uk#enable-the-updated-memory-safety-rules)

```XML
<Features>$(Features);updated-memory-safety-rules</Features>
```

---

[Memory safety is the state of being protected from various software bugs and security vulnerabilities when dealing with memory access, such as buffer overflows and dangling pointers.](https://en.wikipedia.org/wiki/Memory_safety)

---

### Existing Enforcement

.NET enforces memory safety through compiler check, automatic memory management and safety-aware code generation.

---

```csharp
// Compiler rejects reads of uninitialized memory
int count;
Console.WriteLine(count); // error CS0165

// Casts are checked - no reinterpreting memory
object o = "text";
var stream = (Stream)o; // InvalidCastException

// GC reclaims unreachable objects
var names = new List<string>();
names = null;

// C# has automatic bounds checking
// JIT eliminates provably redundant bounds checks
static int Sum(int[] nums)
{
    int sum = 0;
    for (int i = 0; i < nums.Length; i++)
        sum += nums[i];
    return sum;
}
```

---

### Unsafe is a contract

Method-level unsafe marks a member as requires-unsafe.

- C# has escape hatches like P/Invoke and pointers.
- UnsafeV2 lets you mark methods unsafe when requirements leak out

```CSharp
// Before
public static string PtrToStringAnsi(IntPtr ptr, int len);

// Now you have to opt-in
public static unsafe string PtrToStringAnsi(IntPtr ptr, int len);
```

[If you use an escape hatch, let your callers know]

---

An unsafe member declares an obligation. Each caller either passes it on (and becomes unsafe itself) or discharges it by checking (and stays safe).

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
// Safe API: the caller can't get this wrong, because we discharge the
// obligation ourselves: valid buffer and bounded read
public static string DecodeAnsi(
    ReadOnlySpan<byte> bytes)
{
    if (bytes.IsEmpty)
        return string.Empty;

    // The unsafe block says: "I have met the obligations of the call below"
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

```Csharp
C:\Users\clive.tong\Documents\git\Talks\NetConf2026\code\unsafe [main ≡ +2 ~1 -0 !]> head -9 .\Program.cs | tail -1
    public unsafe static string DecodeAnsi(ReadOnlySpan<byte> bytes)    
C:\Users\clive.tong\Documents\git\Talks\NetConf2026\code\unsafe [main ≡ +2 ~0 -0 !]> tail -14 .\Program.cs
        if (bytes.IsEmpty)                 // check part of the obligation
            return string.Empty;

        // "I have met the obligations of the call below"
        //unsafe
        {
            fixed (byte* ptr = bytes)      // pointer is valid and pinned
            {
                return PtrToStringAnsi((IntPtr)ptr, bytes.Length); // length is bounded by the span
            }
        }
    }

C:\Users\clive.tong\Documents\git\Talks\NetConf2026\code\unsafe [main ≡ +2 ~0 -0 !]> dotnet build
Restore complete (0.1s)
  ConsoleApp2 net11.0 failed with 1 error(s) (0.2s)
    C:\Users\clive.tong\Documents\git\Talks\NetConf2026\code\unsafe\Program.cs(19,24): error CS9362: 'C.PtrToStringAnsi(nint, int)' must be used in an unsafe context because it is marked as 'unsafe'

Build failed with 1 error(s) in 0.3s
```

---

### Unsafe fields

Fields can be marked unsafe too. Reading or writing one is an obligation.

```csharp
public class Buffer
{
    private readonly byte[] _data;

    /// <safety>
    /// Must be less than or equal to _data.Length.
    /// </safety>
    private unsafe int _validLength;

    public Buffer(byte[] data)
    {
        _data = data;
        // Safe: the length is taken from the array itself
        unsafe { _validLength = data.Length; }
    }

    // Safe API: discharges the obligation by checking before the access
    public ReadOnlySpan<byte> Valid
    {
        get
        {
            // The unsafe block says: "I have met the obligations of the field access"
            unsafe { return _data.AsSpan(0, _validLength); }
        }
    }

    // Caller must keep the invariant, so the setter requires unsafe
    public unsafe void SetValidLength(int length) => _validLength = length;
}
```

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

### CLI usage goes to 11

```mermaid
%%{init: {"themeVariables": {"xyChart": {"plotColorPalette": "#00b4cc"}}}}%%
xychart-beta
    title "CLI usage (relative, read off the chart)"
    x-axis ["Jan 22", "Apr 22", "Jul 22", "Jan 23", "Apr 23", "Jul 23", "Jan 24", "Apr 24", "Jul 24", "Jan 25", "Apr 25", "Jul 25", "Jan 26", "May 26", "Sep 26"]
    y-axis "relative usage" 0 --> 100
    line [9, 13, 18, 20, 16, 23, 23, 26, 26, 23, 30, 56, 56, 69, 100]
```

Roughly flat for three years, then a steep climb from 2025.

---

### Some numbers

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

### What runs native today, and what's next

```mermaid
flowchart LR
    subgraph NOW["Use now"]
        direction TB
        N1["<b>Built-in diagnostics</b><br/>--version · --info · SDK checks"]
        N2["<b>Solution commands</b><br/>sln list · sln migrate · sln remove"]
        N3["<b>Tool management</b><br/>local list · run · uninstall · search"]
        N4["<b>External command launch</b><br/>from PATH · global and local tools · SDK built-in commands"]
        N5["<b>More bounded cases</b><br/>cached file-based app run · MTP test --no-build"]
    end
    subgraph NEXT["Future milestones"]
        direction TB
        F1["<b>Build-related commands</b>"]
        F2["<b>Tool installation and restore</b>"]
        F3["<b>dotnet new</b>"]
    end
    NOW --> NEXT

    classDef now fill:#2a2a3a,stroke:#3b1fe0,color:#ddd
    classDef next fill:#2a2a3a,stroke:#f5a623,color:#ddd
    class N1,N2,N3,N4,N5 now
    class F1,F2,F3 next
```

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

[Andrew Lock's muxer article](https://andrewlock.net/exploring-the-dotnet-boot-process-via-host-tracing/)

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

### Tooling available to understand the size

[Sizoscope](https://github.com/MichalStrehovsky/sizoscope)/Sizospy

---

### Caring about size changes in your design

Common costly areas wrt the trimmer

- XML parsing (pulls in networking and crypto)
- Embedded Resources (localzation)

- Builder patterns/broad apis - hard to analyze and trim
- Runtime capability checks - use feature switches

---

### Testing is also hard

```mermaid
flowchart TB
    A["<b>1. Build</b><br/>Compile the library and publish native artifacts for the target RID"]
    B["<b>2. Deployment</b><br/>Run through the muxer and test native dispatch plus managed bridge"]
    C["<b>3. Parity</b><br/>Parity in managed and unmanaged modes"]

    A --> B --> C

    classDef step fill:#2a2a3a,stroke:#3b1fe0,color:#ddd
    class A,B,C step
```

---

### Native AOT pays off beyond startup time

- **Performance**: short operations stop paying the full managed CLI startup cost.
- **Architecture**: host context and command boundaries become explicit and testable.
- **Flexibility**: the managed path preserves extensibility while native coverage grows.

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

Agent-first tool for composing, running, observing and deploying distributed apps.

![Today](images/whatisaspiretoday.png)

---

The [deploy story](https://aspire.dev/deployment/deploy-with-aspire/) is new and is extensible. AWS added AWS support for example.

- Azure Container Apps (`aspire deploy`)
- Docker Compose (`aspire publish`)
  - SSH to a Docker host: [aspire-ssh-deploy](https://github.com/davidfowl/aspire-ssh-deploy) (David Fowler)
- Kubernetes (manifests)
- Plus community and vendor integrations, like AWS

See also the [Aspire deployment overview](https://learn.microsoft.com/dotnet/aspire/deployment/overview).

---

![.NET at ts core](images/dotnetatcore.png)

---

The rest of the session is a long demo - go and watch that!

---

## Async Rx.NET

Support for async/await in Rx.NET was first released in 2023, but has remained in preview since then, with very few changes. But this project is finally moving forward again. This session will show Async Rx.NET in action, and the work we are doing to make it ready for use.

---

### What is Async Rx?

Rx.NET but async!

- IObservable\<T\>
  - no await so blocks threads

- IAsyncObservable\<T\>
  - forces async observables, schedulers, subjects, ...

---

### If you've not seen it before

- IObservable\<T\> has one method:
  - IDisposable Subscribe(IObserver\<T\> observer);
  - Disposing the returned IDisposable unsubscribes.

- The observer you pass in, IObserver\<T\>, has three methods:
  - void OnNext(T value);        // a new item is pushed
  - void OnError(Exception e);   // terminal: the sequence failed
  - void OnCompleted();          // terminal: the sequence ended

---

Operators such as Select, Where, Throttle and Merge come from the separate System.Reactive (Rx.NET) package, as extension methods on IObservable\<T\>. The interface itself doesn't include them.

---

- IAsyncObservable<T> also has one method, the async counterpart of Subscribe:
  - ValueTask\<IAsyncDisposable\> SubscribeAsync(IAsyncObserver\<T\> observer);
  - Disposing the result with await using or DisposeAsync() unsubscribes.

- The observer, IAsyncObserver\<T\>, has three async methods:
  - ValueTask OnNextAsync(T value);
  - ValueTask OnErrorAsync(Exception error);
  - ValueTask OnCompletedAsync();

---

The observer can await inside each callback, so a slow consumer can apply backpressure to the producer. With IObservable<T>, OnNext is synchronous and can't do that.

---

### Marble diagrams: how to read them

![Reading a marble diagram](images/rx-marble-legend.svg)

---

### Select: transform each value

![Select](images/rx-marble-select.svg)

---

### SelectMany: one value becomes many

![SelectMany](images/rx-marble-selectmany.svg)

---

### Where: filter values

![Where](images/rx-marble-where.svg)

---

### Merge: combine sequences

![Merge](images/rx-marble-merge.svg)

---

### Throttle: wait for quiet

![Throttle](images/rx-marble-throttle.svg)

---

### Async Rx: the observer can await

![Async observer backpressure](images/rx-marble-async.svg)

---

### History

Previously...

- 2009: Rx.NET announced
- 2011: Rx.NET v1 ships
- 2012: C# 5 introduces async/await
- You wait, time passes
- 2017: AsyncRx.NET preview added in GitHub
- You wait some more
- 2023
  - endjin takes over maintenance
  - First preview published to NuGet

---

### Why nothing since 2023?

- Team size (1, part time)
- Rx 6, Rx 6.1, Documentation (introtorx.com), Rx 7

But really

No Test Suite!

---

### Shared Tests...eventually

It took time

- Initial attempt (2024)
  - [C# code generator](https://d365hub.com/Posts/Details/4c2b597d-b54b-4723-b19c-863f4937227b/c-source-generators-boost-productivity-in-the-rxnet-repo)
  - Derive async tests from existing test suite
  - Complex, buggy, incomplete, abandoned
- Enter AI
  - Prototyped multiple solutions
  - Converted existing tests into shared suite
  - (Existing Rx.NET suite retained for now)

(Complicated process, blog post coming)

---

### AsyncRx.NET & .NET 11

Runtime async

- Targets
  - netstandard2.0: .NET Framework and classic UWP
  - netstandard2.1: anything with IAsyncEnumerable\<T\>
  - net11.0: compiled with runtime-async=on
- Significant impact on size
  - netstandard2.1: 3.8MB
  - net11.0: 1.8MB
- Runtime performance benefits

---

### The Road to Release & Beyond

(Still to do)

- Non-preview release
  - Finalize API surface area
  - Resolve remaining design decisions
  - Fix outstanding bugs
  - Garner community feedback
- Post-release
  - Move under System.Reactive.sln
  - System.Reactive.Async will ship as part of each Rx.NET release
  - Retire old Rx.NET test suite

---

### Resources

See [IntroToRx](https://introtorx.com/) and the [playground](https://introtorx.com/playground/)
