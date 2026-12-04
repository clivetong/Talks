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

---

## .NET Runtime vNext: Memory Safety and Runtime Async

---

## Ideas behind async changes

- make async cheaper
- don't require a source code change

- think using a MemoryStream - async or not for my general purpose code

---

## Runtime Async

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

## Some measurements

![synchronous completion](images/asyncsynchronous.png)

![exceptions](images/asyncexceptions.png)

---

## Making C# safer

Preview in .net 11 and defaults to safe compilation

```XML
<LangVersion>preview</LangVersion>
<MemorySafetyRulesVersion>2</MemorySafetyRulesVersion>
<AllowUnsafeBlocks>false</AllowUnsafeBlocks>
```

---

[Memory safety is the state of being protected from various software bugs and security vulnerabilities when dealing with memory access, such as buffer overflows and dangling pointers.](https://en.wikipedia.org/wiki/Memory_safety)

---

## Existing Enforcement

.NET enforces memory safety through compiler check, automatic memory management and safety-aware code generation.

---

## Unsafe is a contract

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

## Unsafe in documentation

```csharp
/// <safety>
/// Caller must pass sizeof(T) readable bytes containing
/// a byte-convertible T.
/// </safety>
```

---

## Unsafe expressions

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

---

