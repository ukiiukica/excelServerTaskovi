using NPOI.XSSF.UserModel;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ExcelServer.Classes
{
    internal class csvConverter
    {

        private static Dictionary<string, KesInstanca> kes = new Dictionary<string, KesInstanca>();
        private static readonly object kesLock = new object();
        public static byte[] PronadjiCSV(string csvFajl)
        {
            var start = System.Diagnostics.Stopwatch.StartNew();


            string imeFajla = csvFajl.Substring(0, csvFajl.Length - 4);

            byte[] buffer = null;

            string poruka = "";

            KesInstanca instanca = null;
            lock (kesLock)
            {
                kes.TryGetValue(imeFajla, out instanca);
            }

            if (instanca != null && DateTime.Now < instanca.Isticanje)
            {
                buffer = instanca.Data;
                poruka = $"KES HIT ZA {imeFajla}";
            }
            else
            {
                //ne postoji u kesu ili je istekao
                lock (kesLock)
                {
                    if (!kes.TryGetValue(imeFajla, out instanca))
                    {
                        instanca = new KesInstanca();
                        instanca.locker = new object();
                        instanca.Isticanje = null;
                        kes.Add(imeFajla, instanca);
                        poruka = $"UPIS U KES ZA {imeFajla}";
                    }
                }
                //sada postoji u kesu sigurno
                //istekao je ili tek kreiran - svakako treba da se generise

                lock (instanca.locker)
                {
                    int timeToLive = 5000; //u milisekundama
                    if (instanca.Isticanje == null || DateTime.Now >= instanca.Isticanje)
                    {
                        if (instanca.Isticanje != null)
                            poruka = $"OBNAVLJANJE KESA ZA {imeFajla}";

                        buffer = GenerisiXSLXfajl(csvFajl);
                        instanca.Data = buffer;
                        instanca.Isticanje = DateTime.Now.AddMilliseconds(timeToLive);
                    }
                    else
                    {
                        buffer = instanca.Data;
                        poruka = $"KES HIT ZA {imeFajla}";
                    }
                }
            }

            Ispis.Ispisi(poruka);
            Ispis.Ispisi($" DOBIJA {csvFajl} ZA {start.ElapsedMilliseconds} ms ");
            return buffer;
        }

        private static byte[] GenerisiXSLXfajl(string imeFajla)
        {
            Thread.Sleep(500);
            string basePath = AppDomain.CurrentDomain.BaseDirectory;
            string path = Path.Combine(basePath, "Data");
            path = Path.Combine(path, imeFajla);

            XSSFWorkbook workbook = new XSSFWorkbook();
            var sheet = workbook.CreateSheet("Sheet1");

            string[] lines = File.ReadAllLines(path);

            for (int i = 0; i < lines.Length; i++)
            {
                var row = sheet.CreateRow(i);
                var values = lines[i].Split(',');
                for (int j = 0; j < values.Length; j++)
                {
                    row.CreateCell(j).SetCellValue(values[j]);
                }
            }

            using (var excelBytes = new MemoryStream())
            {
                workbook.Write(excelBytes);
                return excelBytes.ToArray();
            }
        }
    }
}
