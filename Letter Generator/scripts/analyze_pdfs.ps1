# PowerShell script to analyze PDF templates for form fields

$templatesPath = "C:\Users\mybdd\OneDrive\Desktop\DANSAM\Every thing coding\Internship Projects\Letter_Generator_cleaned\Letter Generator\templates"

Write-Host "Analyzing PDF templates in: $templatesPath" -ForegroundColor Green

$pdfFiles = Get-ChildItem -Path $templatesPath -Filter "*.pdf"

if ($pdfFiles.Count -eq 0) {
    Write-Host "No PDF files found in templates directory." -ForegroundColor Yellow
    exit
}

Write-Host "Found $($pdfFiles.Count) PDF files to analyze:" -ForegroundColor Cyan

foreach ($pdf in $pdfFiles) {
    Write-Host "`nFile: $($pdf.Name)" -ForegroundColor White
    Write-Host "Size: $([math]::Round($pdf.Length / 1KB, 2)) KB" -ForegroundColor Gray
    Write-Host "Modified: $($pdf.LastWriteTime)" -ForegroundColor Gray

    # Try to get basic PDF info using .NET
    try {
        $fileStream = [System.IO.File]::OpenRead($pdf.FullName)
        $reader = New-Object System.IO.BinaryReader($fileStream)

        # Read first few bytes to check if it's a valid PDF
        $header = [System.Text.Encoding]::ASCII.GetString($reader.ReadBytes(4))
        if ($header -eq "%PDF") {
            Write-Host "Valid PDF file" -ForegroundColor Green
        } else {
            Write-Host "Invalid PDF file header" -ForegroundColor Red
        }

        $reader.Close()
        $fileStream.Close()
    }
    catch {
        Write-Host "Error reading PDF: $($_.Exception.Message)" -ForegroundColor Red
    }
}

Write-Host "`nAnalysis complete." -ForegroundColor Green
Write-Host "Note: Full form field analysis requires the .NET application to run with PdfSharpCore." -ForegroundColor Yellow