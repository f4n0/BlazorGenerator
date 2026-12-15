using System.Globalization;
using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml;
using BlazorEngine.Models;

namespace BlazorEngine.Utils;

// The grid only needs a single worksheet. Avoid shipping a workbook library to every client.
internal static class ExcelUtilities
{
  private const string SheetNamespace = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
  private const string RelationshipsNamespace = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
  private const string PackageNamespace = "http://schemas.openxmlformats.org/package/2006/relationships";
  private static readonly Regex ExcelEscape = new(@"_x[0-9a-fA-F]{4}_|[\x00-\x08\x0B\x0C\x0E-\x1F\uFFFE\uFFFF]");

  internal static Stream ExportToExcel<T>(IEnumerable<T> rows, IReadOnlyList<VisibleField<T>> fields)
  {
    if (fields.Count > 16_384) throw new ArgumentException("Too many columns for an Excel worksheet.", nameof(fields));

    var file = new MemoryStream();
    try
    {
      using (var workbook = new ZipArchive(file, ZipArchiveMode.Create, leaveOpen: true))
      {
        WritePart(workbook, "[Content_Types].xml", """
          <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
            <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
            <Default Extension="xml" ContentType="application/xml"/>
            <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
            <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
            <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
          </Types>
          """);
        WritePart(workbook, "_rels/.rels", $"""
          <Relationships xmlns="{PackageNamespace}">
            <Relationship Id="rId1" Type="{RelationshipsNamespace}/officeDocument" Target="xl/workbook.xml"/>
          </Relationships>
          """);
        WritePart(workbook, "xl/workbook.xml", $"""
          <workbook xmlns="{SheetNamespace}" xmlns:r="{RelationshipsNamespace}">
            <sheets><sheet name="Export" sheetId="1" r:id="rId1"/></sheets>
          </workbook>
          """);
        WritePart(workbook, "xl/_rels/workbook.xml.rels", $"""
          <Relationships xmlns="{PackageNamespace}">
            <Relationship Id="rId1" Type="{RelationshipsNamespace}/worksheet" Target="worksheets/sheet1.xml"/>
            <Relationship Id="rId2" Type="{RelationshipsNamespace}/styles" Target="styles.xml"/>
          </Relationships>
          """);
        WritePart(workbook, "xl/styles.xml", $"""
          <styleSheet xmlns="{SheetNamespace}">
            <fonts count="1"><font/></fonts>
            <fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills>
            <borders count="1"><border/></borders>
            <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
            <cellXfs count="4">
              <xf numFmtId="0" xfId="0"/>
              <xf numFmtId="14" xfId="0" applyNumberFormat="1"/>
              <xf numFmtId="22" xfId="0" applyNumberFormat="1"/>
              <xf numFmtId="46" xfId="0" applyNumberFormat="1"/>
            </cellXfs>
            <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
          </styleSheet>
          """);

        using var entry = workbook.CreateEntry("xl/worksheets/sheet1.xml").Open();
        using var sheet = XmlWriter.Create(entry);
        sheet.WriteStartElement("worksheet", SheetNamespace);
        sheet.WriteStartElement("sheetData", SheetNamespace);
        sheet.WriteStartElement("row", SheetNamespace);
        foreach (var field in fields) WriteCell(sheet, field.Caption);
        sheet.WriteEndElement();

        var rowCount = 1;
        foreach (var row in rows)
        {
          if (++rowCount > 1_048_576) throw new InvalidOperationException("Too many rows for an Excel worksheet.");
          sheet.WriteStartElement("row", SheetNamespace);
          foreach (var field in fields)
            WriteCell(sheet, field.HasAsyncGetter ? field.GridValue?.Invoke(row) : field.InternalGet(row));
          sheet.WriteEndElement();
        }

        sheet.WriteEndElement();
        sheet.WriteEndElement();
      }

      file.Position = 0;
      return file;
    }
    catch
    {
      file.Dispose();
      throw;
    }
  }

  private static void WritePart(ZipArchive workbook, string path, string xml)
  {
    using var writer = new StreamWriter(workbook.CreateEntry(path).Open());
    writer.Write(xml);
  }

  private static void WriteCell(XmlWriter sheet, object? value)
  {
    sheet.WriteStartElement("c", SheetNamespace);
    switch (value)
    {
      case null or DBNull:
        break;
      case bool flag:
        sheet.WriteAttributeString("t", "b");
        sheet.WriteElementString("v", SheetNamespace, flag ? "1" : "0");
        break;
      case DateOnly date when date.Year >= 1900:
        WriteDate(sheet, date.ToDateTime(TimeOnly.MinValue));
        break;
      case DateTime date when date.Year >= 1900:
        WriteDate(sheet, date);
        break;
      case TimeSpan duration when duration >= TimeSpan.Zero:
        sheet.WriteAttributeString("s", "3");
        sheet.WriteElementString("v", SheetNamespace, XmlConvert.ToString(duration.TotalDays));
        break;
      case byte or sbyte or short or ushort or int or uint or long or ulong or decimal:
      case float number when float.IsFinite(number):
      case double doubleValue when double.IsFinite(doubleValue):
        sheet.WriteElementString("v", SheetNamespace, Convert.ToString(value, CultureInfo.InvariantCulture));
        break;
      default:
        sheet.WriteAttributeString("t", "inlineStr");
        sheet.WriteStartElement("is", SheetNamespace);
        sheet.WriteStartElement("t", SheetNamespace);
        sheet.WriteAttributeString("xml", "space", null, "preserve");
        var text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        sheet.WriteString(ExcelEscape.Replace(text, match => match.Length == 1 ? $"_x{(int)match.Value[0]:X4}_" : "_x005F_" + match.Value[1..]));
        sheet.WriteEndElement();
        sheet.WriteEndElement();
        break;
    }
    sheet.WriteEndElement();
  }

  private static void WriteDate(XmlWriter sheet, DateTime date)
  {
    var serialDate = date.ToOADate() - (date < new DateTime(1900, 3, 1) ? 1 : 0);
    sheet.WriteAttributeString("s", date.TimeOfDay == TimeSpan.Zero ? "1" : "2");
    sheet.WriteElementString("v", SheetNamespace, XmlConvert.ToString(serialDate));
  }
}
