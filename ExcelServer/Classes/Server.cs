using ExcelServer.Classes;
using NPOI.XSSF.UserModel;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace ExcelServer.Classes
{
    public class Server
    {
        private static HttpListener listener;
        private static int maxNiti = 5;
        private bool shutdown = false;
        //nit koja cisti kes
        public async Task Pokreni()
        {
            listener = new HttpListener();
            listener.Prefixes.Add("http://localhost:5050/");
            listener.Start();

            //new Thread(GracefulShutdown).Start();
            //thread za kes cleanup
            //ispraviti graceful shutdown

            int broj_aktivnih_niti = 0; //ovo da se napravi lock
            while (!shutdown)
            {
                try
                {
                    HttpListenerContext zahtev = null;
                    string csvFajl = null;
                    zahtev = await listener.GetContextAsync();
                    //da li ovde treba catch promenljiva za broj_aktivnih_niti?
                    Uri uri = zahtev.Request.Url;
                    csvFajl = uri.AbsolutePath;
                    if (!csvFajl.EndsWith(".csv"))
                    {
                        if (csvFajl.EndsWith(".ico"))
                            continue;
                        PogresanZahtev(zahtev, "URL ne sadrzi .csv fajl");
                    }
                    else
                    {
                        if (broj_aktivnih_niti <= maxNiti)
                        {
                            broj_aktivnih_niti++;

                            csvFajl = csvFajl.Remove(0, 1);

                            _=Task.Run(() => { return csvConverter.PronadjiCSV(csvFajl); })
                            .ContinueWith(odgovor =>
                            {
                                try
                                {
                                    if (odgovor.IsFaulted)
                                    {
                                        if (odgovor.Exception?.InnerException is FileNotFoundException)
                                        {
                                            PogresanZahtev(zahtev, $"Ne postoji fajl {csvFajl} na serveru.");
                                        }
                                        return;
                                    }

                                    Odgovori(zahtev, csvFajl, odgovor.Result);
                                }
                                finally
                                {
                                    broj_aktivnih_niti--;
                                }
                            });

                        }

                        else
                        {
                            ServerPreopterecen(zahtev);
                        }
                    }
                }
                catch (HttpListenerException e)
                {
                    if (shutdown)
                        break;
                    Console.WriteLine(e.Message);
                    break;
                }
                catch (Exception e)
                {
                    Console.WriteLine(e.Message);
                    break;
                }
            }
        }
        private static Task OdbaciFavicon(HttpListenerContext zahtev)
        {
            zahtev.Response.StatusCode = 204;
            zahtev.Response.Close();

            return Task.CompletedTask;
        }
        private static async Task Odgovori(HttpListenerContext zahtev, string imeFajla, byte[] odgovor)
        {
            zahtev.Response.StatusCode = 200;
            zahtev.Response.ContentLength64 = odgovor.Length;
            zahtev.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            imeFajla = imeFajla.Substring(0, imeFajla.Length - 4);
            zahtev.Response.AddHeader("Content-Disposition", $"attachment; filename={imeFajla}.xlsx");
            await zahtev.Response.OutputStream.WriteAsync(odgovor, 0, odgovor.Length);
            zahtev.Response.Close();
        }
        //private void GracefulShutdown()
        //{
        //    while (true)
        //    {
        //        string input = Console.ReadLine();
        //        if (input?.Trim().ToUpper() == "X")
        //        {
        //            Ispis.Ispisi("GRACEFUL SHUTDOWN");

        //            shutdown = true;
        //            listener.Stop();
        //            lock (queuelock)
        //            {
        //                Monitor.PulseAll(queuelock);
        //            }
        //            lock (obradaLock)
        //            {
        //                while (aktivneNiti > 0 || queue.Count > 0)
        //                {
        //                    Monitor.Wait(obradaLock);
        //                }
        //            }
        //            break;
        //        }
        //    }
        //}
        private async Task ServerPreopterecen(HttpListenerContext context)
        {
            Ispis.Ispisi("SERVER PREOPTERECEN");

            context.Response.StatusCode = 503;
            using (var writer = new StreamWriter(context.Response.OutputStream))
            {
                await writer.WriteAsync("Server je preopterecen");
            }
            context.Response.Close();
        }
        private async Task PogresanZahtev(HttpListenerContext context, string poruka)
        {
            context.Response.StatusCode = 400;
            using (var writer = new StreamWriter(context.Response.OutputStream))
            {
                await writer.WriteAsync(poruka);
            }
            context.Response.Close();
        }
    }
}


//Task.Run(() =>
//{
//    try { return csvConverter.PronadjiCSV(csvFajl); }
//    catch (FileNotFoundException)
//    {
//        PogresanZahtev(zahtev, $"Ne postoji fajl {csvFajl} na serveru.");
//        return new byte[0];
//    }
//})
//                            .ContinueWith(odgovor => Odgovori(zahtev, csvFajl, odgovor.Result))
//                            .ContinueWith(_ => broj_aktivnih_niti--);