using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using UglyToad.PdfPig;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>
    /// Plain text of a resume, one line per text line: PDF (UglyToad.PdfPig) and DOCX (the Word XML inside the zip).
    /// Old .doc files are not read. Scanned PDFs have no text layer and return an empty string.
    /// </summary>
    public static class ResumeTextReader
    {
        private const int MaxPages = 10;

        public static string Read(Stream stream, string extension) => extension switch
        {
            ".pdf" => ReadPdf(stream),
            ".docx" => ReadDocx(stream),
            _ => string.Empty
        };

        private static string ReadPdf(Stream stream)
        {
            var sb = new StringBuilder();
            using var document = PdfDocument.Open(stream);
            foreach (var page in document.GetPages().Take(MaxPages))
            {
                // Group the words into lines by their baseline (top of the page first), left to right in a line.
                var lines = page.GetWords()
                    .GroupBy(w => Math.Round(w.BoundingBox.Bottom / 3.0))
                    .OrderByDescending(g => g.Key);
                foreach (var line in lines)
                {
                    sb.AppendLine(string.Join(' ', line.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text)));
                }
            }
            return sb.ToString();
        }

        private static string ReadDocx(Stream stream)
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            var entry = zip.GetEntry("word/document.xml");
            if (entry is null) return string.Empty;
            using var xml = entry.Open();
            var doc = XDocument.Load(xml);
            XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

            var sb = new StringBuilder();
            foreach (var p in doc.Descendants(w + "p"))
            {
                var line = new StringBuilder();
                foreach (var node in p.Descendants())
                {
                    if (node.Name == w + "t") line.Append(node.Value);
                    else if (node.Name == w + "tab") line.Append(' ');
                    else if (node.Name == w + "br") line.Append('\n');
                }
                sb.AppendLine(line.ToString());
            }
            return sb.ToString();
        }
    }
}
