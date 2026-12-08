using System;
using System.Threading.Tasks;

// Compare async stack traces:
//   dotnet run                      -> runtime-async (.NET 11)
//   dotnet run -p:RuntimeAsync=off  -> classic compiler-generated state machines
//
// Exception.StackTrace is the same in both modes (the framework already
// stitches the logical async chain together for exceptions).
// The difference is the live stack (Environment.StackTrace, debugger, dumps,
// profilers): state machines add ExecutionContext.RunInternal and
// AsyncStateMachineBox.MoveNext frames on every resume; runtime-async drops them.

Console.WriteLine($"Runtime: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}");
Console.WriteLine();

try
{
    await HandleRequestAsync(42);
}
catch (Exception ex)
{
    Console.WriteLine("== Exception.StackTrace ==");
    Console.WriteLine(ex.StackTrace);
}

static async Task HandleRequestAsync(int orderId)
{
    await LoadOrderAsync(orderId);
    Console.WriteLine("not reached");
}

static async Task LoadOrderAsync(int orderId)
{
    await Task.Yield();
    await ValidateAsync(orderId);
}

static async Task ValidateAsync(int orderId)
{
    // Force a real suspension so the continuation runs on a different stack.
    await Task.Delay(10);
    await ChargeAsync(orderId);
}

static async Task ChargeAsync(int orderId)
{
    await Task.Delay(10);
    Console.WriteLine("== Environment.StackTrace (live, no exception) ==");
    Console.WriteLine(Environment.StackTrace);
    throw new InvalidOperationException($"Payment failed for order {orderId}");
}
