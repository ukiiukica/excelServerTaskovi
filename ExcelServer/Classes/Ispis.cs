using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ExcelServer.Classes
{
    internal class Ispis
    {
        private static readonly object logLock = new object();
        public static void Ispisi(string ispis)
        {
            lock (logLock)
            {
                Console.WriteLine($"{DateTime.Now:HH:mm:ss.fff} | " +
                                  $"Thread {Thread.CurrentThread.ManagedThreadId} | " +
                                  $"{ispis}");
            }
        }
    }
}
