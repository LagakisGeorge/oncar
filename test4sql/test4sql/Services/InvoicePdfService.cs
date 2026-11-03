using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Xamarin.Essentials;

namespace test4sql.Services
{
    public class InvoiceLine
    {
        public string Description { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitPrice { get; set; }
    }

    public class InvoicePdfService
    {
        public Task<string> CreateInvoicePdfAsync(
            string invoiceNumber,
            string customerName,
            IList<InvoiceLine> lines)
        {
            var fileName = "Invoice_" + invoiceNumber + ".pdf";
            var filePath = Path.Combine(FileSystem.AppDataDirectory, fileName);

            decimal total = 0m;

            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write))
            using (var writer = new PdfWriter(stream))
            using (var pdf = new PdfDocument(writer))
            using (var doc = new Document(pdf))
            {
                doc.Add(new Paragraph("INVOICE").SetBold().SetFontSize(18));
                doc.Add(new Paragraph("Invoice No: " + invoiceNumber));
                doc.Add(new Paragraph("Customer: " + customerName));
                doc.Add(new Paragraph("Date: " + DateTime.Now.ToString("yyyy-MM-dd")));
                doc.Add(new Paragraph(" "));

                foreach (var line in lines)
                {
                    var lineTotal = line.Qty * line.UnitPrice;
                    total += lineTotal;

                    doc.Add(new Paragraph(
                        line.Description + " | Qty: " + line.Qty +
                        " | Unit: " + line.UnitPrice.ToString("0.00") +
                        " | Total: " + lineTotal.ToString("0.00")));
                }

                doc.Add(new Paragraph(" "));
                doc.Add(new Paragraph("Grand Total: " + total.ToString("0.00")).SetBold());
            }

            return Task.FromResult(filePath);
        }
    }
}