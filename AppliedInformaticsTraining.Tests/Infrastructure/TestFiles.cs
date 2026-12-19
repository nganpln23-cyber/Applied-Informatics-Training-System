using System.IO.Compression;
using System.Text;

namespace AppliedInformaticsTraining.Tests.Infrastructure;

/// <summary>Files of TEST_CASES.md section 3, generated in memory.</summary>
public static class TestFiles
{
    /// <summary>A small but well-formed Office Open XML package (a zip, PK header).</summary>
    public static byte[] Office(string kind = "word")
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Add(string name, string content)
            {
                using var w = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
                w.Write(content);
            }
            Add("[Content_Types].xml", "<?xml version=\"1.0\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"/>");
            Add($"{kind}/document.xml", "<?xml version=\"1.0\"?><document>bai lam</document>");
        }
        return ms.ToArray();
    }

    public static byte[] Docx() => Office("word");
    public static byte[] Pptx() => Office("ppt");
    public static byte[] Xlsx() => Office("xl");

    public static readonly byte[] PngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    /// <summary>1x1 PNG.</summary>
    public static byte[] Png() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    /// <summary>A PNG header padded to an exact size.</summary>
    public static byte[] PngOfSize(int bytes)
    {
        var data = new byte[bytes];
        var png = Png();
        Array.Copy(png, data, png.Length);
        return data;
    }

    /// <summary>A Windows executable renamed (MZ header).</summary>
    public static byte[] Exe()
    {
        var data = new byte[2048];
        data[0] = (byte)'M'; data[1] = (byte)'Z';
        return data;
    }

    public static byte[] Pdf() => Encoding.ASCII.GetBytes("%PDF-1.4\n1 0 obj<<>>endobj\ntrailer<<>>\n%%EOF");

    /// <summary>A zip padded to an exact size (still starts with PK).</summary>
    public static byte[] DocxOfSize(int bytes)
    {
        var data = new byte[bytes];
        var docx = Docx();
        Array.Copy(docx, data, docx.Length);
        return data;
    }

    public static MultipartFormDataContent Form(params (string Name, object Value)[] fields)
    {
        var form = new MultipartFormDataContent();
        foreach (var (name, value) in fields)
        {
            switch (value)
            {
                case (string fileName, byte[] bytes):
                    var file = new ByteArrayContent(bytes);
                    file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
                    form.Add(file, name, fileName);
                    break;
                default:
                    form.Add(new StringContent(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? ""), name);
                    break;
            }
        }
        return form;
    }
}
