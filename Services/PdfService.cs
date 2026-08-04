using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using iText.Kernel.Pdf;
using iText.Forms;
using iText.Forms.Fields;
using iText.Kernel.Geom;
using LetterGeneratorApp.Models.Entities;

namespace LetterGeneratorApp.Services
{
    public interface IPdfService
    {
        List<AcroField> ScanPdfFields(string pdfPath);
        void SyncFieldsToPdf(string srcPdfPath, string destPdfPath, List<AcroField> dbFields);
        byte[] GenerateFilledPdf(string pdfPath, Dictionary<string, string> fieldValues);
    }
    
        

    public class PdfService : IPdfService
    {
        public List<AcroField> ScanPdfFields(string pdfPath)
        {
            var detectedFields = new List<AcroField>();

            if (!File.Exists(pdfPath))
                return detectedFields;

            try
            {
                using (var reader = new PdfReader(pdfPath))
                using (var pdfDoc = new PdfDocument(reader))
                {
                    var form = PdfAcroForm.GetAcroForm(pdfDoc, false);
                    if (form == null)
                        return detectedFields;

                    var fields = form.GetAllFormFields();
                    foreach (var entry in fields)
                    {
                        var fieldName = entry.Key;
                        var field = entry.Value;
                        var widgets = field.GetWidgets();

                        if (widgets == null || widgets.Count == 0)
                            continue;

                        var widget = widgets[0];
                        var array = widget.GetRectangle();
                        if (array == null || array.Size() < 4)
                            continue;

                        // Retrieve boundaries directly from the low-level PDF array to avoid version discrepancies
                        float x0 = array.GetAsNumber(0).FloatValue();
                        float y0 = array.GetAsNumber(1).FloatValue();
                        float x1 = array.GetAsNumber(2).FloatValue();
                        float y1 = array.GetAsNumber(3).FloatValue();

                        var page = widget.GetPage();
                        int pageNum = page != null ? pdfDoc.GetPageNumber(page) : 1;
                        if (pageNum <= 0) pageNum = 1;

                        var pdfPage = pdfDoc.GetPage(pageNum);
                        var pageSize = pdfPage.GetPageSize();
                        double pageHeight = pageSize.GetHeight();

                        // Convert PDF bottom-left to top-left coordinate system
                        double x = x0;
                        double y = pageHeight - y0 - (y1 - y0);
                        double w = x1 - x0;
                        double h = y1 - y0;

                        // Determine field type
                        string fieldType = "Text";
                        if (field.GetFormType() == PdfName.Btn)
                        {
                            fieldType = "Checkbox";
                        }
                        else if (field.GetFormType() == PdfName.Ch)
                        {
                            fieldType = "Dropdown";
                        }
                        else if (field.GetFormType() == PdfName.Sig)
                        {
                            fieldType = "Signature";
                        }

                        detectedFields.Add(new AcroField
                        {
                            FieldName = fieldName,
                            DisplayName = FormatDisplayName(fieldName),
                            FieldType = fieldType,
                            PageNumber = pageNum,
                            X = x,
                            Y = y,
                            Width = w,
                            Height = h,
                            Required = field.IsRequired(),
                            DefaultValue = field.GetValueAsString() ?? string.Empty
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error scanning PDF: {ex.Message}");
            }

            return detectedFields;
        }

        public void SyncFieldsToPdf(string srcPdfPath, string destPdfPath, List<AcroField> dbFields)
        {
            // If source and dest are the same, write to temp file first
            string tempFile = System.IO.Path.GetTempFileName();
            try
            {
                using (var reader = new PdfReader(srcPdfPath))
                using (var writer = new PdfWriter(tempFile))
                using (var pdfDoc = new PdfDocument(reader, writer))
                {
                    var form = PdfAcroForm.GetAcroForm(pdfDoc, true);

                    // 1. Remove all existing form fields from the PDF tree
                    var fieldsMap = form.GetAllFormFields();
                    var existingNames = fieldsMap.Keys.ToList();
                    foreach (var name in existingNames)
                    {
                        form.RemoveField(name);
                    }

                    // 2. Add fields from database back into the PDF tree at correct positions
                    foreach (var f in dbFields)
                    {
                        var pageNum = f.PageNumber <= 0 ? 1 : f.PageNumber;
                        if (pageNum > pdfDoc.GetNumberOfPages())
                            continue;

                        var page = pdfDoc.GetPage(pageNum);
                        var pageSize = page.GetPageSize();
                        float pageHeight = pageSize.GetHeight();

                        // Convert top-left (Y) back to bottom-up PDF coordinates
                        float x = (float)f.X;
                        float y = (float)(pageHeight - f.Y - f.Height);
                        float w = (float)f.Width;
                        float h = (float)f.Height;

                        if (w <= 0) w = 120;
                        if (h <= 0) h = 20;

                        var rect = new Rectangle(x, y, w, h);

                        PdfFormField newField = null;

                        switch (f.FieldType.ToLower())
                        {
                            case "checkbox":
                                var checkboxBuilder = new CheckBoxFormFieldBuilder(pdfDoc, f.FieldName);
                                checkboxBuilder.SetWidgetRectangle(rect);
                                newField = checkboxBuilder.CreateCheckBox();
                                break;
                            case "dropdown":
                                var choiceBuilder = new ChoiceFormFieldBuilder(pdfDoc, f.FieldName);
                                choiceBuilder.SetWidgetRectangle(rect);
                                newField = choiceBuilder.CreateComboBox();
                                break;
                            case "signature":
                                var sigBuilder = new SignatureFormFieldBuilder(pdfDoc, f.FieldName);
                                sigBuilder.SetWidgetRectangle(rect);
                                newField = sigBuilder.CreateSignature();
                                break;
                            case "multilinetext":
                                var multiTextBuilder = new TextFormFieldBuilder(pdfDoc, f.FieldName);
                                multiTextBuilder.SetWidgetRectangle(rect);
                                newField = multiTextBuilder.CreateMultilineText();
                                break;
                            default:
                                var textBuilder = new TextFormFieldBuilder(pdfDoc, f.FieldName);
                                textBuilder.SetWidgetRectangle(rect);
                                newField = textBuilder.CreateText();
                                break;
                        }

                        if (newField != null)
                        {
                            newField.SetRequired(f.Required);
                            if (!string.IsNullOrEmpty(f.DefaultValue))
                            {
                                newField.SetValue(f.DefaultValue);
                            }

                            // Set widget appearance to solid white background to cover original text
                            var widgets = newField.GetWidgets();
                            if (widgets != null && widgets.Count > 0)
                            {
                                var widget = widgets[0];
                                
                                var bgArray = new PdfArray();
                                bgArray.Add(new PdfNumber(1));
                                bgArray.Add(new PdfNumber(1));
                                bgArray.Add(new PdfNumber(1));
                                widget.GetPdfObject().Put(PdfName.BG, bgArray);

                                widget.GetPdfObject().Remove(PdfName.BC); // Remove border color
                                widget.GetPdfObject().Remove(PdfName.BS); // Remove border style
                            }

                            form.AddField(newField, page);
                        }
                    }
                }

                // Copy temp file to destination
                if (File.Exists(destPdfPath))
                    File.Delete(destPdfPath);
                
                File.Copy(tempFile, destPdfPath);
            }
            finally
            {
                if (File.Exists(tempFile))
                    File.Delete(tempFile);
            }
        }

        public byte[] GenerateFilledPdf(string pdfPath, Dictionary<string, string> fieldValues)
        {
            using (var ms = new MemoryStream())
            {
                using (var reader = new PdfReader(pdfPath))
                using (var writer = new PdfWriter(ms))
                using (var pdfDoc = new PdfDocument(reader, writer))
                {
                    var form = PdfAcroForm.GetAcroForm(pdfDoc, true);
                    if (form != null)
                    {
                        var fields = form.GetAllFormFields();
                        foreach (var entry in fields)
                        {
                            var fieldName = entry.Key;
                            if (fieldValues.TryGetValue(fieldName, out var val))
                            {
                                entry.Value.SetValue(val ?? string.Empty);
                            }

                            // Ensure solid white background before flattening to mask original text
                            var widgets = entry.Value.GetWidgets();
                            foreach (var widget in widgets)
                            {
                                var bgArray = new PdfArray();
                                bgArray.Add(new PdfNumber(1));
                                bgArray.Add(new PdfNumber(1));
                                bgArray.Add(new PdfNumber(1));
                                widget.GetPdfObject().Put(PdfName.BG, bgArray);

                                widget.GetPdfObject().Remove(PdfName.BC);
                                widget.GetPdfObject().Remove(PdfName.BS);
                            }
                        }

                        // Flatten fields to embed text directly onto the page cleanly
                        form.FlattenFields();
                    }
                }
                return ms.ToArray();
            }
        }

        private string FormatDisplayName(string name)
        {
            if (string.IsNullOrEmpty(name)) return string.Empty;
            
            // Convert camelCase or under_scores to human readable
            var clean = name.Replace("_", " ");
            return System.Text.RegularExpressions.Regex.Replace(clean, "([a-z])([A-Z])", "$1 $2");
        }
    }
}
