using System;
using System.Threading.Tasks;

namespace M22.NetFramework.Exercises
{
    public static class Library
    {
        // EXERCISE 4: You are writing LIBRARY code that old ASP.NET (or WinForms/WPF) code will call.
        //   Some of those callers block on your Task with .Result. Await both sources, one after
        //   the other, and return "first second" (joined by one space). Your method must not need
        //   the caller's thread to finish: a caller that blocks must not deadlock.
        public static async Task<string> LoadBothAsync(Func<Task<string>> first, Func<Task<string>> second)
        {
            throw new NotImplementedException("TODO");
        }
    }
}
