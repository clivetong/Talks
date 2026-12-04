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
